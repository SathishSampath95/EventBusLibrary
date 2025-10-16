using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using CommonLibrary;
using DotNetCore.CAP;
using Elastic.Apm;
using Elastic.Apm.Api;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

[assembly: InternalsVisibleTo("EventBusLibraryTests")]
namespace EventBusLibrary;

internal class Consumer(IServiceProvider serviceProvider)
    : ICapSubscribe
{
    [CapSubscribe("")]
    public async Task Consume(JsonElement @event, [FromCap] CapHeader header, CancellationToken cancellationToken)
    {
        if (!header.TryGetValue("event-type", out string eventType) ||
            !EventBus.GetEventsMetadata().TryGetValue(eventType, out EventMetadata metadata) ||
            header.ContainsKey("is-duplicate"))
        {
            return;
        }

        using Activity activity = new Activity($"consume {eventType}");
        activity.SetIdFormat(ActivityIdFormat.W3C);

        if (!header.TryGetValue("apm-distributed-tracing-data", out string apmDistributedTracingData))
        {
            apmDistributedTracingData = $"00-{ActivityTraceId.CreateRandom()}-{ActivitySpanId.CreateRandom()}-01";
        }

        activity.SetParentId(apmDistributedTracingData);
        activity.Start();

        try
        {
            await ConsumeEvent(@event, header, eventType, metadata, apmDistributedTracingData, cancellationToken);
        }
        catch (Exception ex)
        {
            header.TryGetValue("user-id", out string userId);

            int capRetryCount = 0;

            if (header.TryGetValue("cap-retry-count", out string capRetryCountStr))
            {
                _ = int.TryParse(capRetryCountStr, out capRetryCount);
            }

            //logger.LogError(ex, "Event {EventType} was consumed unsuccessfully. UserId: {UserId}, CapRetryCount: {CapRetryCount}", eventType, userId, capRetryCount);

            if (ex is OperationCanceledException)
            {
                throw new Exception(ex.Message, ex);
            }

            throw;
        }
    }

    private static JsonSerializerOptions GetJsonSerializerOptions()
    {
        JsonSerializerOptions options = new() { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());

        return options;
    }

    private async Task ConsumeEvent(
        JsonElement @event,
        CapHeader header,
        string eventType,
        EventMetadata metadata,
        string apmDistributedTracingData,
        CancellationToken cancellationToken)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        Exception exception = null;
        ITransaction apmTransaction = null;

        DistributedTracingData distributedTracingData = DistributedTracingData.TryDeserializeFromString(apmDistributedTracingData);
        apmTransaction = Agent.Tracer.StartTransaction(eventType, "EventConsumer", distributedTracingData);

        RequestMetadata requestMetadata = serviceProvider.GetService<RequestMetadata>();

        if (requestMetadata != null)
        {
            if (header.TryGetValue("user-id", out string userId))
            {
                requestMetadata.UserId = userId;
            }
        }

        Dictionary<string, object> properties = new()
        {
            { "UserId", requestMetadata?.UserId },
            { "EventType", eventType },
            { "MessageId", header.GetValueOrDefault("cap-db-id") },
            { "Partition", header.GetValueOrDefault("kafka.partition") },
            { "Offset", header.GetValueOrDefault("kafka.offset") }
        };

        //using IDisposable i = logger.BeginScope(properties);
        object obj = @event.Deserialize(metadata.Type, GetJsonSerializerOptions());
        metadata.Type.GetProperty("_eventBody")?.SetValue(obj, @event.GetRawText(), null);
        metadata.Type.GetProperty("_eventHeaders")
            ?.SetValue(obj, header.ToDictionary(h => h.Key, h => h.Value), null);

        IMediator mediator = serviceProvider.GetRequiredService<IMediator>();

        try
        {
            await mediator.Send(obj, cancellationToken);
        }
        catch (Exception ex)
        {
            exception = ex;
            apmTransaction?.CaptureException(ex);
            throw;
        }
        finally
        {
            int capRetryCount = 0;

            if (exception is not null
                && header.TryGetValue("cap-retry-count", out string capRetryCountStr))
            {
                _ = int.TryParse(capRetryCountStr, out capRetryCount);
            }

            stopwatch.Stop();
            
            // logger.Log(
            //     exception != null
            //         ? (exception is AppException appException) ? appException.LogLevel : LogLevel.Error
            //         : LogLevel.Information,
            //     exception,
            //     "Event {EventType} was consumed {Status} in {ElapsedMilliseconds} milliseconds. Cap retry count: {CapRetryCount}",
            //     eventType,
            //     exception != null ? "unsuccessfully" : "successfully",
            //     stopwatch.ElapsedMilliseconds,
            //     capRetryCount);

            apmTransaction?.End();
        }
    }
}