using DealerManager.Application.Dtos.Candidate;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IService.Candidate
{
    public interface ICandidateFinancialCalculator
    {
        CandidateFinancialAnalysisDto Calculate(CandidateEstimate estimate);
        AuctionEstimateAnalysisDto CalculateAuction(CandidateEstimate estimate);
        CandidateFinancialAnalysisDto Calculate(decimal expectedSellingPrice, IEnumerable<decimal> estimatedAmounts);
    }
}
