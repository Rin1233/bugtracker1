using System.Text.RegularExpressions;

namespace BugTracker.Api.Services;

/// <summary>Разбор ссылок на репозитории и коммиты: GitHub, GitLab (gitlab.com), Bitbucket (bitbucket.org). Без обращения к сети.</summary>
public static partial class RepoLinks
{
    public const string SupportedText = "GitHub, GitLab или Bitbucket";
    private static readonly string[] Hosts = ["github.com", "gitlab.com", "bitbucket.org"];

    [GeneratedRegex("^[A-Za-z0-9_.-]+$")]
    private static partial Regex SegmentRegex();

    [GeneratedRegex("^[0-9a-fA-F]{7,40}$")]
    private static partial Regex HashRegex();

    /// <summary>Проверяет схему, хост из списка и допустимые символы; возвращает части пути.</summary>
    private static bool TrySplit(string? url, out string host, out string[] segments)
    {
        host = "";
        segments = [];
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort) return false;
        if (uri.Query.Length > 0 || uri.Fragment.Length > 0) return false;

        var h = uri.Host.ToLowerInvariant();
        if (h.StartsWith("www.")) h = h[4..];
        if (!Hosts.Contains(h)) return false;

        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(p => !SegmentRegex().IsMatch(p))) return false;

        host = h;
        segments = parts;
        return true;
    }

    /// <summary>Приводит ссылку на репозиторий к виду https://хост/путь или возвращает null, если ссылка не подходит.</summary>
    public static string? NormalizeRepo(string? url)
    {
        if (!TrySplit(url, out var host, out var seg) || seg.Length == 0) return null;
        if (seg[^1].EndsWith(".git", StringComparison.OrdinalIgnoreCase)) seg[^1] = seg[^1][..^4];
        if (seg.Any(s => s.Length == 0 || s == "-")) return null;
        // GitHub и Bitbucket: владелец/репозиторий. GitLab допускает подгруппы: группа/подгруппа/репозиторий.
        var ok = host == "gitlab.com" ? seg.Length >= 2 : seg.Length == 2;
        return ok ? $"https://{host}/{string.Join('/', seg)}" : null;
    }

    /// <summary>
    /// Разбирает ссылку на коммит:
    /// GitHub .../владелец/репозиторий/commit/хеш; GitLab .../группа/репозиторий/-/commit/хеш; Bitbucket .../владелец/репозиторий/commits/хеш.
    /// </summary>
    public static bool TryParseCommit(string? url, out string host, out string repoPath, out string hash)
    {
        host = repoPath = hash = "";
        if (!TrySplit(url, out var h, out var seg) || seg.Length < 4) return false;
        var last = seg[^1];
        var marker = seg[^2];
        if (!HashRegex().IsMatch(last)) return false;

        string[] repo;
        switch (h)
        {
            case "github.com":
                if (seg.Length != 4 || marker != "commit") return false;
                repo = seg[..2];
                break;
            case "bitbucket.org":
                if (seg.Length != 4 || marker != "commits") return false;
                repo = seg[..2];
                break;
            default: // gitlab.com
                if (marker != "commit") return false;
                repo = seg[..^2];
                if (repo.Length > 0 && repo[^1] == "-") repo = repo[..^1];
                if (repo.Length < 2 || repo.Contains("-")) return false;
                break;
        }

        host = h;
        repoPath = string.Join('/', repo);
        hash = last;
        return true;
    }

    /// <summary>Если у проекта указан репозиторий, коммит должен быть из него (тот же сервис и тот же путь).</summary>
    public static bool CommitBelongsToRepo(string commitUrl, string? repoUrl)
    {
        if (!TryParseCommit(commitUrl, out var host, out var path, out _)) return false;
        if (string.IsNullOrWhiteSpace(repoUrl)) return true;
        var repo = NormalizeRepo(repoUrl);
        return repo is not null && string.Equals(repo, $"https://{host}/{path}", StringComparison.OrdinalIgnoreCase);
    }

    public static string ShortHash(string commitUrl) =>
        TryParseCommit(commitUrl, out _, out _, out var h) ? h[..7].ToLowerInvariant() : "";
}
