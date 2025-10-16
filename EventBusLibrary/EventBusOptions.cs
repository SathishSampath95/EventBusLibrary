using System.ComponentModel.DataAnnotations;
using DotNetCore.CAP;

namespace EventBusLibrary;

internal class EventBusOptions : CapOptions
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "{0} is required")]
    public string Addresses { get; set; }

    public string[] Topics { get; set; } = [];

    public GroupTopic[] GroupTopics { get; set; } = [];

    public Dictionary<string, string> KafkaConfig { get; set; }

    public short? PartitionCount { get; set; }

    public int? QueuedMessagesBacktrackTimeWindowMinutes { get; set; }
}

internal class GroupTopic
{
    public string[] Topics { get; set; } = [];

    public byte SubscriberParallelExecuteThreadCount { get; set; } = 1;
}