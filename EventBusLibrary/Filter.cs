using DotNetCore.CAP.Filter;
using DotNetCore.CAP.Kafka;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventBusLibrary;

internal class Filter(
    IServiceProvider serviceProvider,
    IOptionsSnapshot<EventBusOptions> eventBusOptions,
    ILogger<Filter> logger,
    TimeProvider timeProvider)
    : SubscribeFilter
{
    private readonly DbContext db = (DbContext)serviceProvider.GetRequiredService(EventBus.GetDbContextType());
    private readonly EventBusOptions eventBusOptions = eventBusOptions.Value;

    public override async Task OnSubscribeExecutingAsync(ExecutingContext context)
    {
        context.DeliverMessage.Headers.TryGetValue("event-type", out string eventType);

        if (string.IsNullOrWhiteSpace(eventType))
        {
            await Delete("received", context);
            return;
        }

        EventBus.GetEventsMetadata().TryGetValue(eventType, out EventMetadata metadata);

        if (metadata is null)
        {
            await Delete("received", context);
            return;
        }

        if (await IsDuplicate(context, eventType))
        {
            await Delete("received", context);
            return;
        }

        if (metadata.CheckPredecessor)
        {
            await CheckPredecessor(context, eventType);
        }

        context.DeliverMessage.Headers["cap-db-id"] = context.MediumMessage.DbId;
        context.DeliverMessage.Headers["cap-retry-count"] = context.MediumMessage.Retries.ToString();
    }

    public override async Task OnSubscribeExecutedAsync(ExecutedContext context)
    {
        if (context.MediumMessage.Retries > 0)
        {
            await Delete("failed", context);
        }
    }

    public override async Task OnSubscribeExceptionAsync(ExceptionContext context)
    {
        await InsertFailed(context);
        await Delete("successful", context);
        UpdateRetries(context);
    }

    private async Task<bool> IsDuplicate(ExecutingContext context, string eventType)
    {
        if (context.DeliverMessage.Headers.TryGetValue("idempotency-key", out string idempotencyKey))
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(@"INSERT INTO ""cap"".""successful"" VALUES ({0}, {1}, {2})", Convert.ToInt64(context.MediumMessage.DbId), idempotencyKey, timeProvider.GetUtcNow().UtcDateTime.AddSeconds(eventBusOptions.SucceedMessageExpiredAfter));
            }
            catch (Exception ex) //when (ex.SqlState == "23505")
            {
                context.DeliverMessage.Headers["is-duplicate"] = true.ToString();

                Log(context, eventType, ex, $"Successful event with the same idempotency key {idempotencyKey} already exists", LogLevel.Warning);

                return true;
            }
        }

        return false;
    }

    private async Task CheckPredecessor(ExecutingContext context, string eventType)
    {
        if (context.DeliverMessage.Headers.TryGetValue("kafka_key", out string key) && // adjust key name if needed
            context.DeliverMessage.Headers.TryGetValue("timestamp", out string timestamp))
        {
            await using SqlConnection connection = new SqlConnection(db.Database.GetConnectionString());
            await connection.OpenAsync();

            string query = @"SELECT TOP 1 1 
                         FROM [cap].[failed] 
                         WHERE [Key] = @key AND [Timestamp] < @timestamp";

            await using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@key", key);
            command.Parameters.AddWithValue("@timestamp", Convert.ToInt64(timestamp));

            var result = await command.ExecuteScalarAsync();

            if (result != null)
            {
                context.DeliverMessage.Headers["predecessor-failed"] = true.ToString();

                var exception = new Exception($"Failed event with the same key {key} and lesser timestamp already exists");

                Log(context, eventType, exception, exception.Message, LogLevel.Error);

                throw exception;
            }
        }
    }

    private async Task Delete(string tableName, FilterContext context)
    {
        try
        {
            await db.Database.ExecuteSqlRawAsync(@$"DELETE FROM ""cap"".""{tableName}"" WHERE ""Id"" = {{0}}", Convert.ToInt64(context.MediumMessage.DbId));
        }
        catch (Exception ex)
        {
            Log(context, null, ex, $"Error while deleting record from table: {tableName}", LogLevel.Error);

            throw;
        }
    }

    private async Task InsertFailed(ExceptionContext context)
    {
        try
        {
            if (context.DeliverMessage.Headers.TryGetValue(KafkaHeaders.KafkaKey, out string key) &&
                context.DeliverMessage.Headers.TryGetValue("timestamp", out string timestamp) &&
                !context.DeliverMessage.Headers.ContainsKey("predecessor-failed"))
            {
                await db.Database.ExecuteSqlRawAsync(@"INSERT INTO ""cap"".""failed"" VALUES ({0}, {1}, {2}, {3}) ON CONFLICT DO NOTHING", Convert.ToInt64(context.MediumMessage.DbId), key, Convert.ToInt64(timestamp), timeProvider.GetUtcNow().UtcDateTime.AddSeconds(eventBusOptions.FailedMessageExpiredAfter));
            }
        }
        catch (Exception ex)
        {
            Log(context, null, ex, $"Error while inserting record to table: failed", LogLevel.Error);

            throw;
        }
    }

    private void UpdateRetries(ExceptionContext context)
    {
        if (context.Exception is AppValidationException)
        {
            context.MediumMessage.Retries = eventBusOptions.FailedRetryCount - 1;
        }
    }

    private void Log(FilterContext context, string eventType, Exception ex, string message, LogLevel logLevel)
    {
        Dictionary<string, object> properties = new()
        {
            { "MessageId", Convert.ToInt64(context.MediumMessage.DbId) },
            { "Partition", context.DeliverMessage.Headers.TryGetValue("kafka.partition", out string partition) ? partition : null },
            { "Offset", context.DeliverMessage.Headers.TryGetValue("kafka.offset", out string offset) ? offset : null },
            { "TraceId", context.DeliverMessage.Headers.TryGetValue("trace-id", out string traceId) ? traceId : null },
            { "UserId", context.DeliverMessage.Headers.TryGetValue("user-id", out string userId) ? userId : null },
            { "IdempotencyKey", context.DeliverMessage.Headers.TryGetValue("idempotency-key", out string idempotencyKey) ? idempotencyKey : null }
        };

        // using (logger.BeginScope(properties))
        // {
        //     logger.Log(
        //         logLevel,
        //         ex,
        //         $"Event {(eventType != null ? "EventType " : string.Empty)}was consumed unsuccessfully. {{Message}}. Cap retry count: {{CapRetryCount}}",
        //         eventType,
        //         message,
        //         context.MediumMessage.Retries);
        // }
    }
}