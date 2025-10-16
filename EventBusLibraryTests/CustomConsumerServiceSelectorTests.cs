using System.Reflection;
using DotNetCore.CAP.Internal;
using EventBusLibrary;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EventBusLibraryTests;

public class CustomConsumerServiceSelectorTests
{
    private static readonly string AssemblyName = (Assembly.GetEntryAssembly() ?? Assembly.GetCallingAssembly()).GetName().Name?.ToLowerInvariant();

    [Fact]
    public void CustomServiceSelector_WithoutTopics_ShouldExit()
    {
        // Arrange
        IServiceProvider provider = GetProvider(TestData.GetConfigWithoutTopics);
        IConsumerServiceSelector selector = provider.GetRequiredService<IConsumerServiceSelector>();

        // Act
        IReadOnlyList<ConsumerExecutorDescriptor> executorList = selector.SelectCandidates();

        // Assert
        Assert.Empty(executorList);
    }

    [Fact]
    public void CustomServiceSelector_WithTopics_ShouldReturnDescriptorList()
    {
        // Arrange
        IServiceProvider provider = GetProvider(TestData.GetConfigWithTopics);
        IConsumerServiceSelector selector = provider.GetRequiredService<IConsumerServiceSelector>();

        // Act
        IReadOnlyList<ConsumerExecutorDescriptor> executorList = selector.SelectCandidates();

        // Assert
        Assert.Multiple(
            () => Assert.Equal(2, executorList.Count),
            () => Assert.Equal(executorList[0].Attribute.Group, executorList[1].Attribute.Group),
            () => Assert.Equal($"cap.queue.{AssemblyName}.v1", executorList[0].Attribute.Group),
            () => Assert.Equal("NestedValue2", executorList[0].TopicName));
    }

    [Fact]
    public void CustomServiceSelector_WithGroupTopics_ShouldReturnDescriptorList()
    {
        // Arrange
        IServiceProvider provider = GetProvider(TestData.GetConfigWithGroupTopics);
        IConsumerServiceSelector selector = provider.GetRequiredService<IConsumerServiceSelector>();

        // Act
        IReadOnlyList<ConsumerExecutorDescriptor> executorList = selector.SelectCandidates();

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4, executorList.Count),
            () => Assert.Equal(executorList[0].Attribute.Group, executorList[1].Attribute.Group),
            () => Assert.Equal($"cap.queue.{AssemblyName}.v1.group_0", executorList[0].Attribute.Group),
            () => Assert.Equal("NestedValue2", executorList[0].TopicName),
            () => Assert.Equal(executorList[2].Attribute.Group, executorList[3].Attribute.Group),
            () => Assert.Equal($"cap.queue.{AssemblyName}.v1.group_1", executorList[2].Attribute.Group),
            () => Assert.Equal("NestedValue4", executorList[2].TopicName));
    }

    [Fact]
    public void CustomServiceSelector_WithGroupTopic_ShouldReturnDescriptorList()
    {
        // Arrange
        IServiceProvider provider = GetProvider(TestData.GetConfigWithTopics);
        IConsumerServiceSelector selector = provider.GetRequiredService<IConsumerServiceSelector>();

        // Act
        IReadOnlyList<ConsumerExecutorDescriptor> executorList = selector.SelectCandidates();
        ConsumerExecutorDescriptor list = selector.SelectBestCandidate("NestedValue2", executorList);

        // Assert
        Assert.Multiple(
            () => Assert.NotNull(list),
            () => Assert.Equal(2, executorList.Count),
            () => Assert.Equal("NestedValue2", executorList[0].TopicName));
    }

    private static ServiceProvider GetProvider(Func<IConfigurationRoot> getConfigFunc)
    {
        IConfigurationRoot configurationRoot = getConfigFunc();
        ServiceCollection services = new();
        IConfigurationSection section = configurationRoot.GetRequiredSection("EventBusOptions");

        services.AddLogging();
        services.AddOptions();
        services.Configure<EventBusOptions>(section);
        services.AddSingleton<IConsumerServiceSelector, CustomConsumerServiceSelector>();
        services.AddTransient<Consumer>();
        services.AddSingleton<IServiceCollection>(services);
        services.AddSingleton<IConfiguration>(configurationRoot);

        return services.BuildServiceProvider();
    }
}