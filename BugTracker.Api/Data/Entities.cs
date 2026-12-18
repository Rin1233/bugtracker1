namespace BugTracker.Api.Data.Entities;

public enum ProjectRole { Admin, Developer, Tester }
public enum TicketStatus { New, InProgress, InReview, Closed }
public enum TicketPriority { High, Medium, Low }

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? RepoUrl { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<ProjectMember> Members { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
}

/// <summary>Участие пользователя в проекте. Роль хранится здесь, а не у пользователя.</summary>
public class ProjectMember
{
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public ProjectRole Role { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class Invitation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Code { get; set; } = "";
    public Guid CreatedById { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Revoked { get; set; }
}

public class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }
    /// <summary>Номер тикета внутри проекта (#47).</summary>
    public int Number { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public TicketPriority? Priority { get; set; }
    public DateOnly? Deadline { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<TicketAssignee> Assignees { get; set; } = [];
    public List<Attachment> Attachments { get; set; } = [];
    public List<TicketCommit> Commits { get; set; } = [];
    public List<Comment> Comments { get; set; } = [];
}

public class TicketAssignee
{
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
}

public class Attachment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public string FileName { get; set; } = "";
    public string StoredPath { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }
    public Guid UploadedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TicketCommit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public string Url { get; set; } = "";
    public Guid AddedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TicketId { get; set; }
    public Guid AuthorId { get; set; }
    public User? Author { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Журнал событий проекта: из него строится блок «Последние обновления».</summary>
public class ActivityLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid? TicketId { get; set; }
    public Guid UserId { get; set; }
    public string Type { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
