#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Infrastructure.Service.Validations.Candidate
{
    public class PurchaseCandidateValidationService : IPurchaseCandidateValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly ICandidateValidationService candidateValidationService;
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public PurchaseCandidateValidationService(IDomainValidatorService domainValidatorService,
            ICandidateValidationService candidateValidationService, IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this.domainValidatorService = domainValidatorService;
            this.candidateValidationService = candidateValidationService;
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public void ValidateProperties(PurchaseCandidateRequest request) => candidateValidationService.ValidateProperties(request);

        public async Task PurchaseValidation(CandidateEntity candidate, CancellationToken cancellationToken)
        {
            candidateValidationService.CandidateExistsValidation(candidate);
            if (candidate.AcquisitionType == CandidateAcquisitionType.Auction)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotPurchaseWithoutConfirmedAuctionOutcome, errorText: "Auction purchase requires a confirmed auction outcome, which is not supported yet.");
            if (candidate.Status != CandidateStatus.Approved)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotPurchaseUnlessApproved, errorText: "Only an approved candidate can be purchased.");
            if (await unitOfWork.Vehicles.AnyEntity(vehicle => vehicle.SourceCandidateId == candidate.Id, cancellationToken))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AlreadyPurchased, errorText: "A vehicle already exists for this candidate.");
            if (candidate.CandidateEstimates.Count == 0)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotPurchaseWithoutEstimate, errorText: "A financial estimate is required before purchase.");
            if (candidate.CandidateEstimates.Any(estimate => estimate.IsDecisionSnapshot))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_DecisionSnapshotAlreadyExists, errorText: "A decision snapshot already exists. Historical estimates cannot be replaced.");
            if (candidate.Year is not { } year || year < 1886 || year > timeProvider.GetUtcNow().Year + 1)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_ValidYearRequiredForPurchase, errorText: "A valid candidate year is required before purchase.");
        }

        public void CapitalAccountValidation([NotNull] CapitalAccount? account)
        {
            if (account == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CapitalAccountNotFound, errorText: "Capital account not found.");
            if (!account.IsActive)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CapitalAccountInactive, errorText: "The capital account is inactive.");
            if (!string.Equals(account.Currency.Trim(), "EUR", StringComparison.OrdinalIgnoreCase))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CapitalAccountCurrencyMustBeEur, errorText: "Vehicle purchases require an EUR capital account.");
        }

        public void AvailableCapitalValidation(decimal availableCapital, decimal purchasePrice)
        {
            if (availableCapital < purchasePrice)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InsufficientCapital, errorText: "Insufficient available capital for this purchase.");
        }
    }
}
