using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Finance;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Finance
{
    public class CapitalAccountRepository : BaseRepository<CapitalAccount, FilterDto<CapitalAccount>, DealerManagerDbContext>, ICapitalAccountRepository
    {
        public CapitalAccountRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
