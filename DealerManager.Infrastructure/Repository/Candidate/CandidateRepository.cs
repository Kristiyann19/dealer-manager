using DealerManager.Application.FilterDtos.Candidate;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;
using DealerManager.Application.IRepository.Candidate;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Candidate
{
    public class CandidateRepository : BaseRepository<CandidateEntity, CandidateFilterDto, DealerManagerDbContext>, ICandidateRepository
    {
        public CandidateRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
