using DealerManager.Application.Dtos.Admin;
using DealerManager.Application.IService.Identity;
using DealerManager.WebAPI.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DealerManager.Controllers;

[ApiController, Route("api/admin"), Authorize(Policy = AuthorizationPolicies.AdminOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdminController(IAdminService admin) : ControllerBase
{
    [HttpGet("overview")] public Task<AdminOverviewDto> Overview(CancellationToken token) => admin.Overview(token);
    [HttpGet("dealerships")] public Task<AdminPage<AdminDealershipDto>> Dealerships([FromQuery] AdminListQuery query, CancellationToken token) => admin.Dealerships(query, token);
    [HttpGet("dealerships/{id:int}")] public Task<AdminDealershipDetailsDto> Dealership(int id, [FromQuery] AdminListQuery query, CancellationToken token) => admin.Dealership(id, query, token);
    [HttpGet("users")] public Task<AdminPage<AdminUserDto>> Users([FromQuery] AdminListQuery query, CancellationToken token) => admin.Users(query, token);
    [HttpGet("audit")] public Task<AdminPage<AdminAuditDto>> Audit([FromQuery] AdminListQuery query, CancellationToken token) => admin.Audit(query, token);
    [HttpPatch("dealerships/{id:int}/access")]
    public async Task<IActionResult> DealershipAccess(int id, AdminAccessRequest request, CancellationToken token)
    { await admin.SetDealershipAccess(id, request, token); return NoContent(); }
    [HttpPatch("users/{id:int}/access")]
    public async Task<IActionResult> UserAccess(int id, AdminAccessRequest request, CancellationToken token)
    { await admin.SetUserAccess(id, request, token); return NoContent(); }
}
