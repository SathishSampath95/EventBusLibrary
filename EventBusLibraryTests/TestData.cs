using EventBusLibrary;
using Microsoft.Extensions.Configuration;

namespace EventBusLibraryTests;

public class TestData
{
    public static IConfigurationRoot GetConfigWithTopics()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "NestedValue1" },
            { "EventBusOptions:Topics:0", "NestedValue2" },
            { "EventBusOptions:Topics:1", "NestedValue3" }
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();
    }

    public static IConfigurationRoot GetConfigWithoutTopics()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "NestedValue1" }
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();
    }

    public static IConfigurationRoot GetConfigWithGroupTopics()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "NestedValue1" },
            { "EventBusOptions:GroupTopics:0:Topics:0", "NestedValue2" },
            { "EventBusOptions:GroupTopics:0:Topics:1", "NestedValue3" },
            { "EventBusOptions:GroupTopics:1:Topics:0", "NestedValue4" },
            { "EventBusOptions:GroupTopics:1:Topics:1", "NestedValue5" }
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();
    }

    public static Dictionary<string, string> GetConfigWithoutAddresses()
    {
        Dictionary<string, string> myConfiguration = new()
        {
             { "ManageSensitiveData", "true" },
             { "EventBusOptions:Topics:0", "NestedValue2" }
        };

        return myConfiguration;
    }

    public static Dictionary<string, string> GetConfigWithInvalidAddress()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "invalidurl" }
        };

        return myConfiguration;
    }

    public static Dictionary<string, string> GetConfigWithTopicsAndGroupTopics()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "http://localhost:9092" },
            { "EventBusOptions:Topics:0", "NestedValue2" },
            { "EventBusOptions:Topics:1", "NestedValue3" },
            { "EventBusOptions:Topics:2", "NestedValue3" },
            { "EventBusOptions:GroupTopics:0:Topics:0", "NestedValue4" },
            { "EventBusOptions:GroupTopics:0:Topics:1", "NestedValue5" },
            { "EventBusOptions:GroupTopics:1:Topics:0", "NestedValue6" },
            { "EventBusOptions:GroupTopics:1:Topics:1", "NestedValue7" }
        };

        return myConfiguration;
    }

    public static Dictionary<string, string> GetConfigWithDuplicatedTopics()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "http://localhost:9092" },
            { "EventBusOptions:Topics:0", "NestedValue2" },
            { "EventBusOptions:Topics:1", "NestedValue3" },
            { "EventBusOptions:Topics:2", "NestedValue3" }
        };

        return myConfiguration;
    }

    public static Dictionary<string, string> GetConfigWithDuplicatedTopicsInGroups()
    {
        Dictionary<string, string> myConfiguration = new()
        {
            { "ManageSensitiveData", "true" },
            { "EventBusOptions:Addresses", "http://localhost:9092" },
            { "EventBusOptions:GroupTopics:0:Topics:0", "NestedValue1" },
            { "EventBusOptions:GroupTopics:0:Topics:1", "NestedValue2" },
            { "EventBusOptions:GroupTopics:1:Topics:0", "NestedValue2" },
            { "EventBusOptions:GroupTopics:1:Topics:1", "NestedValue3" }
        };

        return myConfiguration;
    }

    [ProduceEvent("Test", "test-event")]
    public class ProduceEvent
    {
        public int Id { get; set; }
    }

    [ConsumeEvent("test-event")]
    public class ConsumeEvent
    {
        public int Id { get; set; }
        public string _eventBody { get; set; }
        public Dictionary<string, string> _eventHeaders { get; set; }
    }
}