using DealerManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace DealerManager.Infrastructure.Persistence.Configurations;
public class CandidateAuctionEstimateTermsConfiguration : IEntityTypeConfiguration<CandidateAuctionEstimateTerms>
{
    public void Configure(EntityTypeBuilder<CandidateAuctionEstimateTerms> builder)
    {
        builder.HasOne(t => t.CandidateEstimate).WithOne(e => e.AuctionTerms)
            .HasForeignKey<CandidateAuctionEstimateTerms>(t => t.CandidateEstimateId);
        builder.Property(t => t.TargetProfit).HasPrecision(18, 2);
        builder.Property(t => t.FeeValue).HasPrecision(18, 2);
        builder.Property(t => t.MinimumFee).HasPrecision(18, 2);
        builder.Property(t => t.Contingency).HasPrecision(18, 2);
        builder.Property(t => t.PersonalMaxBid).HasPrecision(18, 2);
    }
}
