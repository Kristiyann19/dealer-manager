namespace DealerManager.Application.IService.Identity;

public interface IAccountAccessService
{
    Task<bool> IsActive(int userId, CancellationToken token = default);
}
