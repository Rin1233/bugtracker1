using BugTracker.Api.Data;
using BugTracker.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Api.Services;

/// <summary>Проверка прав: каждый метод API вызывает её, а не полагается на скрытые кнопки.</summary>
public class ProjectAccess(AppDbContext db)
{
    /// <summary>Возвращает участие пользователя в проекте. Не участник: 404. Роль не подходит: 403.</summary>
    public async Task<ProjectMember> RequireMemberAsync(Guid projectId, Guid userId, params ProjectRole[] roles)
    {
        var member = await db.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId)
            ?? throw new ApiException(404, "Проект не найден.");
        if (roles.Length > 0 && !roles.Contains(member.Role))
            throw new ApiException(403, "Недостаточно прав.");
        return member;
    }

    public Task<bool> HasOtherAdminAsync(Guid projectId, Guid exceptUserId) =>
        db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId != exceptUserId && m.Role == ProjectRole.Admin);

    /// <summary>Убирает пользователя из ответственных во всех тикетах проекта.</summary>
    public Task RemoveAssigneeFromProjectAsync(Guid projectId, Guid userId) =>
        db.TicketAssignees
            .Where(a => a.UserId == userId && db.Tickets.Any(t => t.Id == a.TicketId && t.ProjectId == projectId))
            .ExecuteDeleteAsync();
}
