using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IRepository.Vehicle
{
    public interface IVehicleSaleRepository : IBaseRepository<VehicleSale, FilterDto<VehicleSale>>
    {
    }
}
