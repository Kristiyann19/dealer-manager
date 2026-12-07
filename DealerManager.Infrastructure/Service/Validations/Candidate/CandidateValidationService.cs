#nullable enable
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Candidate;
using DealerManager.Application.FilterDtos.Candidate;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Candidate;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Infrastructure.Service.Validations.Candidate
{
    public class CandidateValidationService : ICandidateValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly TimeProvider timeProvider;

        public CandidateValidationService(IDomainValidatorService domainValidatorService, TimeProvider timeProvider)
        {
            this.domainValidatorService = domainValidatorService;
            this.timeProvider = timeProvider;
        }

        public void ValidateProperties([NotNull] object? request)
        {
            if (request == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidRequest, errorText: "A request and its items must not be null.");

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidRequest,
                    errorText: string.Join(" ", results.Select(result => result.ErrorMessage)));
        }

        public void CandidateExistsValidation([NotNull] CandidateEntity? candidate)
        {
            if (candidate == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_NotFound, errorText: "Candidate not found.");
        }

        public void CreateValidation(CreateCandidateRequest request)
        {
            ValidateProperties(request);
            if (request.Year is { } year && (year < 1886 || year > timeProvider.GetUtcNow().Year + 1))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidYear,
                    errorText: $"Year must be between 1886 and {timeProvider.GetUtcNow().Year + 1}.");

            if (request.AcquisitionType == CandidateAcquisitionType.DirectPurchase)
            {
                if (request.AskingPrice == null)
                    domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AskingPriceRequiredForDirectPurchase, errorText: "An asking price is required for direct purchases.");
                if (request.AuctionDetails != null)
                    domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionDetailsNotAllowedForDirectPurchase, errorText: "Direct purchases cannot have auction details.");
            }
            else if (request.AcquisitionType == CandidateAcquisitionType.Auction)
            {
                if (request.AskingPrice != null)
                    domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AskingPriceNotAllowedForAuction, errorText: "Auction candidates use bids, not an asking price.");
                if (request.AuctionDetails == null)
                    domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_AuctionDetailsRequired, errorText: "Auction details are required.");
            }

            if (request.AuctionDetails != null)
                AuctionDetailsValidation(request.AuctionDetails);
        }

        public void FilterValidation(CandidateFilterDto filter)
        {
            ValidateProperties(filter);
            if (filter.Offset < 0 || (!filter.GetAllData && (filter.Limit < 1 || filter.Limit > 500)))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidPagination, errorText: "Offset must be non-negative and Limit must be between 1 and 500.");
        }

        public void ApproveValidation(CandidateEntity candidate)
        {
            if (candidate.Status is CandidateStatus.Purchased or CandidateStatus.Rejected)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotApproveClosedCandidate, errorText: "A purchased or rejected candidate cannot be approved.");
            if (candidate.CandidateEstimates.Count == 0)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotApproveWithoutEstimate, errorText: "At least one estimate is required before approval.");
        }

        public void RejectValidation(CandidateEntity candidate)
        {
            if (candidate.Status == CandidateStatus.Purchased)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotRejectPurchasedCandidate, errorText: "A purchased candidate cannot be rejected.");
        }

        public void AuctionDetailsValidation(CandidateAuctionDetailsDto request)
        {
            ValidateProperties(request);
            if ((request.ObservedBid is { } bid && decimal.Round(bid, 2) != bid)
                || (request.MaxBid is { } max && decimal.Round(max, 2) != max))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidMonetaryPrecision, errorText: "Use at most two decimal places.");
            if (!string.IsNullOrWhiteSpace(request.ListingUrl)
                && (!Uri.TryCreate(request.ListingUrl.Trim(), UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_InvalidAuctionListingUrl, errorText: "The listing URL must use HTTP or HTTPS.");
        }

        public void UpdateAuctionDetailsValidation(CandidateEntity candidate)
        {
            if (candidate.AcquisitionType != CandidateAcquisitionType.Auction || candidate.AuctionDetails == null)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotUpdateAuctionDetailsForDirectPurchase, errorText: "This candidate is not an auction candidate.");
            if (candidate.Status is CandidateStatus.Purchased or CandidateStatus.Rejected)
                domainValidatorService.ThrowErrorMessage(CandidateErrorCode.Candidate_CannotEditClosedCandidate, errorText: "A closed candidate cannot be edited.");
        }
    }
}
