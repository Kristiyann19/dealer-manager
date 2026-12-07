#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Application.IService.Validations.Candidate
{
    public interface IPurchaseCandidateValidationService
    {
        void ValidateProperties(PurchaseCandidateRequest request);
        Task PurchaseValidation(CandidateEntity candidate, CancellationToken cancellationToken);
        void CapitalAccountValidation([NotNull] CapitalAccount? account);
        void AvailableCapitalValidation(decimal availableCapital, decimal purchasePrice);
    }
}
