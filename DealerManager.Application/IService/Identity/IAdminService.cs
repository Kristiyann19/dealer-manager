using DealerManager.Application.Dtos.Admin;
namespace DealerManager.Application.IService.Identity;

public interface IAdminService
{
    Task<AdminOverviewDto> Overview(CancellationToken token);
    Task<AdminPage<AdminDealershipDto>> Dealerships(AdminListQuery query, CancellationToken token);
    Task<AdminDealershipDetailsDto> Dealership(int id, AdminListQuery query, CancellationToken token);
    Task<AdminPage<AdminUserDto>> Users(AdminListQuery query, CancellationToken token);
    Task<AdminPage<AdminAuditDto>> Audit(AdminListQuery query, CancellationToken token);
    Task SetDealershipAccess(int id, AdminAccessRequest request, CancellationToken token);
    Task SetUserAccess(int id, AdminAccessRequest request, CancellationToken token);
}
public sealed class AdminOperationException(string message, int statusCode, string code) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
