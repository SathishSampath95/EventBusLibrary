using System.Data;

namespace EventBusLibrary;

public interface IEventBus
{
    /// <summary>
    /// Starts a new transaction.
    /// </summary>
    /// <returns>An <see cref="IEventBusTransaction" /> that represents the started transaction.</returns>
    IEventBusTransaction BeginTransaction();

    /// <summary>
    /// Starts a new transaction.
    /// </summary>
    /// <param name="isolationLevel">Db transaction isolation level.</param>
    /// <returns>An <see cref="IEventBusTransaction" /> that represents the started transaction.</returns>
    IEventBusTransaction BeginTransaction(IsolationLevel isolationLevel);

    /// <summary>
    /// Publish an event with key and custom headers immediately or delay the publishing with desired time span.
    /// </summary>
    /// <typeparam name="T">Type of event.</typeparam>
    /// <param name="event">Event object to be published.</param>
    /// <param name="key">Event identification for always placing the event in the same partition (to ensure proper ordering). If your event does not have unique event identification (or order is not important), just pass a new guid (Guid.NewGuid().ToString()). Should have Guid structure.</param>
    /// <param name="tenantId">Id of the tenant that triggered the event. Default is RequestMetadata.TenantId.</param>
    /// <param name="headers">Additional event headers.</param>
    /// <param name="timeSpan">Delay for publishing of event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task Produce<T>(T @event, string key, IDictionary<string, string> headers = default, TimeSpan? timeSpan = default, CancellationToken cancellationToken = default);

    /// <summary>
    /// This is Test Method For MockServer! Publish an event to specified topic with key and custom headers immediately or delay the publishing with desired time span.
    /// </summary>
    /// <typeparam name="T">Type of event.</typeparam>
    /// <param name="topic">Topic name.</param>
    /// <param name="eventType">Event Type.</param>
    /// <param name="event">Event object to be published.</param>
    /// <param name="key">Event identification for always placing the event in the same partition (to ensure proper ordering). If your event does not have unique event identification (or order is not important), just pass a new guid (Guid.NewGuid().ToString()). Should have Guid structure.</param>
    /// <param name="tenantId">Id of the tenant that triggered the event. Default is RequestMetadata.TenantId.</param>
    /// <param name="headers">Additional event headers.</param>
    /// <param name="timeSpan">Delay for publishing of event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task Produce<T>(string topic, string eventType, T @event, string key, IDictionary<string, string> headers = default, TimeSpan? timeSpan = default, CancellationToken cancellationToken = default);
}