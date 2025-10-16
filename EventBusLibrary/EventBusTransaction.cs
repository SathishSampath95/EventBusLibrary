using Microsoft.EntityFrameworkCore.Storage;

namespace EventBusLibrary;

internal class EventBusTransaction : IEventBusTransaction
{
    private readonly IDbContextTransaction dbContextTransaction;

    internal EventBusTransaction(IDbContextTransaction dbContextTransaction)
    {
        this.dbContextTransaction = dbContextTransaction;
    }
    
    public async Task Commit(CancellationToken cancellationToken = default)
    {
        await dbContextTransaction.CommitAsync(cancellationToken);
    }

    public async Task Rollback(CancellationToken cancellationToken = default)
    {
        await dbContextTransaction.RollbackAsync(cancellationToken);
    }
    
    public void Dispose()
    {
        dbContextTransaction.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await dbContextTransaction.DisposeAsync();
    }
}