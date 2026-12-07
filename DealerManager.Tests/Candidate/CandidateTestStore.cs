using DealerManager.Infrastructure.Service.DomainValidations;
using DealerManager.Infrastructure.Service.Validations.Candidate;
using DealerManager.Tests.Identity;
using DealerManager.Application.IRepository;
using DealerManager.Domain.Entities;
using DealerManager.Infrastructure.Persistence;
using DealerManager.Infrastructure.Repository;
using DealerManager.Infrastructure.Service.Candidate;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DealerManager.Tests.Candidate;

internal sealed class FixedTimeProvider : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 9, 23, 12, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class CandidateTestStore : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public DealerManagerDbContext Context { get; }
    public FixedTimeProvider Clock { get; } = new();
    public CandidateService Service { get; }
    public UnitOfWork UnitOfWork { get; }

    public CandidateTestStore(Func<IUnitOfWork, IUnitOfWork>? decorateUnitOfWork = null)
    {
        connection.Open();
        Context = new DealerManagerDbContext(new DbContextOptionsBuilder<DealerManagerDbContext>()
            .UseSqlite(connection).Options, new TestCurrentUser());
        TestOwnerSession.Initialize(Context);
        UnitOfWork = new UnitOfWork(Context);
        var domainValidator = new DomainValidatorService();
        var candidateValidation = new CandidateValidationService(domainValidator, Clock);
        var estimateValidation = new CandidateEstimateValidationService(domainValidator, candidateValidation);
        Service = new CandidateService(
            decorateUnitOfWork?.Invoke(UnitOfWork) ?? UnitOfWork, new CandidateFinancialCalculator(domainValidator, estimateValidation), Clock,
            new AutoMapper.MapperConfiguration(config => config.AddMaps(typeof(DealerManager.Infrastructure.AutoMapperProfiles.CandidateProfile).Assembly)).CreateMapper(), candidateValidation, estimateValidation);
    }

    public static CandidateFinancialCalculator CreateCalculator()
    {
        var domainValidator = new DomainValidatorService();
        return new CandidateFinancialCalculator(domainValidator,
            new CandidateEstimateValidationService(domainValidator, new CandidateValidationService(domainValidator, TimeProvider.System)));
    }

    public void Dispose()
    {
        Context.Dispose();
        connection.Dispose();
    }
}
