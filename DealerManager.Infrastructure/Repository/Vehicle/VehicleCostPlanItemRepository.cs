using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleCostPlanItemRepository : BaseRepository<VehicleCostPlanItem, FilterDto<VehicleCostPlanItem>, DealerManagerDbContext>, IVehicleCostPlanItemRepository
    {
        public VehicleCostPlanItemRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
