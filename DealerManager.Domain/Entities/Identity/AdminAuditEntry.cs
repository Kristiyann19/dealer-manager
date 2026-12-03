using DealerManager.Domain.Common;
using DealerManager.Domain.Enums;
namespace DealerManager.Domain.Entities;

public class AdminAuditEntry : Entity
{
    public int ActorUserId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public AdminAuditAction Action { get; set; }
    public int TargetId { get; set; }
    public string TargetLabel { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
