using System.ComponentModel.DataAnnotations;
using BugTracker.Api.Data.Entities;

namespace BugTracker.Api.Dtos;

// ---------- Ответы ----------
public record ProjectDto(Guid Id, string Name, ProjectRole Role);
public record UpdateDto(Guid TicketId, int Number, string Text, DateTime CreatedAt);
public record ProjectInfoDto(Guid Id, string Name, string? RepoUrl, ProjectRole Role, Dictionary<string, int> Counts, List<UpdateDto> Updates);
public record MemberDto(Guid UserId, string Name, string Email, ProjectRole Role);
public record InvitationDto(string Code, DateTime ExpiresAt);
public record PersonDto(Guid Id, string Name);
public record PageDto<T>(List<T> Items, int Total, int Page, int PageSize);
public record CommitItemDto(Guid TicketId, int Number, string Url, string Message, DateTime CreatedAt);
public record SoftwareDto(string? RepoUrl, List<CommitItemDto> Items, int Total, int Page, int PageSize);

public record TicketListItemDto(Guid Id, int Number, string Title, TicketPriority? Priority, TicketStatus Status,
    DateOnly? Deadline, List<PersonDto> Assignees);
public record AttachmentDto(Guid Id, string FileName, long Size);
public record CommitDto(Guid Id, string Url, DateTime CreatedAt);
public record CommentDto(Guid Id, string Author, string Text, DateTime CreatedAt);
public record TicketDetailDto(Guid Id, Guid ProjectId, int Number, string Title, string Description, TicketStatus Status,
    TicketPriority? Priority, DateOnly? Deadline, ProjectRole Role, List<PersonDto> Assignees,
    List<AttachmentDto> Attachments, List<CommitDto> Commits, List<CommentDto> Comments);

// ---------- Запросы ----------
public record CreateProjectRequest(
    [Required(ErrorMessage = "Введите название проекта."), MaxLength(100, ErrorMessage = "Название не длиннее 100 символов.")] string Name,
    string? RepoUrl);

public record JoinRequest([Required(ErrorMessage = "Введите код приглашения.")] string Code);
public record RoleRequest([Required(ErrorMessage = "Укажите роль.")] ProjectRole? Role);

public record CreateTicketRequest(
    [Required(ErrorMessage = "Заполните заголовок: без него тикет не сохранить."), MaxLength(200, ErrorMessage = "Заголовок не длиннее 200 символов.")] string Title,
    [MaxLength(10000, ErrorMessage = "Описание слишком длинное (до 10 000 символов).")] string? Description);

public record UpdateTicketRequest(TicketPriority? Priority, DateOnly? Deadline);
public record AssigneesRequest(List<Guid> UserIds);
public record CommitRequest([Required(ErrorMessage = "Вставьте ссылку на коммит.")] string Url);
public record CommentRequest([Required(ErrorMessage = "Введите текст комментария."), MaxLength(2000, ErrorMessage = "Комментарий не длиннее 2000 символов.")] string Text);

/// <summary>Параметры фильтра списка тикетов (строка запроса).</summary>
public class TicketQuery
{
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? DeadlineFrom { get; set; }
    public DateOnly? DeadlineTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
