using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Zeno.Models;

namespace Zeno.Services;

public sealed class AppDatabaseService
{
    private const int PasswordIterations = 100_000;
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly string connectionString;

    public AppDatabaseService(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var configured = configuration.GetConnectionString("DefaultConnection") ?? "Data Source=App_Data/zeno.db";
        var builder = new SqliteConnectionStringBuilder(configured);
        var dataSource = string.IsNullOrWhiteSpace(builder.DataSource) ? "App_Data/zeno.db" : builder.DataSource;

        if (!Path.IsPathRooted(dataSource))
            dataSource = Path.Combine(environment.ContentRootPath, dataSource);

        var directory = Path.GetDirectoryName(dataSource);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        builder.DataSource = dataSource;
        connectionString = builder.ToString();
    }

    public async Task EnsureCreatedAsync()
    {
        await using var connection = await OpenConnectionAsync();

        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS users (
                id TEXT PRIMARY KEY,
                name TEXT NOT NULL,
                email TEXT NOT NULL UNIQUE,
                password_hash TEXT NOT NULL,
                password_salt TEXT NOT NULL,
                created_at_utc TEXT NOT NULL,
                last_login_at_utc TEXT NULL
            );
            """);

        await ExecuteAsync(connection, """
            CREATE TABLE IF NOT EXISTS workspace_snapshots (
                user_id TEXT NOT NULL PRIMARY KEY,
                payload_json TEXT NOT NULL,
                updated_at_utc TEXT NOT NULL,
                FOREIGN KEY(user_id) REFERENCES users(id) ON DELETE CASCADE
            );
            """);
    }

    public async Task<AuthOperationResult> RegisterAsync(string name, string email, string password)
    {
        await EnsureCreatedAsync();

        name = NormalizeName(name);
        email = NormalizeEmail(email);

        if (string.IsNullOrWhiteSpace(name))
            return AuthOperationResult.Fail("name");

        if (!IsValidEmail(email))
            return AuthOperationResult.Fail("email");

        if (password.Length < 6)
            return AuthOperationResult.Fail("password");

        if (await GetUserByEmailAsync(email) is not null)
            return AuthOperationResult.Fail("exists");

        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = HashPassword(password, salt);
        var user = new AppUser
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name,
            Email = email,
            CreatedAtUtc = DateTime.UtcNow
        };

        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO users (id, name, email, password_hash, password_salt, created_at_utc)
            VALUES ($id, $name, $email, $hash, $salt, $createdAt);
            """;
        command.Parameters.AddWithValue("$id", user.Id);
        command.Parameters.AddWithValue("$name", user.Name);
        command.Parameters.AddWithValue("$email", user.Email);
        command.Parameters.AddWithValue("$hash", Convert.ToBase64String(hash));
        command.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
        command.Parameters.AddWithValue("$createdAt", user.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();

        return AuthOperationResult.Ok(user);
    }

    public async Task<AuthOperationResult> ValidateLoginAsync(string email, string password)
    {
        await EnsureCreatedAsync();

        email = NormalizeEmail(email);
        var stored = await GetUserRecordByEmailAsync(email);
        if (stored is null)
            return AuthOperationResult.Fail("login");

        var salt = Convert.FromBase64String(stored.PasswordSalt);
        var expectedHash = Convert.FromBase64String(stored.PasswordHash);
        var actualHash = HashPassword(password, salt);

        if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
            return AuthOperationResult.Fail("login");

        await TouchLastLoginAsync(stored.User.Id);
        stored.User.LastLoginAtUtc = DateTime.UtcNow;
        return AuthOperationResult.Ok(stored.User);
    }

    public async Task<AppUser?> GetUserByIdAsync(string userId)
    {
        await EnsureCreatedAsync();

        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, email, created_at_utc, last_login_at_utc
            FROM users
            WHERE id = $id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$id", userId);

        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() ? ReadUser(reader) : null;
    }

    public async Task<WorkspacePersistenceSnapshot?> LoadWorkspaceSnapshotAsync(string userId)
    {
        await EnsureCreatedAsync();

        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT payload_json
            FROM workspace_snapshots
            WHERE user_id = $userId
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$userId", userId);

        var payload = await command.ExecuteScalarAsync() as string;
        if (string.IsNullOrWhiteSpace(payload))
            return null;

        return JsonSerializer.Deserialize<WorkspacePersistenceSnapshot>(payload, SnapshotJsonOptions);
    }

    public async Task SaveWorkspaceSnapshotAsync(string userId, WorkspacePersistenceSnapshot snapshot)
    {
        await EnsureCreatedAsync();

        var payload = JsonSerializer.Serialize(snapshot, SnapshotJsonOptions);
        var now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO workspace_snapshots (user_id, payload_json, updated_at_utc)
            VALUES ($userId, $payload, $updatedAt)
            ON CONFLICT(user_id) DO UPDATE SET
                payload_json = excluded.payload_json,
                updated_at_utc = excluded.updated_at_utc;
            """;
        command.Parameters.AddWithValue("$userId", userId);
        command.Parameters.AddWithValue("$payload", payload);
        command.Parameters.AddWithValue("$updatedAt", now);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<AppUser?> GetUserByEmailAsync(string email)
    {
        var record = await GetUserRecordByEmailAsync(email);
        return record?.User;
    }

    private async Task<StoredUserRecord?> GetUserRecordByEmailAsync(string email)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, email, created_at_utc, last_login_at_utc, password_hash, password_salt
            FROM users
            WHERE email = $email
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$email", email);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new StoredUserRecord(
            ReadUser(reader),
            reader.GetString(5),
            reader.GetString(6));
    }

    private async Task TouchLastLoginAsync(string userId)
    {
        await using var connection = await OpenConnectionAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE users
            SET last_login_at_utc = $lastLoginAt
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", userId);
        command.Parameters.AddWithValue("$lastLoginAt", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
    }

    private async Task<SqliteConnection> OpenConnectionAsync()
    {
        var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static AppUser ReadUser(SqliteDataReader reader)
    {
        return new AppUser
        {
            Id = reader.GetString(0),
            Name = reader.GetString(1),
            Email = reader.GetString(2),
            CreatedAtUtc = ParseDate(reader.GetString(3)),
            LastLoginAtUtc = reader.IsDBNull(4) ? null : ParseDate(reader.GetString(4))
        };
    }

    private static DateTime ParseDate(string value)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
            ? date
            : DateTime.UtcNow;

    private static byte[] HashPassword(string password, byte[] salt)
        => Rfc2898DeriveBytes.Pbkdf2(password, salt, PasswordIterations, HashAlgorithmName.SHA256, 32);

    private static string NormalizeName(string value)
        => string.Join(' ', value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private static string NormalizeEmail(string value)
        => value.Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email)
        => email.Contains('@', StringComparison.Ordinal) && email.Contains('.', StringComparison.Ordinal) && email.Length <= 180;

    private sealed record StoredUserRecord(AppUser User, string PasswordHash, string PasswordSalt);
}

public sealed record AuthOperationResult(bool Success, string? ErrorCode, AppUser? User)
{
    public static AuthOperationResult Ok(AppUser user) => new(true, null, user);
    public static AuthOperationResult Fail(string errorCode) => new(false, errorCode, null);
}
