using DealerManager.Application.FilterDtos;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleRepository : BaseRepository<VehicleEntity, FilterDto<VehicleEntity>, DealerManagerDbContext>, IVehicleRepository
    {
        public VehicleRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
