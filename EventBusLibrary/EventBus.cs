using System.Data;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Reflection;
using CommonLibrary;
using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventBusLibrary;

internal class EventBus(
    IServiceProvider serviceProvider,
    ICapPublisher capPublisher,
    TimeProvider timeProvider) : IEventBus
{
    private static Dictionary<string, EventMetadata> eventsMetadata;
    private static Type dbContextType;
    
    public IEventBusTransaction BeginTransaction()
    {
        DbContext dbContext = (DbContext)serviceProvider.GetRequiredService(dbContextType);
        IDbContextTransaction dbContextTransaction = dbContext.Database.BeginTransaction(capPublisher, false);

        return new EventBusTransaction(dbContextTransaction);
    }

    public IEventBusTransaction BeginTransaction(IsolationLevel isolationLevel)
    {
        DbContext dbContext = (DbContext)serviceProvider.GetRequiredService(dbContextType);
        IDbContextTransaction dbContextTransaction = dbContext.Database.BeginTransaction(isolationLevel, capPublisher, false);
        
        return new EventBusTransaction(dbContextTransaction);
    }

    public async Task Produce<T>(T @event, string key, IDictionary<string, string> headers = default,
        TimeSpan? timeSpan = default, CancellationToken cancellationToken = default)
    {
        ProduceEventAttribute attribute = @event.GetType().GetCustomAttribute<ProduceEventAttribute>() ?? throw new InvalidOperationException("Event does not have ProduceEventAttribute");
        string eventType = attribute.EventType;
        string topic = attribute.Topic;
        
        await Produce(topic, eventType, @event, key, headers, timeSpan, cancellationToken);
    }

    public async Task Produce<T>(string topic, string eventType, T @event, string key,
        IDictionary<string, string> headers = default, TimeSpan? timeSpan = default, CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(key, out Guid _))
        {
            throw new ArgumentException("Key must be a valid Guid");
        }
        
        Stopwatch stopwatch = Stopwatch.StartNew();
        
        RequestMetadata requestMetadata = serviceProvider.GetService<RequestMetadata>();

        headers ??= new Dictionary<string, string>();
        headers.Add("user-id", requestMetadata?.UserId);
        headers.Add("timestamp", DateTime.UtcNow.ToString());
        headers.Add("language", CultureInfo.CurrentCulture.Name);
        headers.Add("source", (Assembly.GetEntryAssembly() ?? Assembly.GetCallingAssembly()).GetName().Name);
        
        Dictionary<string, string> headersDictionary = headers.ToDictionary(header => header.Key, header => header.Value);

        if (timeSpan != null)
        {
            await capPublisher.PublishDelayAsync(timeSpan.Value,
                $"{topic}",
                @event,
                headersDictionary,
                cancellationToken);
        }
        else
        {
            await capPublisher.PublishAsync(
                $"{topic}",
                @event,
                headersDictionary,
                cancellationToken);
        }
        // Logg the Props
        
        stopwatch.Stop();
    }
    
    
    internal static void SetEventsMetadata()
    {
        eventsMetadata = new Dictionary<string, EventMetadata>();

        ParallelQuery<Type> types = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => !assembly.IsDynamic &&
                               !assembly.FullName.StartsWith("System") &&
                               !assembly.FullName.StartsWith("Microsoft"))
            .AsParallel()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetCustomAttributes<ConsumeEventAttribute>().Any());

        foreach (Type type in types)
        {
            List<ConsumeEventAttribute> attributes = type.GetCustomAttributes<ConsumeEventAttribute>().ToList();

            foreach (ConsumeEventAttribute attribute in attributes)
            {
                eventsMetadata[attribute.EventType] = new EventMetadata { CheckPredecessor = attribute.CheckPredecessor, Type = type };
            }
        }
    }

    internal static Dictionary<string, EventMetadata> GetEventsMetadata()
    {
        return eventsMetadata;
    }

    internal static void SetDbContextType(Type type)
    {
        type.EnsureNotNull();

        dbContextType = type;
    }

    internal static Type GetDbContextType()
    {
        return dbContextType;
    }
}