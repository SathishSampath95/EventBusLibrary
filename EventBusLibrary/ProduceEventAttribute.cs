namespace EventBusLibrary;

[AttributeUsage(AttributeTargets.Class)]
public class ProduceEventAttribute(string topic, string eventType)
    : Attribute
{
    public string Topic { get; set; } = topic;

    public string EventType { get; set; } = eventType;
}