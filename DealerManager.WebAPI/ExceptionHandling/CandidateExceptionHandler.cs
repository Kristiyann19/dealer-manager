using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using DealerManager.Application.IService.Candidate;
using DealerManager.Application.IService.Finance;
using DealerManager.Application.IService.Vehicle;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DealerManager.Domain.Enums.DomainValidations.CandidateErrorCodes;
using DealerManager.Infrastructure.Service.DomainValidations;

namespace DealerManager.WebAPI.ExceptionHandling
{
    public class CandidateExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var statusCode = exception switch
            {
                DomainErrorException { ErrorMessage.ErrorCode: CandidateErrorCode code } => CandidateDomainErrors.StatusCode(code),
                DomainErrorException { ErrorMessage.ErrorCode: VehicleErrorCode code } => VehicleDomainErrors.StatusCode(code),
                DealerManager.Application.IService.Identity.TenantAccessException or CandidateNotFoundException or CapitalAccountNotFoundException or VehicleReservationNotFoundException or VehicleNotFoundException => StatusCodes.Status404NotFound,
                CandidateConflictException or CapitalAccountConflictException or PurchaseCandidateException or VehicleConflictException or DBConcurrencyException or Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
                DealerManager.Application.IService.Identity.AuthRequestException auth => auth.StatusCode,
                DealerManager.Application.IService.Identity.AdminOperationException admin => admin.StatusCode,
                VehicleFileException file => file.StatusCode,
                ValidationException => StatusCodes.Status400BadRequest,
                _ => 0
            };
            if (statusCode == 0)
                return false;

            httpContext.Response.StatusCode = statusCode;
            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode switch
                {
                    404 => "Resource not found",
                    409 => "Operation conflict",
                    _ => "Invalid request"
                },
                Detail = exception.Message,
                Instance = httpContext.Request.Path
            };
            if (exception is PurchaseCandidateException purchase) problem.Extensions["code"] = purchase.Code;
            if (exception is DomainErrorException domain)
            {
                problem.Extensions["code"] = domain.ErrorMessage.ErrorCode switch
                {
                    CandidateErrorCode candidateCode => CandidateDomainErrors.LegacyCode(candidateCode),
                    VehicleErrorCode vehicleCode => VehicleDomainErrors.LegacyCode(vehicleCode),
                    _ => domain.ErrorMessage.ErrorCode.ToString()
                };
                problem.Extensions["errorCode"] = domain.ErrorMessage.ErrorCode.ToString();
                problem.Extensions["errorAction"] = domain.ErrorMessage.ErrorAction;
                problem.Extensions["errorText"] = domain.ErrorMessage.ErrorText;
                problem.Extensions["errorCount"] = domain.ErrorMessage.ErrorCount;
            }
            if (exception is DealerManager.Application.IService.Identity.AdminOperationException adminError) problem.Extensions["code"] = adminError.Code;
            if (exception is VehicleFileException fileError) problem.Extensions["code"] = fileError.Code;
            if (exception is VehicleConflictException vehicle) problem.Extensions["code"] = vehicle.Code;
            await httpContext.Response.WriteAsJsonAsync(problem, options: null,
                contentType: "application/problem+json", cancellationToken: cancellationToken);
            return true;
        }
    }
}
