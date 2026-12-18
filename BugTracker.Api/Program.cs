using System.Text.Json.Serialization;
using BugTracker.Api.Data;
using BugTracker.Api.Data.Entities;
using BugTracker.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Личные настройки конкретного компьютера (пароль БД и т. п.). Файл не попадает в Git (см. .gitignore).
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

// Хостинги (Render, Railway и др.) передают базу переменной DATABASE_URL вида postgres://user:pass@host:5432/db.
var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") is { Length: > 0 } databaseUrl
    ? ConnectionStrings.FromUrl(databaseUrl)
    : builder.Configuration.GetConnectionString("Default");

// Хостинги сообщают порт переменной PORT. Если её нет, работают порты по умолчанию.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString)
           .UseSnakeCaseNamingConvention());

builder.Services.AddControllers(o => o.Filters.Add<ApiExceptionFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Вход через cookie: браузер сам хранит и отправляет её, токены в JS не нужны.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "bugtracker.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.ExpireTimeSpan = TimeSpan.FromDays(7);
        o.SlidingExpiration = true;
        // Для API вместо перенаправления на страницу входа возвращаем коды 401 и 403.
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ProjectAccess>();
builder.Services.AddScoped<ActivityService>();
builder.Services.AddSingleton<AttachmentStorage>();

var app = builder.Build();

// При запуске применяем миграции: создаём таблицы, если их ещё нет.
// Если база недоступна, приложение остановится здесь с понятной ошибкой подключения.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseDefaultFiles();   // отдаёт wwwroot/index.html по адресу /
app.UseStaticFiles(new StaticFileOptions
{
    // Браузер каждый раз сверяется с сервером, не изменился ли файл. Иначе после обновления кода
    // может открываться старая версия страницы из кэша.
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache",
});
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
