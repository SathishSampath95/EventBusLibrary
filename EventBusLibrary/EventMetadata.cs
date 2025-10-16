namespace EventBusLibrary;

internal class EventMetadata
{
    public bool CheckPredecessor { get; set; }

    public Type Type { get; set; }
}