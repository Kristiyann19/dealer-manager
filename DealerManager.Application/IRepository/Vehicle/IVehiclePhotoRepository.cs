using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehiclePhotoRepository : IBaseRepository<VehiclePhoto, FilterDto<VehiclePhoto>>
    {
    }
}
