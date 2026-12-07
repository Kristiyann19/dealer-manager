#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Domain.Entities;

namespace DealerManager.Application.IService.Validations.Vehicle
{
    public interface IVehicleFileValidationService
    {
        long PhotoSizeLimit { get; }
        long DocumentSizeLimit { get; }
        void PhotoUploadCountValidation(int count);
        void DocumentFileRequiredValidation([NotNull] object? file);
        void PhotoExistsValidation([NotNull] VehiclePhoto? photo);
        void DocumentExistsValidation([NotNull] VehicleDocument? document);
        Task<(string Name, string Extension, string Mime)> FileValidation(VehicleFileUpload file, bool photo, CancellationToken cancellationToken);
    }
}
