using BugTracker.Api.Data;
using BugTracker.Api.Data.Entities;
using BugTracker.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Services;

public static class ActivityTypes
{
    public const string Created = "ticket_created";
    public const string Taken = "ticket_taken";
    public const string Commit = "commit_attached";
    public const string Accepted = "fix_accepted";
    public const string Rejected = "sent_back";
    public const string Assigned = "assigned";
    public const string Updated = "ticket_updated";
    public const string Commented = "comment_added";

    public static string Text(string type, string user) => type switch
    {
        Created => $"Создан тикет — {user}",
        Taken => $"Тикет взят в работу — {user}",
        Commit => $"Прикреплён коммит — {user}",
        Accepted => $"Исправление подтверждено — {user}",
        Rejected => $"Возвращён в разработку — {user}",
        Assigned => $"Назначены ответственные — {user}",
        Updated => $"Изменены приоритет или дедлайн — {user}",
        Commented => $"Добавлен комментарий — {user}",
        _ => $"Изменение тикета — {user}",
    };
}

/// <summary>Журнал событий проекта («Последние обновления»).</summary>
public class ActivityService(AppDbContext db)
{
    /// <summary>Добавляет запись в журнал. Сохраняется вместе с остальными изменениями (SaveChanges).</summary>
    public void Add(Guid projectId, Guid ticketId, Guid userId, string type) =>
        db.ActivityLog.Add(new ActivityLog { ProjectId = projectId, TicketId = ticketId, UserId = userId, Type = type });

    public async Task<(List<UpdateDto> Items, int Total)> GetPageAsync(Guid projectId, int skip, int take)
    {
        var query = db.ActivityLog.Where(a => a.ProjectId == projectId && a.TicketId != null);
        var total = await query.CountAsync();
        var rows = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip(skip).Take(take)
            .Select(a => new
            {
                a.TicketId,
                a.Type,
                a.CreatedAt,
                Number = db.Tickets.Where(t => t.Id == a.TicketId).Select(t => t.Number).FirstOrDefault(),
                UserName = db.Users.Where(u => u.Id == a.UserId).Select(u => u.Name).FirstOrDefault(),
            })
            .ToListAsync();
        var items = rows.Select(r => new UpdateDto(r.TicketId!.Value, r.Number, ActivityTypes.Text(r.Type, r.UserName ?? "?"), r.CreatedAt)).ToList();
        return (items, total);
    }
}
