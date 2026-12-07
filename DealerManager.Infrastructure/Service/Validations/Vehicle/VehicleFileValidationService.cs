using DealerManager.Application.Dtos.Vehicle;
#nullable enable
using System.Diagnostics.CodeAnalysis;
using DealerManager.Application.IService.DomainValidations;
using DealerManager.Application.IService.Validations.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
namespace DealerManager.Infrastructure.Service.Validations.Vehicle;
public class VehicleFileValidationService : IVehicleFileValidationService
{
    private const long PhotoLimit = 10 * 1024 * 1024;
    private const long DocumentLimit = 20 * 1024 * 1024;
    private readonly IDomainValidatorService domainValidatorService;

    public VehicleFileValidationService(IDomainValidatorService domainValidatorService)
    {
        this.domainValidatorService = domainValidatorService;
    }

    public long PhotoSizeLimit => PhotoLimit;
    public long DocumentSizeLimit => DocumentLimit;

    public void PhotoUploadCountValidation(int count)
    {
        if (count is < 1 or > 10)
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidPhotoUploadCount, errorText: "Select between 1 and 10 photos.");
    }

    public void DocumentFileRequiredValidation([NotNull] object? file)
    {
        if (file == null)
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_DocumentFileRequired, errorText: "A document file is required.");
    }

    public void PhotoExistsValidation([NotNull] VehiclePhoto? photo)
    {
        if (photo == null)
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_PhotoNotFound, errorText: "Vehicle photo not found.");
    }

    public void DocumentExistsValidation([NotNull] VehicleDocument? document)
    {
        if (document == null)
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_DocumentNotFound, errorText: "Vehicle document not found.");
    }

    public async Task<(string Name, string Extension, string Mime)> FileValidation(VehicleFileUpload file, bool photo, CancellationToken token)
    {
        if (!photo) DocumentFileRequiredValidation(file);
        if (file == null || file.Stream == null)
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidRequest, errorText: "A file and its stream are required.");
        var limit = photo ? PhotoLimit : DocumentLimit;
        if (file.Length <= 0) domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_FileEmpty, errorText: "The file is empty.");
        if (file.Length > limit) domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_FileTooLarge, errorText: "File exceeds the size limit.");
        var name = Path.GetFileName(file.FileName?.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name.Any(char.IsControl)) domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_InvalidFileName, errorText: "Invalid file name.");
        var extension = Path.GetExtension(name).ToLowerInvariant();
        var mime = extension switch { ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".webp" when photo => "image/webp", ".pdf" when !photo => "application/pdf", _ => "" };
        if (mime == "" || !string.Equals(file.ContentType, mime, StringComparison.OrdinalIgnoreCase))
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_UnsupportedFileType, errorText: "Unsupported file extension or content type.");
        if (!file.Stream.CanSeek) domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_FileStreamMustBeSeekable, errorText: "A seekable upload stream is required.");
        file.Stream.Position = 0;
        var header = new byte[12]; var count = await file.Stream.ReadAtLeastAsync(header, 12, false, token);
        file.Stream.Position = 0;
        bool matches = mime switch {
            "image/jpeg" => count >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            "image/png" => count >= 8 && header.AsSpan(0,8).SequenceEqual(new byte[] {137,80,78,71,13,10,26,10}),
            "image/webp" => count >= 12 && header.AsSpan(0,4).SequenceEqual("RIFF"u8) && header.AsSpan(8,4).SequenceEqual("WEBP"u8),
            "application/pdf" => count >= 5 && header.AsSpan(0,5).SequenceEqual("%PDF-"u8), _ => false
        };
        if (!matches) domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_FileSignatureMismatch, errorText: "File signature does not match its type.");
        return (name, extension, mime);
    }
}
