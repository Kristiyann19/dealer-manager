using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Application.IService.Validations.Candidate
{
    public interface ICandidateEstimateValidationService
    {
        void ValidateProperties(CreateCandidateEstimateRequest request);
        void CreateValidation(CandidateEntity candidate, CreateCandidateEstimateRequest request);
        void VersionValidation(int highestVersion);
        void PreviewValidation(CandidateEntity candidate, CreateCandidateEstimateRequest request);
        void AuctionCalculationValidation(CandidateEstimate estimate);
    }
}
