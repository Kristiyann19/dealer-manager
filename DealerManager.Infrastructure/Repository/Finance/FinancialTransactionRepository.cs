using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Finance;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Finance
{
    public class FinancialTransactionRepository : BaseRepository<FinancialTransaction, FilterDto<FinancialTransaction>, DealerManagerDbContext>, IFinancialTransactionRepository
    {
        public FinancialTransactionRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
