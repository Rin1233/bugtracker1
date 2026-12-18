using BugTracker.Api.Services;

namespace BugTracker.Tests;

public class GitHubLinksTests
{
    [Theory]
    [InlineData("https://github.com/team/shop", "https://github.com/team/shop")]
    [InlineData("https://github.com/team/shop/", "https://github.com/team/shop")]
    [InlineData("https://github.com/team/shop.git", "https://github.com/team/shop")]
    [InlineData("  https://github.com/Team/Shop  ", "https://github.com/Team/Shop")]
    public void NormalizeRepo_Accepts(string input, string expected) =>
        Assert.Equal(expected, GitHubLinks.NormalizeRepo(input));

    [Theory]
    [InlineData("")]
    [InlineData("http://github.com/team/shop")]
    [InlineData("https://gitlab.com/team/shop")]
    [InlineData("https://github.com/team")]
    [InlineData("https://github.com/team/shop/issues")]
    public void NormalizeRepo_Rejects(string input) => Assert.Null(GitHubLinks.NormalizeRepo(input));

    [Fact]
    public void TryParseCommit_ParsesParts()
    {
        Assert.True(GitHubLinks.TryParseCommit("https://github.com/team/shop/commit/A3F9C21", out var o, out var r, out var h));
        Assert.Equal(("team", "shop", "A3F9C21"), (o, r, h));
    }

    [Theory]
    [InlineData("https://github.com/team/shop/commit/abc")]            // слишком короткий хеш
    [InlineData("https://github.com/team/shop/pull/12")]
    [InlineData("https://github.com/team/shop/commit/zzzzzzz")]
    [InlineData("javascript:alert(1)")]
    public void TryParseCommit_Rejects(string url) => Assert.False(GitHubLinks.TryParseCommit(url, out _, out _, out _));

    [Fact]
    public void CommitBelongsToRepo_ChecksOwnerAndRepo()
    {
        const string commit = "https://github.com/team/shop/commit/a3f9c21";
        Assert.True(GitHubLinks.CommitBelongsToRepo(commit, "https://github.com/team/shop"));
        Assert.True(GitHubLinks.CommitBelongsToRepo(commit, "https://github.com/TEAM/Shop.git")); // регистр и .git не важны
        Assert.True(GitHubLinks.CommitBelongsToRepo(commit, null));                               // репозиторий не задан
        Assert.False(GitHubLinks.CommitBelongsToRepo(commit, "https://github.com/team/other"));
    }

    [Fact]
    public void ShortHash_IsSevenLowercaseChars() =>
        Assert.Equal("a3f9c21", GitHubLinks.ShortHash("https://github.com/team/shop/commit/A3F9C21BBBB"));
}

public class InviteCodesTests
{
    [Fact]
    public void New_HasExpectedFormat()
    {
        for (var i = 0; i < 200; i++)
            Assert.Matches("^BUG-[A-HJ-NP-Z2-9]{4}$", InviteCodes.New());
    }

    [Fact]
    public void New_IsNotConstant() =>
        Assert.True(Enumerable.Range(0, 50).Select(_ => InviteCodes.New()).Distinct().Count() > 1);
}

public class ActivityTextTests
{
    [Fact]
    public void Text_IncludesUserName() =>
        Assert.Equal("Тикет взят в работу — Петров", ActivityTypes.Text(ActivityTypes.Taken, "Петров"));
}

public class DeadlineRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    [Fact] public void Past_Rejected() =>
        Assert.Equal(400, Assert.Throws<ApiException>(() => DeadlineRules.Validate(new DateOnly(2026, 12, 8), null, Today)).Status);

    [Fact] public void Today_Allowed() => DeadlineRules.Validate(Today, null, Today);
    [Fact] public void Future_Allowed() => DeadlineRules.Validate(new DateOnly(2027, 1, 1), null, Today);
    [Fact] public void Cleared_Allowed() => DeadlineRules.Validate(null, new DateOnly(2026, 1, 1), Today);
    [Fact] public void UnchangedOldDate_Allowed() => DeadlineRules.Validate(new DateOnly(2026, 11, 8), new DateOnly(2026, 11, 8), Today);
}

public class ConnectionStringsTests
{
    [Fact]
    public void FromUrl_ParsesPostgresUrl()
    {
        var cs = ConnectionStrings.FromUrl("postgres://bugtracker:p%40ss@db.example.com:5433/bugdb");
        Assert.Contains("Host=db.example.com;", cs);
        Assert.Contains("Port=5433;", cs);
        Assert.Contains("Database=bugdb;", cs);
        Assert.Contains("Username=bugtracker;", cs);
        Assert.Contains("Password=p@ss;", cs);
    }

    [Fact]
    public void FromUrl_UsesDefaultPort()
    {
        Assert.Contains("Port=5432;", ConnectionStrings.FromUrl("postgresql://u:p@host/db"));
    }
}
