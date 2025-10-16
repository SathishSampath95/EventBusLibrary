using System.Text.Json;
using CommonLibrary;
using DotNetCore.CAP;
using EventBusLibrary;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace EventBusLibraryTests;

public class ConsumerTest : BaseTest
{
    private readonly IMediator mockMediator;
    private readonly IServiceProvider mockServiceProvider;
    private readonly Consumer consumer;

    public ConsumerTest()
    {
        mockMediator = Substitute.For<IMediator>();
        mockServiceProvider = Substitute.For<IServiceProvider>();
        mockServiceProvider
            .GetService(typeof(IMediator))
            .Returns(mockMediator);
        mockServiceProvider
            .GetService(typeof(RequestMetadata))
            .Returns(new RequestMetadata());

        IServiceScope serviceScope = Substitute.For<IServiceScope>();
        serviceScope.ServiceProvider.Returns(mockServiceProvider);

        IServiceScopeFactory serviceScopeFactory = Substitute.For<IServiceScopeFactory>();
        serviceScopeFactory
            .CreateScope()
            .Returns(serviceScope);

        mockServiceProvider
            .GetService(typeof(IServiceScopeFactory))
            .Returns(serviceScopeFactory);

        consumer = new Consumer(mockServiceProvider);

        EventBus.SetEventsMetadata();
    }

    [Fact]
    public async Task Consume_WithoutEventType_ShouldExit()
    {
        // Arrange
        CapHeader capHeader = new(new Dictionary<string, string>());

        // Act
        Exception exception = await Record.ExceptionAsync(() => consumer.Consume(default, capHeader, CancellationToken.None));

        // Assert
        Assert.Multiple(
            () => mockMediator.DidNotReceive().Send(Arg.Any<object>(), Arg.Any<CancellationToken>()),
            () => Assert.Null(exception));
    }

    [Fact]
    public async Task Consume_WithEventType_ShouldNotThrow()
    {
        // Arrange
        CapHeader capHeader = new(new Dictionary<string, string>
        {
            { "event-type", "test-event" },
            { "trace-id", "0012sdd" },
            { "tenant-id", "tbc_uz" },
            { "user-id", "12412asdfaf" },
            { "customer-id", "adad1231231" },
            { "core-banking-customer-id", "asgw5t23we" },
            { "banking-platform-customer-id", "afwrty23rq" },
            { "banking-platform-customer-key", "Sfq4513sdfv" },
            { "business-customer-id", "fgfdasdas" }
        });
        TestData.ConsumeEvent @event = new() { Id = 1 };

        // Act
        Exception exception = await Record.ExceptionAsync(() => consumer.Consume(JsonSerializer.SerializeToElement(@event), capHeader, CancellationToken.None));

        // Assert
        string json = JsonSerializer.Serialize(@event);
        Assert.Multiple(
            () => mockMediator.Received(1)
                .Send(
                    Arg.Is<TestData.ConsumeEvent>(x => x.Id == 1 && x._eventBody == json && x._eventHeaders.SequenceEqual(capHeader)),
                    Arg.Any<CancellationToken>()),
            () => Assert.Null(exception));
    }

    [Fact]
    public async Task Consume_WithMediatorSendError_ShouldThrowException()
    {
        // Arrange
        CapHeader capHeader = new(new Dictionary<string, string>() { { "event-type", "test-event" } });
        TestData.ConsumeEvent @event = new() { Id = 1 };
        mockMediator.Send(Arg.Any<TestData.ConsumeEvent>(), Arg.Any<CancellationToken>()).Throws(new Exception());

        // Act
        Exception exception = await Record.ExceptionAsync(() => consumer.Consume(JsonSerializer.SerializeToElement(@event), capHeader, CancellationToken.None));

        // Assert
        Assert.NotNull(exception);
    }
}