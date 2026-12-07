using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Candidate;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Candidate
{
    public class CandidateEstimateRepository : BaseRepository<CandidateEstimate, FilterDto<CandidateEstimate>, DealerManagerDbContext>, ICandidateEstimateRepository
    {
        public CandidateEstimateRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
