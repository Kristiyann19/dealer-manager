#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Infrastructure.Service.Validations.Vehicle
{
    public class VehicleReservationValidationService : IVehicleReservationValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly IUnitOfWork unitOfWork;
        private readonly IVehicleValidationService vehicleValidationService;

        public VehicleReservationValidationService(IDomainValidatorService domainValidatorService,
            IUnitOfWork unitOfWork, IVehicleValidationService vehicleValidationService)
        {
            this.domainValidatorService = domainValidatorService;
            this.unitOfWork = unitOfWork;
            this.vehicleValidationService = vehicleValidationService;
        }

        public async Task ReserveValidation(VehicleEntity vehicle, ReserveVehicleRequest request, CancellationToken cancellationToken)
        {
            if (vehicle.Status != VehicleStatus.Listed)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_MustBeListedToReserve, errorText: "Only a listed vehicle can be reserved.");
            var listing = await unitOfWork.VehicleListings.GetByProperties(l => l.VehicleId == vehicle.Id && l.IsActive, cancellationToken);
            vehicleValidationService.ActiveListingValidation(listing);
            if (await unitOfWork.VehicleReservations.AnyEntity(r => r.VehicleId == vehicle.Id && r.Status == VehicleReservationStatus.Active, cancellationToken))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ActiveReservationAlreadyExists, errorText: "The vehicle already has an active reservation.");
            if (request.DepositAmount > listing.ListingPrice)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_DepositExceedsListingPrice, errorText: "The deposit cannot exceed the listing price.");
        }

        public void ReservationDatesValidation(DateTimeOffset reservedAt, DateTimeOffset? expiresAt)
        {
            if (expiresAt is { } expires && expires < reservedAt)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ReservationExpiryBeforeReservation, errorText: "Expiry must not precede the reservation.");
        }

        public void ReservationExistsValidation([NotNull] VehicleReservation? reservation)
        {
            if (reservation == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ReservationNotFound, errorText: "Vehicle reservation not found.");
        }

        public async Task CancelValidation(VehicleEntity vehicle, VehicleReservation reservation, CancellationToken cancellationToken)
        {
            if (reservation.Status != VehicleReservationStatus.Active || vehicle.Status != VehicleStatus.Reserved)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_CannotCancelInactiveReservation, errorText: "Only an active reservation can be cancelled.");
            if (!await unitOfWork.VehicleListings.AnyEntity(l => l.VehicleId == vehicle.Id && l.IsActive, cancellationToken))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ActiveListingRequired, errorText: "An active listing is required.");
        }

        public void CancellationDateValidation(VehicleReservation reservation, DateTimeOffset cancelledAt)
        {
            if (cancelledAt < reservation.ReservedAt)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ReservationCancellationBeforeReservation, errorText: "Cancellation cannot precede reservation.");
        }

        public void RefundValidation(decimal balance, decimal depositAmount)
        {
            if (balance < depositAmount)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InsufficientCapitalForDepositRefund, errorText: "Insufficient capital to refund the deposit.");
        }
    }
}
