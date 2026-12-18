using System.Text.RegularExpressions;

namespace BugTracker.Api.Services;

/// <summary>Разбор и проверка ссылок GitHub (без обращения к сети).</summary>
public static partial class GitHubLinks
{
    [GeneratedRegex(@"^https://github\.com/(?<o>[A-Za-z0-9_.-]+)/(?<r>[A-Za-z0-9_.-]+?)(\.git)?/?$", RegexOptions.IgnoreCase)]
    private static partial Regex RepoRegex();

    [GeneratedRegex(@"^https://github\.com/(?<o>[A-Za-z0-9_.-]+)/(?<r>[A-Za-z0-9_.-]+)/commit/(?<h>[0-9a-fA-F]{7,40})$", RegexOptions.IgnoreCase)]
    private static partial Regex CommitRegex();

    /// <summary>Приводит ссылку на репозиторий к виду https://github.com/владелец/репозиторий или возвращает null.</summary>
    public static string? NormalizeRepo(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var m = RepoRegex().Match(url.Trim());
        return m.Success ? $"https://github.com/{m.Groups["o"].Value}/{m.Groups["r"].Value}" : null;
    }

    public static bool TryParseCommit(string? url, out string owner, out string repo, out string hash)
    {
        owner = repo = hash = "";
        if (string.IsNullOrWhiteSpace(url)) return false;
        var m = CommitRegex().Match(url.Trim());
        if (!m.Success) return false;
        owner = m.Groups["o"].Value; repo = m.Groups["r"].Value; hash = m.Groups["h"].Value;
        return true;
    }

    /// <summary>Если у проекта указан репозиторий, коммит должен быть из него.</summary>
    public static bool CommitBelongsToRepo(string commitUrl, string? repoUrl)
    {
        if (!TryParseCommit(commitUrl, out var o, out var r, out _)) return false;
        if (string.IsNullOrWhiteSpace(repoUrl)) return true;
        var repo = NormalizeRepo(repoUrl);
        return repo is not null && string.Equals(repo, $"https://github.com/{o}/{r}", StringComparison.OrdinalIgnoreCase);
    }

    public static string ShortHash(string commitUrl) =>
        TryParseCommit(commitUrl, out _, out _, out var h) ? h[..7].ToLowerInvariant() : "";
}
