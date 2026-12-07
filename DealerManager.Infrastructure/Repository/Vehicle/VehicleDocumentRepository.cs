using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleDocumentRepository : BaseRepository<VehicleDocument, FilterDto<VehicleDocument>, DealerManagerDbContext>, IVehicleDocumentRepository
    {
        public VehicleDocumentRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
