using BugTracker.Api.Data;
using BugTracker.Api.Data.Entities;
using BugTracker.Api.Dtos;
using BugTracker.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class TicketsController(AppDbContext db, ProjectAccess access, ActivityService activity, AttachmentStorage storage) : ControllerBase
{
    private static readonly ProjectRole[] ReviewRoles = [ProjectRole.Tester, ProjectRole.Admin];

    // ---------- Список и создание ----------

    [HttpGet("projects/{projectId:guid}/tickets")]
    public async Task<PageDto<TicketListItemDto>> List(Guid projectId, [FromQuery] TicketQuery q)
    {
        await access.RequireMemberAsync(projectId, User.GetUserId());
        var page = Math.Max(1, q.Page);
        var size = Math.Clamp(q.PageSize, 1, 50);

        var query = db.Tickets.Where(t => t.ProjectId == projectId);
        // Без фильтра по статусу закрытые тикеты скрыты (после подтверждения исправления тикет «исчезает из списка»).
        query = q.Status is { } status ? query.Where(t => t.Status == status) : query.Where(t => t.Status != TicketStatus.Closed);
        if (q.Priority is { } priority) query = query.Where(t => t.Priority == priority);
        if (q.AssigneeId is { } assignee) query = query.Where(t => t.Assignees.Any(a => a.UserId == assignee));
        if (q.DeadlineFrom is { } fromDate) query = query.Where(t => t.Deadline != null && t.Deadline >= fromDate);
        if (q.DeadlineTo is { } toDate) query = query.Where(t => t.Deadline != null && t.Deadline <= toDate);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(t => t.Number)
            .Skip((page - 1) * size).Take(size)
            .Select(t => new TicketListItemDto(t.Id, t.Number, t.Title, t.Priority, t.Status, t.Deadline,
                t.Assignees.Select(a => new PersonDto(a.UserId, a.User!.Name)).ToList()))
            .ToListAsync();
        return new PageDto<TicketListItemDto>(items, total, page, size);
    }

    [HttpPost("projects/{projectId:guid}/tickets")]
    public async Task<TicketListItemDto> Create(Guid projectId, CreateTicketRequest req)
    {
        var uid = User.GetUserId();
        await access.RequireMemberAsync(projectId, uid, ProjectRole.Tester);

        for (var attempt = 0; ; attempt++)
        {
            // Номер внутри проекта: максимальный + 1. При гонке сработает уникальный индекс, и мы повторим попытку.
            var number = (await db.Tickets.Where(t => t.ProjectId == projectId).MaxAsync(t => (int?)t.Number) ?? 0) + 1;
            var ticket = new Ticket
            {
                ProjectId = projectId, Number = number, Title = req.Title.Trim(),
                Description = (req.Description ?? "").Trim(), CreatedById = uid,
            };
            db.Tickets.Add(ticket);
            activity.Add(projectId, ticket.Id, uid, ActivityTypes.Created);
            try
            {
                await db.SaveChangesAsync();
                return new TicketListItemDto(ticket.Id, ticket.Number, ticket.Title, ticket.Priority, ticket.Status, ticket.Deadline, []);
            }
            catch (DbUpdateException) when (attempt < 4)
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    // ---------- Окно тикета ----------

    [HttpGet("tickets/{id:guid}")]
    public async Task<TicketDetailDto> Get(Guid id)
    {
        var ticket = await db.Tickets.AsNoTracking().AsSplitQuery()
            .Include(t => t.Assignees).ThenInclude(a => a.User)
            .Include(t => t.Attachments)
            .Include(t => t.Commits)
            .Include(t => t.Comments).ThenInclude(c => c.Author)
            .FirstOrDefaultAsync(t => t.Id == id) ?? throw new ApiException(404, "Тикет не найден.");
        var member = await access.RequireMemberAsync(ticket.ProjectId, User.GetUserId());

        return new TicketDetailDto(ticket.Id, ticket.ProjectId, ticket.Number, ticket.Title, ticket.Description, ticket.Status,
            ticket.Priority, ticket.Deadline, member.Role,
            ticket.Assignees.Select(a => new PersonDto(a.UserId, a.User!.Name)).ToList(),
            ticket.Attachments.OrderBy(a => a.CreatedAt).Select(a => new AttachmentDto(a.Id, a.FileName, a.Size)).ToList(),
            ticket.Commits.OrderBy(c => c.CreatedAt).Select(c => new CommitDto(c.Id, c.Url, c.CreatedAt)).ToList(),
            ticket.Comments.OrderBy(c => c.CreatedAt).Select(c => new CommentDto(c.Id, c.Author!.Name, c.Text, c.CreatedAt)).ToList());
    }

    // ---------- Админ: приоритет, дедлайн, ответственные ----------

    [HttpPut("tickets/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateTicketRequest req)
    {
        var (ticket, _) = await LoadAsync(id, ProjectRole.Admin);
        DeadlineRules.Validate(req.Deadline, ticket.Deadline, DateOnly.FromDateTime(DateTime.Now));
        ticket.Priority = req.Priority;
        ticket.Deadline = req.Deadline;
        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, User.GetUserId(), ActivityTypes.Updated);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("tickets/{id:guid}/assignees")]
    public async Task<IActionResult> SetAssignees(Guid id, AssigneesRequest req)
    {
        var (ticket, _) = await LoadAsync(id, ProjectRole.Admin);
        var wanted = req.UserIds.Distinct().ToList();
        var developers = await db.ProjectMembers
            .Where(m => m.ProjectId == ticket.ProjectId && m.Role == ProjectRole.Developer && wanted.Contains(m.UserId))
            .Select(m => m.UserId).ToListAsync();
        if (developers.Count != wanted.Count)
            throw new ApiException(400, "Ответственными можно назначать только разработчиков проекта.");

        foreach (var a in ticket.Assignees.Where(a => !wanted.Contains(a.UserId)).ToList()) db.TicketAssignees.Remove(a);
        foreach (var userId in wanted.Where(w => ticket.Assignees.All(a => a.UserId != w)))
            db.TicketAssignees.Add(new TicketAssignee { TicketId = ticket.Id, UserId = userId });

        // Назначенному разработчику тикет сразу «в процессе»; если ответственных не осталось, тикет снова «новый».
        if (wanted.Count > 0 && ticket.Status == TicketStatus.New) ticket.Status = TicketStatus.InProgress;
        else if (wanted.Count == 0 && ticket.Status == TicketStatus.InProgress) ticket.Status = TicketStatus.New;

        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, User.GetUserId(), ActivityTypes.Assigned);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Разработчик ----------

    [HttpPost("tickets/{id:guid}/take")]
    public async Task<IActionResult> Take(Guid id)
    {
        var uid = User.GetUserId();
        var (ticket, _) = await LoadAsync(id, ProjectRole.Developer);
        ticket.Status = TicketWorkflow.Take(ticket.Status);
        if (ticket.Assignees.All(a => a.UserId != uid))
            db.TicketAssignees.Add(new TicketAssignee { TicketId = ticket.Id, UserId = uid });
        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, uid, ActivityTypes.Taken);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/commit")]
    public async Task<IActionResult> AttachCommit(Guid id, CommitRequest req)
    {
        var uid = User.GetUserId();
        var (ticket, _) = await LoadAsync(id, ProjectRole.Developer);
        if (ticket.Assignees.All(a => a.UserId != uid))
            throw new ApiException(403, "Прикрепить коммит может только ответственный разработчик.");
        var url = req.Url.Trim();
        if (!RepoLinks.TryParseCommit(url, out _, out _, out _))
            throw new ApiException(400, $"Ссылка должна вести на коммит в {RepoLinks.SupportedText}, например https://github.com/владелец/репозиторий/commit/хеш.");
        var repoUrl = await db.Projects.Where(p => p.Id == ticket.ProjectId).Select(p => p.RepoUrl).FirstOrDefaultAsync();
        if (!RepoLinks.CommitBelongsToRepo(url, repoUrl))
            throw new ApiException(400, $"Коммит должен быть из репозитория проекта: {repoUrl}.");

        ticket.Status = TicketWorkflow.AttachCommit(ticket.Status);
        db.TicketCommits.Add(new TicketCommit { TicketId = ticket.Id, Url = url, AddedById = uid });
        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, uid, ActivityTypes.Commit);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Тестировщик ----------

    [HttpPost("tickets/{id:guid}/accept")]
    public async Task<IActionResult> Accept(Guid id)
    {
        var (ticket, _) = await LoadAsync(id, ProjectRole.Tester);
        ticket.Status = TicketWorkflow.Accept(ticket.Status);
        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, User.GetUserId(), ActivityTypes.Accepted);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("tickets/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id)
    {
        var (ticket, _) = await LoadAsync(id, ProjectRole.Tester);
        ticket.Status = TicketWorkflow.Reject(ticket.Status);
        ticket.UpdatedAt = DateTime.UtcNow;
        activity.Add(ticket.ProjectId, ticket.Id, User.GetUserId(), ActivityTypes.Rejected);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Комментарии ----------

    [HttpPost("tickets/{id:guid}/comments")]
    public async Task<IActionResult> AddComment(Guid id, CommentRequest req)
    {
        var uid = User.GetUserId();
        var (ticket, _) = await LoadAsync(id);
        db.Comments.Add(new Comment { TicketId = ticket.Id, AuthorId = uid, Text = req.Text.Trim() });
        activity.Add(ticket.ProjectId, ticket.Id, uid, ActivityTypes.Commented);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Вложения ----------

    [HttpPost("tickets/{id:guid}/attachments")]
    [RequestSizeLimit(AttachmentStorage.MaxBytes + 2_000_000)]
    public async Task<IActionResult> Upload(Guid id, IFormFile file)
    {
        var uid = User.GetUserId();
        var (ticket, _) = await LoadAsync(id, ReviewRoles);
        var ext = Path.GetExtension(file.FileName);
        if (file.Length == 0) throw new ApiException(400, "Файл пустой.");
        if (file.Length > AttachmentStorage.MaxBytes) throw new ApiException(400, "Файл слишком большой. Загрузите файл до 10 МБ.");
        if (!AttachmentStorage.IsAllowed(ext)) throw new ApiException(400, $"Этот тип файла не поддерживается. Разрешены: {AttachmentStorage.AllowedList}.");
        if (await db.Attachments.CountAsync(a => a.TicketId == ticket.Id) >= AttachmentStorage.MaxPerTicket)
            throw new ApiException(400, $"К тикету можно прикрепить не больше {AttachmentStorage.MaxPerTicket} файлов.");

        var stored = await storage.SaveAsync(ticket.Id, file, ext);
        db.Attachments.Add(new Attachment
        {
            TicketId = ticket.Id, FileName = Path.GetFileName(file.FileName), StoredPath = stored,
            ContentType = AttachmentStorage.ContentType(ext), Size = file.Length, UploadedById = uid,
        });
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("attachments/{id:guid}")]
    public async Task<IActionResult> Download(Guid id)
    {
        var attachment = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new ApiException(404, "Файл не найден.");
        await RequireMemberOfTicketAsync(attachment.TicketId);
        var stream = storage.Open(attachment.StoredPath) ?? throw new ApiException(404, "Файл не найден на сервере.");
        var ext = Path.GetExtension(attachment.StoredPath);
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Картинки показываем прямо в браузере, остальное скачивается.
        return AttachmentStorage.IsImage(ext)
            ? File(stream, AttachmentStorage.ContentType(ext))
            : File(stream, AttachmentStorage.ContentType(ext), attachment.FileName);
    }

    [HttpDelete("attachments/{id:guid}")]
    public async Task<IActionResult> DeleteAttachment(Guid id)
    {
        var attachment = await db.Attachments.FirstOrDefaultAsync(a => a.Id == id)
            ?? throw new ApiException(404, "Файл не найден.");
        var projectId = await db.Tickets.Where(t => t.Id == attachment.TicketId).Select(t => t.ProjectId).FirstAsync();
        await access.RequireMemberAsync(projectId, User.GetUserId(), ReviewRoles);
        db.Attachments.Remove(attachment);
        await db.SaveChangesAsync();
        storage.Delete(attachment.StoredPath);
        return NoContent();
    }

    // ---------- Вспомогательное ----------

    /// <summary>Загружает тикет (с ответственными) и проверяет, что пользователь участник проекта с нужной ролью.</summary>
    private async Task<(Ticket Ticket, ProjectMember Member)> LoadAsync(Guid ticketId, params ProjectRole[] roles)
    {
        var ticket = await db.Tickets.Include(t => t.Assignees).FirstOrDefaultAsync(t => t.Id == ticketId)
            ?? throw new ApiException(404, "Тикет не найден.");
        var member = await access.RequireMemberAsync(ticket.ProjectId, User.GetUserId(), roles);
        return (ticket, member);
    }

    private async Task RequireMemberOfTicketAsync(Guid ticketId)
    {
        var projectId = await db.Tickets.Where(t => t.Id == ticketId).Select(t => t.ProjectId).FirstOrDefaultAsync();
        await access.RequireMemberAsync(projectId, User.GetUserId());
    }
}
