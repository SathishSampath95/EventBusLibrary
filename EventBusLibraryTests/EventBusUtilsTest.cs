using DotNetCore.CAP;
using DotNetCore.CAP.Internal;
using EventBusLibrary;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace EventBusLibraryTests;

public class EventBusUtilsTest : BaseTest
{
    [Fact]
    public void AddEventBus_NoEventBusOptionInConfig_ThrowsException()
    {
        // Arrange
        Dictionary<string, string> myConfiguration = new();

        IConfigurationRoot configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(myConfiguration)
            .Build();
        ServiceCollection services = new();

        // Act & Assert
        InvalidOperationException exception = null;

        Assert.Multiple(
            () => { exception = Assert.Throws<InvalidOperationException>(() => services.AddEventBus(configuration, typeof(TestDbContext), null)); },
            () => Assert.Equal($"Section '{nameof(EventBusOptions)}' not found in configuration.", exception.Message));
    }

    [Fact]
    public void AddEventBus_CheckCapOption_NotNull()
    {
        // Arrange
        IConfigurationRoot configuration = TestData.GetConfigWithTopics();
        ServiceCollection services = new();

        // Act
        services.AddEventBus(configuration, typeof(TestDbContext), null);

        // Assert
        ServiceProvider builder = services.BuildServiceProvider();
        IOptions<CapOptions> capOptions = builder.GetService<IOptions<CapOptions>>();

        Assert.Multiple(
            () => Assert.NotNull(capOptions),
            () => Assert.NotNull(capOptions?.Value));
    }

    [Fact]
    public void AddEventBus_CheckRegisterService_NoException()
    {
        // Arrange
        IConfigurationRoot configuration = TestData.GetConfigWithTopics();
        ServiceCollection services = new();

        // Act
        services.AddEventBus(configuration, typeof(TestDbContext), null);

        // Assert
        Assert.Multiple(
            () => Assert.Contains(services, service =>
                service.ServiceType == typeof(IConsumerServiceSelector) &&
                service.Lifetime == ServiceLifetime.Singleton),
            () => Assert.Single(services, service =>
                service.ServiceType == typeof(IEventBus) &&
                service.Lifetime == ServiceLifetime.Scoped),
            () => Assert.Single(services, service =>
                service.ServiceType == typeof(Consumer) &&
                service.Lifetime == ServiceLifetime.Transient));
    }

    [Fact]
    public async Task AddEventBus_MissingRequiredFieldInEventBusOptions_ThrowsException()
    {
        // Arrange
        IHostBuilder hostBuilder = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .ConfigureAppConfiguration(c => c.AddInMemoryCollection(TestData.GetConfigWithoutAddresses()))
                    .UseTestServer()
                    .ConfigureServices((webHostBuilderContext, services) => { services.AddEventBus(webHostBuilderContext.Configuration, typeof(TestDbContext), null); })
                    .Configure(_ => { });
            });

        // Act & Assert
        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(async () => await hostBuilder.StartAsync());
        Assert.Contains("'Addresses'", exception.Message);
    }

    [Fact]
    public async Task AddEventBus_InvalidAddressInEventBusOptionConfig_ThrowsException()
    {
        // Arrange
        IHostBuilder hostBuilder = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .ConfigureAppConfiguration(c => c.AddInMemoryCollection(TestData.GetConfigWithInvalidAddress()))
                    .UseTestServer()
                    .ConfigureServices((webHostBuilderContext, services) => { services.AddEventBus(webHostBuilderContext.Configuration, typeof(TestDbContext), null); })
                    .Configure(_ => { });
            });

        // Act & Assert
        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(async () => await hostBuilder.StartAsync());
        Assert.Contains($"Addresses is invalid in {nameof(EventBusOptions)}", exception.Message);
    }

    [Fact]
    public void AddEventBus_DbContextTypeIsNull_ThrowsException()
    {
        // Arrange
        IConfigurationRoot configuration = TestData.GetConfigWithTopics();
        ServiceCollection services = new();

        // Act & Assert
        Assert.Throws<Exception>(() => services.AddEventBus(configuration, null, null));
    }

    [Fact]
    public async Task AddEventBus_TopicAndGroupTopicsInEventBusOptionConfig_ThrowsException()
    {
        // Arrange
        IHostBuilder hostBuilder = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .ConfigureAppConfiguration(c => c.AddInMemoryCollection(TestData.GetConfigWithTopicsAndGroupTopics()))
                    .UseTestServer()
                    .ConfigureServices((webHostBuilderContext, services) => { services.AddEventBus(webHostBuilderContext.Configuration, typeof(TestDbContext), null); })
                    .Configure(_ => { });
            });

        // Act & Assert
        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(async () => await hostBuilder.StartAsync());
        Assert.Contains($"Use either Group topics or topics in {nameof(EventBusOptions)}", exception.Message);
    }

    [Fact]
    public async Task AddEventBus_DuplicatedTopicInEventBusOptionConfig_ThrowsException()
    {
        // Arrange
        IHostBuilder hostBuilder = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .ConfigureAppConfiguration(c => c.AddInMemoryCollection(TestData.GetConfigWithDuplicatedTopics()))
                    .UseTestServer()
                    .ConfigureServices((webHostBuilderContext, services) => { services.AddEventBus(webHostBuilderContext.Configuration, typeof(TestDbContext), null); })
                    .Configure(_ => { });
            });

        // Act & Assert
        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(async () => await hostBuilder.StartAsync());
        Assert.Contains($"Duplicated topics in {nameof(EventBusOptions)}", exception.Message);
    }

    [Fact]
    public async Task AddEventBus_DuplicatedGroupTopicInEventBusOptionConfig_ThrowsException()
    {
        // Arrange
        IHostBuilder hostBuilder = new HostBuilder()
            .ConfigureWebHost(webBuilder =>
            {
                webBuilder
                    .ConfigureAppConfiguration(c => c.AddInMemoryCollection(TestData.GetConfigWithDuplicatedTopicsInGroups()))
                    .UseTestServer()
                    .ConfigureServices((webHostBuilderContext, services) => { services.AddEventBus(webHostBuilderContext.Configuration, typeof(TestDbContext), null); })
                    .Configure(_ => { });
            });

        // Act & Assert
        OptionsValidationException exception = await Assert.ThrowsAsync<OptionsValidationException>(async () => await hostBuilder.StartAsync());
        Assert.Contains($"Duplicated topics in {nameof(EventBusOptions)}", exception.Message);
    }

}