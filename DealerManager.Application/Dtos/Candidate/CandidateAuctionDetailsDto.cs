#nullable enable
using System.ComponentModel.DataAnnotations;

namespace DealerManager.Application.Dtos.Candidate;

// Shared write/read contract. The candidate owns its one-to-one auction record.
public class CandidateAuctionDetailsDto
{
    [Required, MaxLength(120)]
    public string Platform { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string LotNumber { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string? ListingUrl { get; set; }
    [MaxLength(100)]
    public string? Country { get; set; }
    public DateTimeOffset? EndsAt { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? ObservedBid { get; set; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal? MaxBid { get; set; }
}
