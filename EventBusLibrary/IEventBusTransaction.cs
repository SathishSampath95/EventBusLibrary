namespace EventBusLibrary;

public interface IEventBusTransaction : IDisposable, IAsyncDisposable
{
    Task Commit(CancellationToken cancellationToken = default);

    Task Rollback(CancellationToken cancellationToken = default);
}