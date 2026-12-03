#nullable enable
using System.ComponentModel.DataAnnotations;
using DealerManager.Domain.Enums;
namespace DealerManager.Application.Dtos.Admin;

public sealed record AdminOverviewDto(int Dealerships, int ActiveDealerships, int SuspendedDealerships, int Users, int Admins);
public sealed record AdminPage<T>(IReadOnlyList<T> Items, int TotalCount);
public sealed class AdminListQuery
{
    [MaxLength(200)] public string? Search { get; set; }
    public bool? IsActive { get; set; }
    [Range(0, 1000000)] public int Offset { get; set; }
    [Range(1, 100)] public int Limit { get; set; } = 15;
}
public sealed class AdminAccessRequest
{
    [Required] public bool? IsActive { get; set; }
    [Required] public bool? ExpectedIsActive { get; set; }
    [Required, MaxLength(500)] public string Reason { get; set; } = string.Empty;
}
public sealed class AdminDealershipDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int UserCount { get; set; }
}
public sealed record AdminDealershipDetailsDto(AdminDealershipDto Dealership, AdminPage<AdminUserDto> Users);
public sealed class AdminUserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int? DealershipId { get; set; }
    public string? DealershipName { get; set; }
    public bool? DealershipIsActive { get; set; }
    public string[] Roles { get; set; } = [];
    public bool CanManage { get; set; }
}
public sealed class AdminAuditDto
{
    public int Id { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public AdminAuditAction Action { get; set; }
    public int TargetId { get; set; }
    public string TargetLabel { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
