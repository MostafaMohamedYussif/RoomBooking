namespace RoomBooking.Application.Abstractions;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs the operation inside a database transaction that is committed only if the operation succeeds.
    /// Used to make "check for overlap, then insert" atomic.
    /// </summary>
    Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken);
}
