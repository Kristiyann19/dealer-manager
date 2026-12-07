#nullable enable
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.FilterDtos.Vehicle;
using DealerManager.Application.IRepository;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Infrastructure.Service.Validations.Vehicle
{
    public class VehicleValidationService : IVehicleValidationService
    {
        private readonly IDomainValidatorService domainValidatorService;
        private readonly IUnitOfWork unitOfWork;

        public VehicleValidationService(IDomainValidatorService domainValidatorService, IUnitOfWork unitOfWork)
        {
            this.domainValidatorService = domainValidatorService;
            this.unitOfWork = unitOfWork;
        }

        public void ValidateProperties([NotNull] object? request)
        {
            if (request == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidRequest, errorText: "A request is required.");
            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidRequest,
                    errorText: string.Join(" ", results.Select(result => result.ErrorMessage)));
        }

        public void VehicleExistsValidation([NotNull] VehicleEntity? vehicle)
        {
            if (vehicle == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_NotFound, errorText: "Vehicle not found.");
        }

        public void FilterValidation(VehicleFilterDto filter)
        {
            ValidateProperties(filter);
            if (filter.Offset < 0 || (!filter.GetAllData && (filter.Limit < 1 || filter.Limit > 500)))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidPagination, errorText: "Offset must be non-negative and Limit must be between 1 and 500.");
        }

        public void StatusChangeValidation(VehicleEntity vehicle, ChangeVehicleStatusRequest request)
        {
            if (vehicle.Status >= VehicleStatus.Listed)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_StatusChangeRequiresBusinessAction, errorText: "Listed, reserved and sold vehicles require dedicated business actions.");
            if (request.Status > VehicleStatus.ReadyForSale)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_OnlyOperationalStatusAllowed, errorText: "Only operational statuses up to ReadyForSale can be set here.");
            if (request.Status == vehicle.Status)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_AlreadyInRequestedStatus, errorText: "The vehicle already has this status.");
        }

        public async Task ListingValidation(VehicleEntity vehicle, CancellationToken cancellationToken)
        {
            if (await unitOfWork.VehicleListings.AnyEntity(listing => listing.VehicleId == vehicle.Id && listing.IsActive, cancellationToken))
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_AlreadyListed, errorText: "The vehicle already has an active listing.");
            if (vehicle.Status != VehicleStatus.ReadyForSale)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_MustBeReadyForSaleToList, errorText: "Only a ReadyForSale vehicle can be listed.");
        }

        public void ActiveListingValidation([NotNull] VehicleListing? listing)
        {
            if (listing == null)
                domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_ActiveListingRequired, errorText: "An active listing is required.");
        }
    }
}
