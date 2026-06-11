# Что добавлено в Zeno

## 1. Авторизация

Добавлены страницы:

- `/` — приветственная страница приложения;
- `/register` — регистрация пользователя;
- `/login` — вход;
- `/profile` — профиль пользователя;
- `/workspace` — защищённое рабочее пространство, доступно только после входа.

В `Program.cs` подключена cookie-авторизация. Регистрация и вход обрабатываются через серверные POST-эндпоинты:

- `/auth/register`
- `/auth/login`
- `/auth/logout`

Пароли не сохраняются в открытом виде. Для них используется соль и PBKDF2-хеширование.

## 2. База данных

Добавлена локальная SQLite-база:

- `App_Data/zeno.db` для обычного запуска;
- `App_Data/zeno-dev.db` для режима Development.

Добавлены таблицы:

- `users` — пользователи приложения;
- `workspace_snapshots` — сохранённое состояние рабочего пространства пользователя.

Раньше состояние сохранялось через `localStorage` браузера. Теперь снимок рабочего пространства сохраняется в SQLite отдельно для каждого пользователя.

## 3. Что изменено в проекте

Добавлены файлы:

- `Models/AppUser.cs`
- `Services/AppDatabaseService.cs`
- `Components/Pages/Login.razor`
- `Components/Pages/Register.razor`
- `Components/Pages/Profile.razor`
- `Components/RedirectToLogin.razor`

Изменены файлы:

- `Program.cs`
- `Zeno.csproj`
- `appsettings.json`
- `appsettings.Development.json`
- `Components/Routes.razor`
- `Components/_Imports.razor`
- `Components/Pages/Home.razor`
- `Components/Pages/Workspace.razor`
- `Components/Pages/Workspace.razor.cs`
- `Components/Pages/Workspace.Persistence.cs`
- `Components/TopBar.razor`
- `wwwroot/app.css`

## 4. Как запустить

1. Откройте проект в Visual Studio или Rider.
2. Дождитесь восстановления NuGet-пакета `Microsoft.Data.Sqlite`.
3. Запустите проект.
4. Откройте `/register`, создайте пользователя.
5. После регистрации откроется `/workspace`.
6. Изменения в рабочем пространстве будут сохраняться в SQLite.
