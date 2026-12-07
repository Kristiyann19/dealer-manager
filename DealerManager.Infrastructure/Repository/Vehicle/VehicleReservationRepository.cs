using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleReservationRepository : BaseRepository<VehicleReservation, FilterDto<VehicleReservation>, DealerManagerDbContext>, IVehicleReservationRepository
    {
        public VehicleReservationRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
