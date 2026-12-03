using DealerManager.Application.IService.Identity;
using DealerManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
namespace DealerManager.Infrastructure.Service.Identity;

public sealed class AccountAccessService(DealerManagerDbContext db) : IAccountAccessService
{
    public Task<bool> IsActive(int userId, CancellationToken token = default)
        => db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive
            && (u.DealershipId == null || (u.DealershipId > 0 && u.Dealership.IsActive)), token);
}
