using System.Data;
using Microsoft.EntityFrameworkCore;
using RoomBooking.Application.Abstractions;

namespace RoomBooking.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        // On SQLite this starts a write transaction straight away (BEGIN IMMEDIATE),
        // so two concurrent bookings are serialised: the second one waits, then sees the first.
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var result = await operation();

        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}
