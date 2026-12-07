#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Domain.Entities;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Application.IService.Validations.Vehicle
{
    public interface IVehicleReservationValidationService
    {
        Task ReserveValidation(VehicleEntity vehicle, ReserveVehicleRequest request, CancellationToken cancellationToken);
        void ReservationDatesValidation(DateTimeOffset reservedAt, DateTimeOffset? expiresAt);
        void ReservationExistsValidation([NotNull] VehicleReservation? reservation);
        Task CancelValidation(VehicleEntity vehicle, VehicleReservation reservation, CancellationToken cancellationToken);
        void CancellationDateValidation(VehicleReservation reservation, DateTimeOffset cancelledAt);
        void RefundValidation(decimal balance, decimal depositAmount);
    }
}
