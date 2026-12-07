using DealerManager.Application.IRepository;
using DealerManager.Application.IRepository.Candidate;
using DealerManager.Application.IRepository.Finance;
using DealerManager.Application.IRepository.Vehicle;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DealerManager.Tests;

internal abstract class UnitOfWorkDecorator(IUnitOfWork inner) : IUnitOfWork
{
    public DbContext Context => inner.Context;
    public ICandidateRepository Candidates => inner.Candidates;
    public ICandidateEstimateRepository CandidateEstimates => inner.CandidateEstimates;
    public ICapitalAccountRepository CapitalAccounts => inner.CapitalAccounts;
    public IFinancialTransactionRepository FinancialTransactions => inner.FinancialTransactions;
    public IVehicleRepository Vehicles => inner.Vehicles;
    public IVehicleCostPlanItemRepository VehicleCostPlanItems => inner.VehicleCostPlanItems;
    public IVehicleExpenseRepository VehicleExpenses => inner.VehicleExpenses;
    public IVehicleStatusHistoryRepository VehicleStatusHistory => inner.VehicleStatusHistory;
    public IVehicleListingRepository VehicleListings => inner.VehicleListings;
    public IVehicleSaleRepository VehicleSales => inner.VehicleSales;
    public IVehicleReservationRepository VehicleReservations => inner.VehicleReservations;
    public IVehiclePhotoRepository VehiclePhotos => inner.VehiclePhotos;
    public IVehicleDocumentRepository VehicleDocuments => inner.VehicleDocuments;

    public virtual Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => inner.SaveChangesAsync(cancellationToken);

    public virtual IDbContextTransaction BeginTransaction() => inner.BeginTransaction();

    public virtual Task<T> ExecuteInTransaction<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
        => inner.ExecuteInTransaction(operation, cancellationToken);
}
