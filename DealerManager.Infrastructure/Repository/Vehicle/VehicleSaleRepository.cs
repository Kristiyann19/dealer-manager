using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleSaleRepository : BaseRepository<VehicleSale, FilterDto<VehicleSale>, DealerManagerDbContext>, IVehicleSaleRepository
    {
        public VehicleSaleRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
