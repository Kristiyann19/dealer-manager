using DealerManager.Application.FilterDtos.Candidate;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Application.IRepository.Candidate
{
    public interface ICandidateRepository : IBaseRepository<CandidateEntity, CandidateFilterDto>
    {
    }
}
