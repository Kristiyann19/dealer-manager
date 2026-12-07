using DealerManager.Application.IRepository;
using DealerManager.Application.IRepository.Candidate;
using DealerManager.Application.IRepository.Finance;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;
using DealerManager.Infrastructure.Repository.Candidate;
using DealerManager.Infrastructure.Repository.Finance;
using DealerManager.Infrastructure.Repository.Vehicle;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using System.Data;

namespace DealerManager.Infrastructure.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly DealerManagerDbContext context;

        public DbContext Context => context;

        private ICandidateRepository candidates;
        public ICandidateRepository Candidates => candidates ??= new CandidateRepository(context);

        private ICandidateEstimateRepository candidateEstimates;
        public ICandidateEstimateRepository CandidateEstimates => candidateEstimates ??= new CandidateEstimateRepository(context);

        private ICapitalAccountRepository capitalAccounts;
        public ICapitalAccountRepository CapitalAccounts => capitalAccounts ??= new CapitalAccountRepository(context);

        private IFinancialTransactionRepository financialTransactions;
        public IFinancialTransactionRepository FinancialTransactions => financialTransactions ??= new FinancialTransactionRepository(context);

        private IVehicleRepository vehicles;
        public IVehicleRepository Vehicles => vehicles ??= new VehicleRepository(context);

        private IVehicleCostPlanItemRepository vehicleCostPlanItems;
        public IVehicleCostPlanItemRepository VehicleCostPlanItems => vehicleCostPlanItems ??= new VehicleCostPlanItemRepository(context);

        private IVehicleExpenseRepository vehicleExpenses;
        public IVehicleExpenseRepository VehicleExpenses => vehicleExpenses ??= new VehicleExpenseRepository(context);

        private IVehicleStatusHistoryRepository vehicleStatusHistory;
        public IVehicleStatusHistoryRepository VehicleStatusHistory => vehicleStatusHistory ??= new VehicleStatusHistoryRepository(context);

        private IVehicleListingRepository vehicleListings;
        public IVehicleListingRepository VehicleListings => vehicleListings ??= new VehicleListingRepository(context);

        private IVehicleSaleRepository vehicleSales;
        public IVehicleSaleRepository VehicleSales => vehicleSales ??= new VehicleSaleRepository(context);

        private IVehicleReservationRepository vehicleReservations;
        public IVehicleReservationRepository VehicleReservations => vehicleReservations ??= new VehicleReservationRepository(context);

        private IVehiclePhotoRepository vehiclePhotos;
        public IVehiclePhotoRepository VehiclePhotos => vehiclePhotos ??= new VehiclePhotoRepository(context);

        private IVehicleDocumentRepository vehicleDocuments;
        public IVehicleDocumentRepository VehicleDocuments => vehicleDocuments ??= new VehicleDocumentRepository(context);

        public UnitOfWork(DealerManagerDbContext context)
        {
            this.context = context;
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => context.SaveChangesAsync(cancellationToken);

        public IDbContextTransaction BeginTransaction()
            => context.Database.BeginTransaction(IsolationLevel.Serializable);

        // Serializable isolation protects version allocation and status transitions.
        public async Task<T> ExecuteInTransaction<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
        {
            await using var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception exception)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                context.ChangeTracker.Clear();
                var databaseException = exception as PostgresException ?? exception.InnerException as PostgresException;
                if (databaseException?.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
                    throw new DBConcurrencyException("Data changed concurrently. Retry the complete request.", exception);

                throw;
            }
        }
    }
}
