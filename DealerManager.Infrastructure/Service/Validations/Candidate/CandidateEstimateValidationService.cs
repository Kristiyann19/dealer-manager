using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Candidate;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Infrastructure.Service.Validations.Candidate
{
    public class CandidateEstimateValidationService : ICandidateEstimateValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly ICandidateValidationService candidateValidationService;

        public CandidateEstimateValidationService(IDomainValidatorService domainValidatorService, ICandidateValidationService candidateValidationService)
        {
            this.domainValidatorService = domainValidatorService;
            this.candidateValidationService = candidateValidationService;
        }

        public void ValidateProperties(CreateCandidateEstimateRequest request)
        {
            if (request != null && (request.Items == null || request.Items.Count == 0))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateItemsRequired, errorText: "An estimate must contain items.");
            candidateValidationService.ValidateProperties(request);
            foreach (var item in request.Items)
                candidateValidationService.ValidateProperties(item);

            if (request.Items.Count(item => item.Category == CostCategory.Purchase) != 1)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateMustContainExactlyOnePurchaseItem, errorText: "An estimate must contain exactly one Purchase item.");

            if (request.AuctionTerms != null)
            {
                candidateValidationService.ValidateProperties(request.AuctionTerms);
                AuctionFeeValidation(request.AuctionTerms.FeeType, request.AuctionTerms.FeeValue, request.AuctionTerms.MinimumFee);
                foreach (var amount in new[] { request.AuctionTerms.TargetProfit, request.AuctionTerms.FeeValue, request.AuctionTerms.MinimumFee, request.AuctionTerms.Contingency })
                    if (decimal.Round(amount, 2) != amount)
                        domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidMonetaryPrecision, errorText: "Use at most two decimal places.");

                if (request.Items.Any(item => item.Category == CostCategory.AuctionFee))
                    domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionFeeMustBeConfiguredInTerms, errorText: "Configure the auction fee only in auction terms to avoid counting it twice.");
            }
        }

        public void CreateValidation(CandidateEntity candidate, CreateCandidateEstimateRequest request)
        {
            if (candidate.Status is CandidateStatus.Purchased or CandidateStatus.Rejected)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotAddEstimateToClosedCandidate, errorText: "Cannot add an estimate to a purchased or rejected candidate.");
            AuctionTermsValidation(candidate, request);
        }

        public void VersionValidation(int highestVersion)
        {
            if (highestVersion == int.MaxValue)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateVersionLimitReached, errorText: "No further estimate versions can be created.");
        }

        public void PreviewValidation(CandidateEntity candidate, CreateCandidateEstimateRequest request)
        {
            if (candidate.AcquisitionType != CandidateAcquisitionType.Auction)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionCandidateRequired, errorText: "The auction calculator is only available for auction candidates.");
            if (candidate.Status is CandidateStatus.Purchased or CandidateStatus.Rejected)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotEvaluateClosedCandidate, errorText: "A closed candidate cannot be evaluated.");
            AuctionTermsValidation(candidate, request);
        }

        private void AuctionTermsValidation(CandidateEntity candidate, CreateCandidateEstimateRequest request)
        {
            if (candidate.AcquisitionType == CandidateAcquisitionType.DirectPurchase && request.AuctionTerms != null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionTermsNotAllowedForDirectPurchase, errorText: "Direct purchases cannot have auction terms.");
            if (candidate.AcquisitionType == CandidateAcquisitionType.Auction && request.AuctionTerms == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionTermsRequired, errorText: "Auction terms are required for a new auction estimate.");
        }

        public void AuctionCalculationValidation(CandidateEstimate estimate)
        {
            candidateValidationService.ValidateProperties(estimate);
            if (estimate.AuctionTerms == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionTermsRequired, errorText: "Auction terms are required.");
            var terms = estimate.AuctionTerms;
            if (estimate.CandidateEstimateItems == null || estimate.CandidateEstimateItems.Any(item => item == null))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateItemsRequired, errorText: "An estimate and its items must not be null.");
            if (estimate.CandidateEstimateItems.Count(item => item.Category == CostCategory.Purchase) != 1)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_EstimateMustContainExactlyOnePurchaseItem, errorText: "An estimate must contain exactly one Purchase item.");
            if (estimate.CandidateEstimateItems.Any(item => item.Category == CostCategory.AuctionFee))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionFeeMustBeConfiguredInTerms, errorText: "Configure the auction fee only in auction terms to avoid counting it twice.");
            if (estimate.ExpectedSellingPrice < 0 || estimate.CandidateEstimateItems.Any(item => item.EstimatedAmount < 0)
                || terms.TargetProfit < 0 || terms.FeeValue < 0 || terms.MinimumFee < 0 || terms.Contingency < 0
                || terms.PersonalMaxBid < 0 || !Enum.IsDefined(terms.FeeType))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidAuctionCalculationInputs, errorText: "Invalid auction calculation inputs.");
            AuctionFeeValidation(terms.FeeType, terms.FeeValue, terms.MinimumFee);
        }

        private void AuctionFeeValidation(AuctionFeeType feeType, decimal feeValue, decimal minimumFee)
        {
            if (feeType == AuctionFeeType.Percentage && feeValue > 100)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionFeePercentageOutOfRange, errorText: "Percentage must not exceed 100.");
            if (feeType == AuctionFeeType.Fixed && minimumFee != 0)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_MinimumAuctionFeeRequiresPercentageFee, errorText: "A minimum fee applies only to percentage fees.");
        }
    }
}
