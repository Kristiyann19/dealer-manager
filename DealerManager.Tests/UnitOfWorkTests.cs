using DealerManager.Application.IRepository;
using DealerManager.Domain.Entities;
using DealerManager.Tests.Candidate;
using Microsoft.EntityFrameworkCore;
using CandidateEntity = DealerManager.Domain.Entities.Candidate;

namespace DealerManager.Tests;

public class UnitOfWorkTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RepositoriesParticipateInTheSameExplicitTransaction(bool commit)
    {
        using var store = new CandidateTestStore();
        IUnitOfWork unitOfWork = store.UnitOfWork;

        using (var transaction = unitOfWork.BeginTransaction())
        {
            await unitOfWork.Candidates.Create(new CandidateEntity { Make = "Test", Model = "Transaction" });
            await unitOfWork.CapitalAccounts.Create(new CapitalAccount { Name = "Test account", Currency = "EUR", IsActive = true });
            await unitOfWork.SaveChangesAsync();

            Assert.Equal(1, await unitOfWork.Context.Set<CandidateEntity>().CountAsync());
            Assert.Equal(1, await unitOfWork.Context.Set<CapitalAccount>().CountAsync());

            if (commit)
                await transaction.CommitAsync();
            else
                await transaction.RollbackAsync();
        }

        store.Context.ChangeTracker.Clear();
        Assert.Equal(commit ? 1 : 0, await store.Context.Candidates.CountAsync());
        Assert.Equal(commit ? 1 : 0, await store.Context.CapitalAccounts.CountAsync());
    }
}
