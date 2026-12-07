using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehicleDocumentRepository : IBaseRepository<VehicleDocument, FilterDto<VehicleDocument>>
    {
    }
}
