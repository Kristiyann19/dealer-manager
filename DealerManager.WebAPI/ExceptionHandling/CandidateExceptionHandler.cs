using DealerManager.Application.IService.Candidate;
using DealerManager.Application.IService.Finance;
using DealerManager.Application.IService.Vehicle;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace DealerManager.WebAPI.ExceptionHandling
{
    public class CandidateExceptionHandler : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var statusCode = exception switch
            {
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
            if (exception is DealerManager.Application.IService.Identity.AdminOperationException adminError) problem.Extensions["code"] = adminError.Code;
            if (exception is VehicleFileException fileError) problem.Extensions["code"] = fileError.Code;
            if (exception is VehicleConflictException vehicle) problem.Extensions["code"] = vehicle.Code;
            await httpContext.Response.WriteAsJsonAsync(problem, options: null,
                contentType: "application/problem+json", cancellationToken: cancellationToken);
            return true;
        }
    }
}
