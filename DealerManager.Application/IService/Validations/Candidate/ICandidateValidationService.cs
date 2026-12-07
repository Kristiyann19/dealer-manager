#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.FilterDtos.Candidate;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Application.IService.Validations.Candidate
{
    public interface ICandidateValidationService
    {
        void ValidateProperties([NotNull] object? request);
        void CandidateExistsValidation([NotNull] CandidateEntity? candidate);
        void CreateValidation(CreateCandidateRequest request);
        void FilterValidation(CandidateFilterDto filter);
        void ApproveValidation(CandidateEntity candidate);
        void RejectValidation(CandidateEntity candidate);
        void AuctionDetailsValidation(CandidateAuctionDetailsDto request);
        void UpdateAuctionDetailsValidation(CandidateEntity candidate);
    }
}
