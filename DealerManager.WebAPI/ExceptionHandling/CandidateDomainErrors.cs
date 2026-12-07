using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;

namespace DealerManager.WebAPI.ExceptionHandling
{
    internal static class CandidateDomainErrors
    {
        public static int StatusCode(CandidateErrorCode code) => code switch
        {
            CandidateErrorCode.Candidate_NotFound or
            CandidateErrorCode.Candidate_CapitalAccountNotFound => StatusCodes.Status404NotFound,

            CandidateErrorCode.Candidate_CannotApproveClosedCandidate or
            CandidateErrorCode.Candidate_CannotApproveWithoutEstimate or
            CandidateErrorCode.Candidate_CannotRejectPurchasedCandidate or
            CandidateErrorCode.Candidate_CannotAddEstimateToClosedCandidate or
            CandidateErrorCode.Candidate_EstimateVersionLimitReached or
            CandidateErrorCode.Candidate_CannotEditClosedCandidate or
            CandidateErrorCode.Candidate_CannotEvaluateClosedCandidate or
            CandidateErrorCode.Candidate_CannotUpdateAuctionDetailsForDirectPurchase or
            CandidateErrorCode.Candidate_CannotPurchaseWithoutConfirmedAuctionOutcome or
            CandidateErrorCode.Candidate_CannotPurchaseUnlessApproved or
            CandidateErrorCode.Candidate_AlreadyPurchased or
            CandidateErrorCode.Candidate_CannotPurchaseWithoutEstimate or
            CandidateErrorCode.Candidate_DecisionSnapshotAlreadyExists or
            CandidateErrorCode.Candidate_ValidYearRequiredForPurchase or
            CandidateErrorCode.Candidate_CapitalAccountInactive or
            CandidateErrorCode.Candidate_CapitalAccountCurrencyMustBeEur or
            CandidateErrorCode.Candidate_InsufficientCapital => StatusCodes.Status409Conflict,

            _ => StatusCodes.Status400BadRequest
        };

        // Keep the existing purchase UI working while clients migrate to errorCode.
        public static string LegacyCode(CandidateErrorCode code) => code switch
        {
            CandidateErrorCode.Candidate_CannotPurchaseWithoutConfirmedAuctionOutcome => "auctionPurchasePending",
            CandidateErrorCode.Candidate_CannotPurchaseUnlessApproved => "status",
            CandidateErrorCode.Candidate_AlreadyPurchased => "alreadyPurchased",
            CandidateErrorCode.Candidate_CannotPurchaseWithoutEstimate => "estimate",
            CandidateErrorCode.Candidate_DecisionSnapshotAlreadyExists => "snapshot",
            CandidateErrorCode.Candidate_ValidYearRequiredForPurchase => "year",
            CandidateErrorCode.Candidate_CapitalAccountInactive => "inactive",
            CandidateErrorCode.Candidate_CapitalAccountCurrencyMustBeEur => "currency",
            CandidateErrorCode.Candidate_InsufficientCapital => "insufficientCapital",
            _ => code.ToString()
        };
    }
}
