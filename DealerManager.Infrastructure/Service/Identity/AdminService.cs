using AutoMapper;
using AutoMapper.QueryableExtensions;
using DealerManager.Application.Dtos.Admin;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.Identity;
using DealerManager.Domain.Common;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace DealerManager.Infrastructure.Service.Identity;

public sealed class AdminService(DealerManagerDbContext db, IMapper mapper, UserManager<ApplicationUser> users,
    ICurrentUserContext current, IUnitOfWork unitOfWork, TimeProvider clock) : IAdminService
{
    // Platform administration queries Identity tables only; business tenant filters remain intact.
    private IQueryable<Dealership> VisibleDealerships => db.Dealerships.Where(d => d.Id > 0);
    private IQueryable<ApplicationUser> VisibleUsers => db.Users.Where(u => u.DealershipId == null || u.DealershipId > 0);

    private async Task<ApplicationUser> RequireAdmin(CancellationToken token)
    {
        var actor = current.IsAuthenticated && current.UserId is { } id
            ? await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, token) : null;
        if (actor == null || !actor.IsActive || !await users.IsInRoleAsync(actor, ApplicationRoles.Admin))
            throw new AdminOperationException("Administrator access required.", 403, "forbidden");
        return actor;
    }
    public async Task<AdminOverviewDto> Overview(CancellationToken token)
    {
        await RequireAdmin(token);
        var total = await VisibleDealerships.CountAsync(token);
        var active = await VisibleDealerships.CountAsync(d => d.IsActive, token);
        var adminIds = from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id
                       where role.Name == ApplicationRoles.Admin select membership.UserId;
        return new(total, active, total - active, await VisibleUsers.CountAsync(token), await VisibleUsers.CountAsync(u => adminIds.Contains(u.Id), token));
    }
    public async Task<AdminPage<AdminDealershipDto>> Dealerships(AdminListQuery query, CancellationToken token)
    {
        await RequireAdmin(token); Validate(query);
        var source = VisibleDealerships.AsNoTracking();
        if (query.IsActive.HasValue) source = source.Where(d => d.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var search = query.Search.Trim().ToLower(); source = source.Where(d => d.Name.ToLower().Contains(search)); }
        return new(await source.OrderByDescending(d => d.Id).Skip(query.Offset).Take(query.Limit)
            .ProjectTo<AdminDealershipDto>(mapper.ConfigurationProvider).ToListAsync(token), await source.CountAsync(token));
    }
    public async Task<AdminDealershipDetailsDto> Dealership(int id, AdminListQuery query, CancellationToken token)
    {
        await RequireAdmin(token); Validate(query);
        var dealership = await VisibleDealerships.AsNoTracking().Where(d => d.Id == id)
            .ProjectTo<AdminDealershipDto>(mapper.ConfigurationProvider).SingleOrDefaultAsync(token) ?? throw Missing();
        return new(dealership, await UserPage(VisibleUsers.Where(u => u.DealershipId == id), query, token));
    }
    public async Task<AdminPage<AdminUserDto>> Users(AdminListQuery query, CancellationToken token)
    {
        await RequireAdmin(token); Validate(query);
        return await UserPage(VisibleUsers, query, token);
    }
    private async Task<AdminPage<AdminUserDto>> UserPage(IQueryable<ApplicationUser> source, AdminListQuery query, CancellationToken token)
    {
        source = source.AsNoTracking();
        if (query.IsActive.HasValue) source = source.Where(u => u.IsActive == query.IsActive.Value);
        if (!string.IsNullOrWhiteSpace(query.Search)) { var search = query.Search.Trim().ToLower(); source = source.Where(u => u.Email.ToLower().Contains(search) || (u.Dealership != null && u.Dealership.Name.ToLower().Contains(search))); }
        var total = await source.CountAsync(token);
        var items = await source.OrderByDescending(u => u.Id).Skip(query.Offset).Take(query.Limit).ProjectTo<AdminUserDto>(mapper.ConfigurationProvider).ToListAsync(token);
        var ids = items.Select(u => u.Id).ToArray();
        var memberships = await (from membership in db.UserRoles join role in db.Roles on membership.RoleId equals role.Id
                                 where ids.Contains(membership.UserId) select new { membership.UserId, role.Name }).ToListAsync(token);
        foreach (var item in items)
        {
            item.Roles = memberships.Where(r => r.UserId == item.Id).Select(r => r.Name).OrderBy(n => n).ToArray();
            item.CanManage = item.Id != current.UserId && !item.Roles.Contains(ApplicationRoles.Admin);
        }
        return new(items, total);
    }
    public async Task<AdminPage<AdminAuditDto>> Audit(AdminListQuery query, CancellationToken token)
    {
        await RequireAdmin(token); Validate(query);
        var source = db.AdminAuditEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search)) { var search = query.Search.Trim().ToLower(); source = source.Where(e => e.ActorEmail.ToLower().Contains(search) || e.TargetLabel.ToLower().Contains(search) || e.Reason.ToLower().Contains(search)); }
        return new(await source.OrderByDescending(e => e.Id).Skip(query.Offset).Take(query.Limit)
            .ProjectTo<AdminAuditDto>(mapper.ConfigurationProvider).ToListAsync(token), await source.CountAsync(token));
    }
    public async Task SetDealershipAccess(int id, AdminAccessRequest request, CancellationToken token)
    {
        Validate(request);
        await unitOfWork.ExecuteInTransaction(async cancellation => {
            var actor = await RequireAdmin(cancellation);
            var dealership = await VisibleDealerships.SingleOrDefaultAsync(d => d.Id == id, cancellation) ?? throw Missing();
            // Never disable an administrative account indirectly through its membership.
            var members = await db.Users.Where(u => u.DealershipId == id).ToListAsync(cancellation);
            foreach (var member in members)
                if (member.Id == actor.Id || await users.IsInRoleAsync(member, ApplicationRoles.Admin)) throw Protected();
            CheckExpected(dealership.IsActive, request);
            if (dealership.IsActive == request.IsActive) return false;
            dealership.IsActive = request.IsActive!.Value;
            foreach (var member in members) EnsureSucceeded(await users.UpdateSecurityStampAsync(member));
            AddAudit(actor, dealership.IsActive ? AdminAuditAction.DealershipActivated : AdminAuditAction.DealershipSuspended, id, dealership.Name, request.Reason);
            await unitOfWork.SaveChangesAsync(cancellation);
            return true;
        }, token);
    }
    public async Task SetUserAccess(int id, AdminAccessRequest request, CancellationToken token)
    {
        Validate(request);
        await unitOfWork.ExecuteInTransaction(async cancellation => {
            var actor = await RequireAdmin(cancellation);
            var user = await VisibleUsers.SingleOrDefaultAsync(u => u.Id == id, cancellation) ?? throw Missing();
            if (id == actor.Id || await users.IsInRoleAsync(user, ApplicationRoles.Admin)) throw Protected();
            CheckExpected(user.IsActive, request);
            if (user.IsActive == request.IsActive) return false;
            user.IsActive = request.IsActive!.Value;
            EnsureSucceeded(await users.UpdateSecurityStampAsync(user));
            AddAudit(actor, user.IsActive ? AdminAuditAction.UserActivated : AdminAuditAction.UserSuspended, id, user.Email!, request.Reason);
            await unitOfWork.SaveChangesAsync(cancellation);
            return true;
        }, token);
    }
    private void AddAudit(ApplicationUser actor, AdminAuditAction action, int targetId, string target, string reason)
        => db.AdminAuditEntries.Add(new() { ActorUserId = actor.Id, ActorEmail = actor.Email!, Action = action, TargetId = targetId, TargetLabel = target, Reason = reason.Trim(), CreatedAt = clock.GetUtcNow() });
    private static void Validate(object value) => Validator.ValidateObject(value, new ValidationContext(value), true);
    private static void EnsureSucceeded(IdentityResult result)
    { if (!result.Succeeded) throw new AdminOperationException("The account changed. Reload and retry.", 409, "conflict"); }
    private static void CheckExpected(bool actual, AdminAccessRequest request)
    { if (actual != request.ExpectedIsActive) throw new AdminOperationException("The access state has changed. Reload and retry.", 409, "conflict"); }
    private static AdminOperationException Missing() => new("Resource not found.", 404, "notFound");
    private static AdminOperationException Protected() => new("Administrator accounts cannot be suspended here.", 409, "protectedAccount");
}
