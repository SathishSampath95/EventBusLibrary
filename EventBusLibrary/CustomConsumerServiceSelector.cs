using DotNetCore.CAP;
using DotNetCore.CAP.Internal;
using Microsoft.Extensions.Options;

namespace EventBusLibrary;

internal class CustomConsumerServiceSelector(
    IServiceProvider serviceProvider,
    IOptionsMonitor<EventBusOptions> eventBusOptions)
    : ConsumerServiceSelector(serviceProvider)
{
    private readonly EventBusOptions eventBusOptions = eventBusOptions.CurrentValue;

    protected override IEnumerable<ConsumerExecutorDescriptor> FindConsumersFromInterfaceTypes(IServiceProvider provider)
    {
        List<ConsumerExecutorDescriptor> consumers = new();
        ConsumerExecutorDescriptor consumer = base.FindConsumersFromInterfaceTypes(provider).Single();
        int group = 0;

        foreach (string topic in eventBusOptions.Topics)
        {
            consumers.Add(new ConsumerExecutorDescriptor
            {
                ServiceTypeInfo = consumer.ServiceTypeInfo,
                MethodInfo = consumer.MethodInfo,
                ImplTypeInfo = consumer.ImplTypeInfo,
                Attribute = new CapSubscribeAttribute(topic, consumer.Attribute.IsPartial) { Group = consumer.Attribute.Group },
                ClassAttribute = consumer.ClassAttribute,
                Parameters = consumer.Parameters,
                TopicNamePrefix = consumer.TopicNamePrefix
            });
        }

        if (eventBusOptions.Topics.Length > 0)
        {
            group++;
        }

        foreach (GroupTopic groupTopic in eventBusOptions.GroupTopics)
        {
            foreach (string topic in groupTopic.Topics)
            {
                consumers.Add(new ConsumerExecutorDescriptor
                {
                    ServiceTypeInfo = consumer.ServiceTypeInfo,
                    MethodInfo = consumer.MethodInfo,
                    ImplTypeInfo = consumer.ImplTypeInfo,
                    Attribute = new CapSubscribeAttribute(topic, consumer.Attribute.IsPartial) { Group = $"{consumer.Attribute.Group}.group_{group}", GroupConcurrent = groupTopic.SubscriberParallelExecuteThreadCount },
                    ClassAttribute = consumer.ClassAttribute,
                    Parameters = consumer.Parameters,
                    TopicNamePrefix = consumer.TopicNamePrefix
                });
            }

            group++;
        }

        return consumers;
    }
}