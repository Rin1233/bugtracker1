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
[Route("api/projects")]
public class ProjectsController(AppDbContext db, ProjectAccess access, ActivityService activity, AttachmentStorage storage) : ControllerBase
{
    // ---------- Проекты ----------

    [HttpGet]
    public async Task<List<ProjectDto>> List()
    {
        var uid = User.GetUserId();
        return await db.ProjectMembers
            .Where(m => m.UserId == uid)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new ProjectDto(m.ProjectId, m.Project!.Name, m.Role))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ProjectDto> Create(CreateProjectRequest req)
    {
        string? repo = null;
        if (!string.IsNullOrWhiteSpace(req.RepoUrl))
        {
            repo = RepoLinks.NormalizeRepo(req.RepoUrl)
                ?? throw new ApiException(400, $"Ссылка должна вести на репозиторий {RepoLinks.SupportedText}, например https://github.com/владелец/репозиторий.");
        }
        var project = new Project { Name = req.Name.Trim(), RepoUrl = repo, CreatedById = User.GetUserId() };
        project.Members.Add(new ProjectMember { UserId = User.GetUserId(), Role = ProjectRole.Admin });
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        return new ProjectDto(project.Id, project.Name, ProjectRole.Admin);
    }

    [HttpGet("{id:guid}")]
    public async Task<ProjectInfoDto> Get(Guid id)
    {
        var member = await access.RequireMemberAsync(id, User.GetUserId());
        var project = await db.Projects.AsNoTracking().FirstAsync(p => p.Id == id);
        var grouped = await db.Tickets.Where(t => t.ProjectId == id)
            .GroupBy(t => t.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        var counts = Enum.GetValues<TicketStatus>()
            .ToDictionary(s => s.ToString(), s => grouped.Where(g => g.Status == s).Select(g => g.Count).FirstOrDefault());
        var (updates, _) = await activity.GetPageAsync(id, 0, 3);
        return new ProjectInfoDto(project.Id, project.Name, project.RepoUrl, member.Role, counts, updates);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await access.RequireMemberAsync(id, User.GetUserId(), ProjectRole.Admin);
        var files = await db.Attachments
            .Where(a => db.Tickets.Any(t => t.Id == a.TicketId && t.ProjectId == id))
            .Select(a => a.StoredPath).ToListAsync();
        await db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(); // тикеты, вложения и участники удалятся каскадом
        foreach (var f in files) storage.Delete(f);
        return NoContent();
    }

    [HttpPost("{id:guid}/leave")]
    public async Task<IActionResult> Leave(Guid id)
    {
        var uid = User.GetUserId();
        var member = await access.RequireMemberAsync(id, uid);
        if (member.Role == ProjectRole.Admin && !await access.HasOtherAdminAsync(id, uid))
            throw new ApiException(400, "Вы единственный админ проекта. Назначьте другого админа или удалите проект.");
        await access.RemoveAssigneeFromProjectAsync(id, uid);
        db.ProjectMembers.Remove(member);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Вход по коду ----------

    [HttpPost("join")]
    public async Task<ProjectDto> Join(JoinRequest req)
    {
        var uid = User.GetUserId();
        var code = req.Code.Trim().ToUpperInvariant();
        var invitation = await db.Invitations.FirstOrDefaultAsync(i => i.Code == code)
            ?? throw new ApiException(404, "Код не найден. Проверьте, что он введён без ошибок.");
        if (invitation.Revoked)
            throw new ApiException(410, "Этот код уже использован или заменён новым. Попросите админа создать новый.");
        if (invitation.ExpiresAt <= DateTime.UtcNow)
            throw new ApiException(410, "Срок действия кода истёк. Попросите админа создать новый.");
        if (await db.ProjectMembers.AnyAsync(m => m.ProjectId == invitation.ProjectId && m.UserId == uid))
            throw new ApiException(409, "Вы уже участник этого проекта.");

        // Код одноразовый. «Гасим» его одним запросом, чтобы по одному коду не вошли двое одновременно.
        var consumed = await db.Invitations.Where(i => i.Id == invitation.Id && !i.Revoked)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Revoked, true));
        if (consumed == 0)
            throw new ApiException(410, "Этот код уже использован или заменён новым. Попросите админа создать новый.");

        // Роль по умолчанию разработчик; админ потом меняет её на экране «Участники».
        db.ProjectMembers.Add(new ProjectMember { ProjectId = invitation.ProjectId, UserId = uid, Role = ProjectRole.Developer });
        await db.SaveChangesAsync();
        var name = await db.Projects.Where(p => p.Id == invitation.ProjectId).Select(p => p.Name).FirstAsync();
        return new ProjectDto(invitation.ProjectId, name, ProjectRole.Developer);
    }

    [HttpPost("{id:guid}/invitations")]
    public async Task<InvitationDto> CreateInvitation(Guid id)
    {
        var uid = User.GetUserId();
        await access.RequireMemberAsync(id, uid, ProjectRole.Admin);
        string code;
        var attempts = 0;
        do { code = InviteCodes.New(); }
        while (await db.Invitations.AnyAsync(i => i.Code == code) && ++attempts < 10);
        // Новый код отменяет все прежние действующие коды этого проекта.
        await db.Invitations.Where(i => i.ProjectId == id && !i.Revoked)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Revoked, true));
        var invitation = new Invitation { ProjectId = id, Code = code, CreatedById = uid, ExpiresAt = DateTime.UtcNow.AddDays(7) };
        db.Invitations.Add(invitation);
        await db.SaveChangesAsync();
        return new InvitationDto(invitation.Code, invitation.ExpiresAt);
    }

    // ---------- Участники ----------

    [HttpGet("{id:guid}/members")]
    public async Task<List<MemberDto>> Members(Guid id)
    {
        await access.RequireMemberAsync(id, User.GetUserId());
        return await db.ProjectMembers.Where(m => m.ProjectId == id)
            .OrderBy(m => m.JoinedAt)
            .Select(m => new MemberDto(m.UserId, m.User!.Name, m.User.Email, m.Role))
            .ToListAsync();
    }

    [HttpPut("{id:guid}/members/{userId:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, Guid userId, RoleRequest req)
    {
        await access.RequireMemberAsync(id, User.GetUserId(), ProjectRole.Admin);
        var target = await db.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == id && m.UserId == userId)
            ?? throw new ApiException(404, "Участник не найден.");
        var role = req.Role!.Value;
        if (target.Role == ProjectRole.Admin && role != ProjectRole.Admin && !await access.HasOtherAdminAsync(id, userId))
            throw new ApiException(400, "В проекте должен остаться хотя бы один админ.");
        if (target.Role == ProjectRole.Developer && role != ProjectRole.Developer)
            await access.RemoveAssigneeFromProjectAsync(id, userId);
        target.Role = role;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    public async Task<IActionResult> Kick(Guid id, Guid userId)
    {
        await access.RequireMemberAsync(id, User.GetUserId(), ProjectRole.Admin);
        var target = await db.ProjectMembers.FirstOrDefaultAsync(m => m.ProjectId == id && m.UserId == userId)
            ?? throw new ApiException(404, "Участник не найден.");
        if (target.Role == ProjectRole.Admin && !await access.HasOtherAdminAsync(id, userId))
            throw new ApiException(400, "Нельзя исключить единственного админа проекта.");
        await access.RemoveAssigneeFromProjectAsync(id, userId);
        db.ProjectMembers.Remove(target);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Обновления и ПО ----------

    [HttpGet("{id:guid}/updates")]
    public async Task<PageDto<UpdateDto>> Updates(Guid id, int page = 1, int pageSize = 10)
    {
        await access.RequireMemberAsync(id, User.GetUserId());
        (page, pageSize) = Clamp(page, pageSize);
        var (items, total) = await activity.GetPageAsync(id, (page - 1) * pageSize, pageSize);
        return new PageDto<UpdateDto>(items, total, page, pageSize);
    }

    [HttpGet("{id:guid}/software")]
    public async Task<SoftwareDto> Software(Guid id, int page = 1, int pageSize = 10)
    {
        await access.RequireMemberAsync(id, User.GetUserId());
        (page, pageSize) = Clamp(page, pageSize);
        var repoUrl = await db.Projects.Where(p => p.Id == id).Select(p => p.RepoUrl).FirstOrDefaultAsync();
        var query = db.TicketCommits.Where(c => db.Tickets.Any(t => t.Id == c.TicketId && t.ProjectId == id));
        var total = await query.CountAsync();
        var rows = await query.OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new
            {
                c.TicketId, c.Url, c.CreatedAt,
                Number = db.Tickets.Where(t => t.Id == c.TicketId).Select(t => t.Number).FirstOrDefault(),
            }).ToListAsync();
        var items = rows.Select(r => new CommitItemDto(r.TicketId, r.Number, r.Url, "Коммит " + RepoLinks.ShortHash(r.Url), r.CreatedAt)).ToList();
        return new SoftwareDto(repoUrl, items, total, page, pageSize);
    }

    private static (int Page, int PageSize) Clamp(int page, int pageSize) => (Math.Max(1, page), Math.Clamp(pageSize, 1, 50));
}
