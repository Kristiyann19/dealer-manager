using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Finance
{
    public interface IFinancialTransactionRepository : IBaseRepository<FinancialTransaction, FilterDto<FinancialTransaction>>
    {
    }
}
