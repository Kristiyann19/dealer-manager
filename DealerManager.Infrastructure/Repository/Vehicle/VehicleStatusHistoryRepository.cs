using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleStatusHistoryRepository : BaseRepository<VehicleStatusHistory, FilterDto<VehicleStatusHistory>, DealerManagerDbContext>, IVehicleStatusHistoryRepository
    {
        public VehicleStatusHistoryRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
