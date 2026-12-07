using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehicleListingRepository : IBaseRepository<VehicleListing, FilterDto<VehicleListing>>
    {
    }
}
