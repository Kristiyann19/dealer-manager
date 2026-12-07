using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Finance
{
    public interface ICapitalAccountRepository : IBaseRepository<CapitalAccount, FilterDto<CapitalAccount>>
    {
    }
}
