namespace BugTracker.Api.Services;

/// <summary>Хранение вложений на диске (папка uploads). В БД лежит только относительный путь.</summary>
public class AttachmentStorage(IConfiguration config, IWebHostEnvironment env)
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const int MaxPerTicket = 5;

    // Только безопасные типы: ни html, ни svg, ни исполняемых файлов.
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp",
        [".txt"] = "text/plain", [".log"] = "text/plain", [".json"] = "application/json", [".csv"] = "text/csv", [".pdf"] = "application/pdf",
    };

    public static bool IsAllowed(string extension) => Types.ContainsKey(extension);
    public static string ContentType(string extension) => Types.GetValueOrDefault(extension, "application/octet-stream");
    public static bool IsImage(string extension) => ContentType(extension).StartsWith("image/");
    public static string AllowedList => string.Join(", ", Types.Keys);

    private string Root => Path.GetFullPath(config["Storage:UploadsPath"] is { Length: > 0 } p ? p : Path.Combine(env.ContentRootPath, "uploads"));

    public async Task<string> SaveAsync(Guid ticketId, IFormFile file, string extension)
    {
        var relative = Path.Combine(ticketId.ToString("N"), Guid.NewGuid().ToString("N") + extension.ToLowerInvariant());
        var full = Resolve(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using var stream = File.Create(full);
        await file.CopyToAsync(stream);
        return relative;
    }

    public Stream? Open(string relative)
    {
        var full = Resolve(relative);
        return File.Exists(full) ? File.OpenRead(full) : null;
    }

    public void Delete(string relative)
    {
        try { var full = Resolve(relative); if (File.Exists(full)) File.Delete(full); }
        catch (IOException) { /* файл занят или уже удалён: не критично */ }
    }

    private string Resolve(string relative)
    {
        var full = Path.GetFullPath(Path.Combine(Root, relative));
        if (!full.StartsWith(Root, StringComparison.Ordinal)) throw new InvalidOperationException("Недопустимый путь к файлу.");
        return full;
    }
}
