using DotNetCore.CAP.Internal;
using DotNetCore.CAP.Messages;
using DotNetCore.CAP.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EventBusLibrary;

public static class EventBusUtils
{
    public static IServiceCollection AddEventBus(this IServiceCollection services, IConfiguration configuration,
        Type dbContextType, Action<FailedInfo> failedThresholdCallback)
    {
        EventBus.SetEventsMetadata();
        EventBus.SetDbContextType(dbContextType);
        
        IConfigurationSection eventBusSection = configuration.GetRequiredSection(nameof(EventBusOptions));

        services.AddOptions<EventBusOptions>()
            .BindConfiguration(nameof(EventBusOptions))
            .Validate(ValidateEventBusOptionsAddresses, $"Addresses is invalid in {nameof(EventBusOptions)}")
            .Validate(ValidateEventBusOptionsTopicsAndGroupTopics,
                $"Use either Group topics or topics in {nameof(EventBusOptions)}")
            .Validate(ValidateEventBusOptionsDuplicatedTopics, $"Duplicated topics in {nameof(EventBusOptions)}")
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddCap(options =>
        {
            eventBusSection.Bind(options);
            EventBusOptions eventBusOptions = new EventBusOptions();
            eventBusSection.Bind(eventBusOptions);

            options.UseDashboard(dashboardOptions => dashboardOptions.PathBase = configuration["PATH_BASE"]);
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnectionString"));
            options.UseKafka(kafkaOptions =>
            {
                kafkaOptions.Servers = string.Join(",", eventBusOptions.Addresses.Split(',').Select(address =>
                    address.TrimStart("https".ToCharArray()).TrimStart("://".ToCharArray()).TrimEnd('/')));
                if (eventBusOptions.KafkaConfig != null)
                {
                    foreach (KeyValuePair<string, string> item in eventBusOptions.KafkaConfig)
                    {
                        kafkaOptions.MainConfig[item.Key] = item.Value;
                    }
                }

                kafkaOptions.CustomHeadersBuilder = (result, provider) =>
                {
                    List<KeyValuePair<string, string>> headers = new List<KeyValuePair<string, string>>()
                    {
                        new("kafka.partition", result.Partition.ToString()),
                        new("kafka.offset", result.Offset.ToString())
                    };
                    Confluent.Kafka.IHeader messageId =
                        result.Message.Headers.SingleOrDefault(header => header.Key == Headers.MessageId);

                    if (messageId == null)
                    {
                        headers.Add(new KeyValuePair<string, string>(Headers.MessageId,
                            Guid.NewGuid().ToString().ToLower()));
                    }

                    Confluent.Kafka.IHeader messageName =
                        result.Message.Headers.SingleOrDefault(header => header.Key == Headers.MessageName);

                    if (messageName == null)
                    {
                        headers.Add(new KeyValuePair<string, string>(Headers.MessageName, result.Topic));
                    }

                    Confluent.Kafka.IHeader eventType =
                        result.Message.Headers.SingleOrDefault(header => header.Key == "event-type");

                    if (eventType == null)
                    {
                        headers.Add(new KeyValuePair<string, string>("event-type", result.Topic));
                    }

                    return headers;
                };
                if (eventBusOptions.PartitionCount.HasValue)
                {
                    kafkaOptions.TopicOptions.NumPartitions = eventBusOptions.PartitionCount.Value;
                }
            });
            options.FailedThresholdCallback = failedThresholdCallback;
            options.UseStorageLock = true;
        }).AddSubscribeFilter<Filter> ();

        services.AddScoped<IEventBus, EventBus>()
            .AddTransient<Consumer>()
            .AddSingleton<IConsumerServiceSelector, CustomConsumerServiceSelector>()
            .AddSingleton<IStorageInitializer, CustomSqlServerStorageInitializer>();
        
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
    
    
    private static bool ValidateEventBusOptionsAddresses(EventBusOptions eventBusOptions)
    {
        string[] addresses = eventBusOptions.Addresses?.Split(",") ?? Array.Empty<string>();

        foreach (string address in addresses)
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out _))
            {
                return false;
            }
        }

        return true;
    }

    private static bool ValidateEventBusOptionsTopicsAndGroupTopics(EventBusOptions eventBusOptions)
    {
        return !(eventBusOptions.Topics.Length > 0 && eventBusOptions.GroupTopics.Length > 0);
    }

    private static bool ValidateEventBusOptionsDuplicatedTopics(EventBusOptions eventBusOptions)
    {
        List<string> topics = eventBusOptions.Topics
            .Concat(eventBusOptions.GroupTopics.SelectMany(groupTopic => groupTopic.Topics)).ToList();

        return topics.Count == topics.Distinct().Count();
    }
}