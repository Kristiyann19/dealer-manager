using DealerManager.Domain.Enums.DomainValidations.VehicleErrorCodes;
using DealerManager.Infrastructure.Service.Finance;
#nullable enable
using DealerManager.Application.Dtos.Vehicle;
using DealerManager.Application.IService.Vehicle;
using DealerManager.Domain.Entities;
using DealerManager.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DealerManager.Infrastructure.Service.Vehicle;
public partial class VehicleService
{
    public Task<VehicleSaleResultDto> SellVehicle(int vehicleId, SellVehicleRequest request, CancellationToken cancellationToken)
    {
        vehicleValidationService.ValidateProperties(request);
        return unitOfWork.ExecuteInTransaction(async token =>
        {
            var vehicle = await unitOfWork.Vehicles.GetById(vehicleId, token, q => q.AsTracking());
            vehicleValidationService.VehicleExistsValidation(vehicle);
            await vehicleSaleValidationService.SaleValidation(vehicle, token);
            var listing = await unitOfWork.VehicleListings.GetByProperties(l => l.VehicleId == vehicleId && l.IsActive, token, q => q.AsTracking());
            vehicleValidationService.ActiveListingValidation(listing);
            var reservation = await unitOfWork.VehicleReservations.GetByProperties(r => r.VehicleId == vehicleId && r.Status == VehicleReservationStatus.Active,
                token, q => q.AsTracking().Include(r => r.DepositTransaction));
            vehicleSaleValidationService.ReservationValidation(vehicle, reservation, request.ActualSalePrice);
            var finalPayment = request.ActualSalePrice - (reservation?.DepositAmount ?? 0m);
            var account = request.CapitalAccountId is { } accountId
                ? await unitOfWork.CapitalAccounts.GetById(accountId, token)
                : reservation != null
                    ? await unitOfWork.CapitalAccounts.GetById(reservation.DepositTransaction.CapitalAccountId, token)
                    : await PurchaseAccount(vehicleId, token);
            vehicleFinanceValidationService.CapitalAccountValidation(account);
            var invested = await FinancialQueries.Investments(unitOfWork.Vehicles.GetQueryByProperties(v => v.Id == vehicleId),
                unitOfWork.FinancialTransactions.GetQueryByProperties(_ => true)).Select(v => v.TotalInvested).SingleAsync(token);
            var realized = CalculateRealized(invested, request.ActualSalePrice);
            var now = clock.GetUtcNow();
            var soldAt = request.SoldAt?.ToUniversalTime() ?? now;
            vehicleSaleValidationService.SaleDateValidation(reservation, soldAt);
            FinancialTransaction? movement = null;
            if (finalPayment > 0)
            {
                movement = new FinancialTransaction
                {
                    CapitalAccountId = account.Id, VehicleId = vehicleId, Type = TransactionType.VehicleSale,
                    Direction = TransactionDirection.In, Amount = finalPayment,
                    Description = $"Sale of {vehicle.Make} {vehicle.Model}", OccurredAt = soldAt, CreatedAt = now
                };
                await unitOfWork.FinancialTransactions.Create(movement);
                // Obtain the FK; both saves remain inside the same serializable transaction.
                await unitOfWork.SaveChangesAsync(token);
            }
            var sale = new VehicleSale
            {
                VehicleId = vehicleId, SalePrice = request.ActualSalePrice, SoldAt = soldAt,
                FinancialTransactionId = movement?.Id, ReservationId = reservation?.Id, CustomerId = null, Notes = null
            };
            await unitOfWork.VehicleSales.Create(sale);
            listing.IsActive = false;
            var previousStatus = vehicle.Status;
            vehicle.Status = VehicleStatus.Sold;
            if (reservation != null) { reservation.Status = VehicleReservationStatus.Completed; reservation.CompletedAt = soldAt; }
            await unitOfWork.VehicleStatusHistory.Create(new VehicleStatusHistory
            {
                VehicleId = vehicleId, FromStatus = previousStatus, ToStatus = VehicleStatus.Sold,
                ChangedAt = soldAt, ChangedByUserId = null, Notes = null
            });
            try { await unitOfWork.SaveChangesAsync(token); }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_VehicleSales_VehicleId" })
            { domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_AlreadySold, errorText: "The vehicle has already been sold."); }
            return new VehicleSaleResultDto
            {
                VehicleId = vehicleId, SaleId = sale.Id, ActualSalePrice = sale.SalePrice, SoldAt = soldAt,
                CapitalAccountId = account.Id, NewCapitalBalance = await finance.GetBalance(account.Id, token),
                TotalInvested = invested, RealizedProfit = realized.Profit!.Value, RealizedROI = realized.ROI!.Value,
                Status = VehicleStatus.Sold
            };
        }, cancellationToken);
    }
    private (decimal? Profit, decimal? ROI) CalculateRealized(decimal invested, decimal? salePrice)
    {
        if (salePrice is null) return (null, null);
        try
        {
            var profit = salePrice.Value - invested;
            return (profit, invested == 0 ? 0 : profit / invested * 100m);
        }
        catch (OverflowException)
        {
            domainValidatorService.ThrowErrorMessage(VehicleErrorCode.Vehicle_FinancialAmountOverflow, errorText: "Financial amounts exceed the supported decimal range.");
            throw;
        }
    }
}
