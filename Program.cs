using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Zeno.Components;
using Zeno.Models;
using Zeno.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Zeno.Auth";
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/logout";
        options.AccessDeniedPath = "/login";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpClient();
builder.Services.AddSingleton<AppDatabaseService>();
builder.Services.AddScoped<PlannerStateService>();
builder.Services.AddScoped<UiFeedbackService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<AppDatabaseService>();
    await database.EnsureCreatedAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/auth/register", async (HttpContext httpContext, AppDatabaseService database) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var result = await database.RegisterAsync(
        ReadFormValue(form, "name"),
        ReadFormValue(form, "email"),
        ReadFormValue(form, "password"));

    if (!result.Success || result.User is null)
        return Results.Redirect($"/register?error={Uri.EscapeDataString(result.ErrorCode ?? "unknown")}&returnUrl={Uri.EscapeDataString(ReadFormValue(form, "returnUrl"))}");

    await SignInAsync(httpContext, result.User);
    return Results.Redirect(NormalizeReturnUrl(ReadFormValue(form, "returnUrl")));
}).DisableAntiforgery();

app.MapPost("/auth/login", async (HttpContext httpContext, AppDatabaseService database) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var result = await database.ValidateLoginAsync(
        ReadFormValue(form, "email"),
        ReadFormValue(form, "password"));

    if (!result.Success || result.User is null)
        return Results.Redirect($"/login?error={Uri.EscapeDataString(result.ErrorCode ?? "login")}&returnUrl={Uri.EscapeDataString(ReadFormValue(form, "returnUrl"))}");

    await SignInAsync(httpContext, result.User);
    return Results.Redirect(NormalizeReturnUrl(ReadFormValue(form, "returnUrl")));
}).DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
}).DisableAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

static async Task SignInAsync(HttpContext httpContext, AppUser user)
{
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id),
        new(ClaimTypes.Name, user.Name),
        new(ClaimTypes.Email, user.Email)
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);
    await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
}

static string ReadFormValue(IFormCollection form, string key)
    => form.TryGetValue(key, out var value) ? value.ToString() : string.Empty;

static string NormalizeReturnUrl(string? returnUrl)
{
    if (string.IsNullOrWhiteSpace(returnUrl))
        return "/workspace";

    return returnUrl.StartsWith("/", StringComparison.Ordinal) && !returnUrl.StartsWith("//", StringComparison.Ordinal)
        ? returnUrl
        : "/workspace";
}
