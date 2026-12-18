namespace BugTracker.Api.Services;

public static class ConnectionStrings
{
    /// <summary>Превращает ссылку postgres://пользователь:пароль@хост:порт/база в строку подключения Npgsql.</summary>
    public static string FromUrl(string url)
    {
        var uri = new Uri(url);
        var parts = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(parts[0]);
        var password = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "";
        var port = uri.Port > 0 ? uri.Port : 5432;
        var database = uri.AbsolutePath.TrimStart('/');
        return $"Host={uri.Host};Port={port};Database={database};Username={user};Password={password};SSL Mode=Prefer;Trust Server Certificate=true";
    }
}
