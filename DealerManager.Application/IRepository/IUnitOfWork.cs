using DealerManager.Application.IRepository.Candidate;
using DealerManager.Application.IRepository.Finance;
using DealerManager.Application.IRepository.Vehicle;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DealerManager.Application.IRepository
{
    public interface IUnitOfWork
    {
        DbContext Context { get; }

        ICandidateRepository Candidates { get; }
        ICandidateEstimateRepository CandidateEstimates { get; }
        ICapitalAccountRepository CapitalAccounts { get; }
        IFinancialTransactionRepository FinancialTransactions { get; }
        IVehicleRepository Vehicles { get; }
        IVehicleCostPlanItemRepository VehicleCostPlanItems { get; }
        IVehicleExpenseRepository VehicleExpenses { get; }
        IVehicleStatusHistoryRepository VehicleStatusHistory { get; }
        IVehicleListingRepository VehicleListings { get; }
        IVehicleSaleRepository VehicleSales { get; }
        IVehicleReservationRepository VehicleReservations { get; }
        IVehiclePhotoRepository VehiclePhotos { get; }
        IVehicleDocumentRepository VehicleDocuments { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        IDbContextTransaction BeginTransaction();

        // The operation owns the writes in this scope and calls SaveChangesAsync explicitly.
        Task<T> ExecuteInTransaction<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
    }
}
