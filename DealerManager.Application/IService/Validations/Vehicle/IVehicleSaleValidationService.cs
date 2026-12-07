#nullable enable
using DealerManager.Domain.Entities;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Application.IService.Validations.Vehicle
{
    public interface IVehicleSaleValidationService
    {
        Task SaleValidation(VehicleEntity vehicle, CancellationToken cancellationToken);
        void ReservationValidation(VehicleEntity vehicle, VehicleReservation? reservation, decimal salePrice);
        void SaleDateValidation(VehicleReservation? reservation, DateTimeOffset soldAt);
    }
}
