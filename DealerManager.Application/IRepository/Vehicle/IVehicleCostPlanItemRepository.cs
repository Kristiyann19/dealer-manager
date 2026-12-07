using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehicleCostPlanItemRepository : IBaseRepository<VehicleCostPlanItem, FilterDto<VehicleCostPlanItem>>
    {
    }
}
