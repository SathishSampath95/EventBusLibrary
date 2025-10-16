namespace EventBusLibrary;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class ConsumeEventAttribute(string eventType, bool checkPredecessor = true)
    : Attribute
{
    public string EventType { get; set; } = eventType;

    public bool CheckPredecessor { get; set; } = checkPredecessor;
}