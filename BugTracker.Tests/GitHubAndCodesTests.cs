using BugTracker.Api.Services;

namespace BugTracker.Tests;

public class RepoLinksTests
{
    [Theory]
    [InlineData("https://github.com/team/shop", "https://github.com/team/shop")]
    [InlineData("https://github.com/team/shop/", "https://github.com/team/shop")]
    [InlineData("https://github.com/team/shop.git", "https://github.com/team/shop")]
    [InlineData("  https://github.com/Team/Shop  ", "https://github.com/Team/Shop")]
    [InlineData("https://www.github.com/team/shop", "https://github.com/team/shop")]
    [InlineData("https://gitlab.com/team/shop", "https://gitlab.com/team/shop")]
    [InlineData("https://gitlab.com/group/sub/shop.git", "https://gitlab.com/group/sub/shop")]
    [InlineData("https://bitbucket.org/team/shop", "https://bitbucket.org/team/shop")]
    public void NormalizeRepo_Accepts(string input, string expected) =>
        Assert.Equal(expected, RepoLinks.NormalizeRepo(input));

    [Theory]
    [InlineData("")]
    [InlineData("http://github.com/team/shop")]
    [InlineData("https://example.com/team/shop")]
    [InlineData("https://github.com/team")]
    [InlineData("https://github.com/team/shop/issues")]
    [InlineData("https://gitlab.com/team")]
    [InlineData("https://gitlab.com/team/shop/-/tree/main")]
    [InlineData("https://bitbucket.org/team/shop/src/main")]
    [InlineData("https://github.com:8443/team/shop")]
    [InlineData("https://github.com/team/shop?tab=readme")]
    public void NormalizeRepo_Rejects(string input) => Assert.Null(RepoLinks.NormalizeRepo(input));

    [Theory]
    [InlineData("https://github.com/team/shop/commit/A3F9C21", "github.com", "team/shop", "A3F9C21")]
    [InlineData("https://gitlab.com/group/sub/shop/-/commit/a3f9c21b", "gitlab.com", "group/sub/shop", "a3f9c21b")]
    [InlineData("https://gitlab.com/team/shop/commit/a3f9c21", "gitlab.com", "team/shop", "a3f9c21")]
    [InlineData("https://bitbucket.org/team/shop/commits/a3f9c21d4", "bitbucket.org", "team/shop", "a3f9c21d4")]
    public void TryParseCommit_ParsesParts(string url, string host, string repo, string hash)
    {
        Assert.True(RepoLinks.TryParseCommit(url, out var h, out var r, out var c));
        Assert.Equal((host, repo, hash), (h, r, c));
    }

    [Theory]
    [InlineData("https://github.com/team/shop/commit/abc")]              // слишком короткий хеш
    [InlineData("https://github.com/team/shop/pull/12")]
    [InlineData("https://github.com/team/shop/commits/a3f9c21")]         // у GitHub «commit», а не «commits»
    [InlineData("https://github.com/team/shop/commit/zzzzzzz")]
    [InlineData("https://bitbucket.org/team/shop/commit/a3f9c21")]       // у Bitbucket «commits»
    [InlineData("https://gitlab.com/team/-/commit/a3f9c21")]             // нет репозитория
    [InlineData("https://example.com/team/shop/commit/a3f9c21")]
    [InlineData("javascript:alert(1)")]
    public void TryParseCommit_Rejects(string url) => Assert.False(RepoLinks.TryParseCommit(url, out _, out _, out _));

    [Fact]
    public void CommitBelongsToRepo_ChecksServiceAndPath()
    {
        const string commit = "https://github.com/team/shop/commit/a3f9c21";
        Assert.True(RepoLinks.CommitBelongsToRepo(commit, "https://github.com/team/shop"));
        Assert.True(RepoLinks.CommitBelongsToRepo(commit, "https://github.com/TEAM/Shop.git")); // регистр и .git не важны
        Assert.True(RepoLinks.CommitBelongsToRepo(commit, null));                               // репозиторий не задан
        Assert.False(RepoLinks.CommitBelongsToRepo(commit, "https://github.com/team/other"));
        Assert.False(RepoLinks.CommitBelongsToRepo(commit, "https://gitlab.com/team/shop"));    // другой сервис
        Assert.True(RepoLinks.CommitBelongsToRepo("https://gitlab.com/g/sub/shop/-/commit/a3f9c21", "https://gitlab.com/g/sub/shop"));
    }

    [Fact]
    public void ShortHash_IsSevenLowercaseChars() =>
        Assert.Equal("a3f9c21", RepoLinks.ShortHash("https://github.com/team/shop/commit/A3F9C21BBBB"));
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
