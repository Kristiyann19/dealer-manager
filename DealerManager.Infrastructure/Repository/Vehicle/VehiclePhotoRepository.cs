using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehiclePhotoRepository : BaseRepository<VehiclePhoto, FilterDto<VehiclePhoto>, DealerManagerDbContext>, IVehiclePhotoRepository
    {
        public VehiclePhotoRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
