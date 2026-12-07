#nullable enable
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.IService.Vehicle;
using Microsoft.EntityFrameworkCore;
namespace DealerManager.Infrastructure.Service.Vehicle;
public partial class VehicleService
{
    public Task<VehicleDetailsDto> UpdateDossier(int id, UpdateVehicleDossierRequest request, CancellationToken cancellationToken)
    {
        vehicleValidationService.ValidateProperties(request);
        return unitOfWork.ExecuteInTransaction(async token =>
        {
            var vehicle = await unitOfWork.Vehicles.GetById(id, token, query => query.AsTracking());
            vehicleValidationService.VehicleExistsValidation(vehicle);
            mapper.Map(request, vehicle);
            await unitOfWork.SaveChangesAsync(token);
            return await GetDetails(id, token);
        }, cancellationToken);
    }
}
