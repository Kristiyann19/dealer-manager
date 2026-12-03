using AutoMapper;
using DealerManager.Application.Dtos.Admin;
using DealerManager.Domain.Entities;
namespace DealerManager.Infrastructure.AutoMapperProfiles;

public sealed class AdminProfile : Profile
{
    public AdminProfile()
    {
        CreateMap<Dealership, AdminDealershipDto>().ForMember(d => d.UserCount, o => o.MapFrom(s => s.Users.Count));
        CreateMap<ApplicationUser, AdminUserDto>()
            .ForMember(d => d.DealershipName, o => o.MapFrom(s => s.Dealership == null ? null : s.Dealership.Name))
            .ForMember(d => d.DealershipIsActive, o => o.MapFrom(s => s.Dealership == null ? (bool?)null : s.Dealership.IsActive))
            .ForMember(d => d.Roles, o => o.Ignore())
            .ForMember(d => d.CanManage, o => o.Ignore());
        CreateMap<AdminAuditEntry, AdminAuditDto>();
    }
}
