#nullable enable
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Infrastructure.Service.Validations.Vehicle
{
    public class VehicleSaleValidationService : IVehicleSaleValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly IUnitOfWork unitOfWork;

        public VehicleSaleValidationService(IDomainValidatorService domainValidatorService, IUnitOfWork unitOfWork)
        {
            this.domainValidatorService = domainValidatorService;
            this.unitOfWork = unitOfWork;
        }

        public async Task SaleValidation(VehicleEntity vehicle, CancellationToken cancellationToken)
        {
            if (vehicle.Status == VehicleStatus.Sold || await unitOfWork.VehicleSales.AnyEntity(s => s.VehicleId == vehicle.Id, cancellationToken))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_AlreadySold, errorText: "The vehicle has already been sold.");
            if (vehicle.Status is not (VehicleStatus.Listed or VehicleStatus.Reserved))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_MustBeListedOrReservedToSell, errorText: "Only a Listed or Reserved vehicle can be sold.");
        }

        public void ReservationValidation(VehicleEntity vehicle, VehicleReservation? reservation, decimal salePrice)
        {
            if ((vehicle.Status == VehicleStatus.Reserved) != (reservation != null))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_StatusAndActiveReservationMismatch, errorText: "Vehicle status and active reservation do not match.");
            if (reservation != null && salePrice < reservation.DepositAmount)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_SalePriceBelowDeposit, errorText: "Sale price cannot be less than the active deposit.");
        }

        public void SaleDateValidation(VehicleReservation? reservation, DateTimeOffset soldAt)
        {
            if (reservation != null && soldAt.UtcDateTime.Date < reservation.ReservedAt.UtcDateTime.Date)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_SaleBeforeReservation, errorText: "Sale cannot precede the reservation.");
        }
    }
}
