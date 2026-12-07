using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Candidate
{
    public interface ICandidateEstimateRepository : IBaseRepository<CandidateEstimate, FilterDto<CandidateEstimate>>
    {
    }
}
