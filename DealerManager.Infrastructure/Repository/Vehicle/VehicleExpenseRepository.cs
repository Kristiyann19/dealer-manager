using DealerManager.Application.FilterDtos;
using DealerManager.Domain.Entities;
using DealerManager.Application.IRepository.Vehicle;
using DealerManager.Infrastructure.Persistence;

namespace DealerManager.Infrastructure.Repository.Vehicle
{
    public class VehicleExpenseRepository : BaseRepository<VehicleExpense, FilterDto<VehicleExpense>, DealerManagerDbContext>, IVehicleExpenseRepository
    {
        public VehicleExpenseRepository(DealerManagerDbContext context) : base(context)
        {
        }
    }
}
