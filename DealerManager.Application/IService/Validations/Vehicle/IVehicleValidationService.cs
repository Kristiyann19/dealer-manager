#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.FilterDtos.Vehicle;
using DealerManager.Domain.Entities;
using VehicleEntity = DealerManager.Domain.Entities.Vehicle;

namespace DealerManager.Application.IService.Validations.Vehicle
{
    public interface IVehicleValidationService
    {
        void ValidateProperties([NotNull] object? request);
        void VehicleExistsValidation([NotNull] VehicleEntity? vehicle);
        void FilterValidation(VehicleFilterDto filter);
        void StatusChangeValidation(VehicleEntity vehicle, ChangeVehicleStatusRequest request);
        Task ListingValidation(VehicleEntity vehicle, CancellationToken cancellationToken);
        void ActiveListingValidation([NotNull] VehicleListing? listing);
    }
}
