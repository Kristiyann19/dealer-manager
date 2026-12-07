using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleListingRepository : BaseRepository<VehicleListing, FilterDto<VehicleListing>, DealerManagerDbContext>, IVehicleListingRepository
    {
        public VehicleListingRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
