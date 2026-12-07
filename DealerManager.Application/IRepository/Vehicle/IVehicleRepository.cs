using DealerManager.Application.FilterDtos;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehicleRepository : IBaseRepository<VehicleEntity, FilterDto<VehicleEntity>>
    {
    }
}
