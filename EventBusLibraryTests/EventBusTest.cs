using CommonLibrary;
using DotNetCore.CAP;
using EventBusLibrary;
using NSubstitute;
using Xunit;

namespace EventBusLibraryTests;

public class EventBusTest : BaseTest
{
    private readonly IServiceProvider serviceProviderMock;
    private readonly EventBus eventBus;
    private readonly ICapPublisher capPublisherMock;

    public EventBusTest()
    {
        serviceProviderMock = Substitute.For<IServiceProvider>();
        capPublisherMock = Substitute.For<ICapPublisher>();

        eventBus = new EventBus(serviceProviderMock, capPublisherMock, TimeProvider.System);
    }

    [Fact]
    public async Task Produce_ConsumeEventWithSensitiveData_ThrowsInvalidOperationException()
    {
        // Arrange
        serviceProviderMock.GetService(Arg.Any<Type>())
            .Returns(new RequestMetadata() { UserId = "1" });

        TestData.ConsumeEvent @event = new();

        // Act
        Task Result() => eventBus.Produce(@event, Guid.NewGuid().ToString());

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(Result);
    }

    [Fact]
    public async Task Produce_ProduceEventWithSensitiveData_ShouldNotThrow()
    {
        // Arrange
        serviceProviderMock.GetService(Arg.Any<Type>())
            .Returns(new RequestMetadata() { UserId = "1" });
        TestData.ProduceEvent @event = new() { Id = 1 };

        // Act
        Exception exception = await Record.ExceptionAsync(() => eventBus.Produce(@event, Guid.NewGuid().ToString()));

        // Assert
        Assert.Multiple(
            () => capPublisherMock.Received(1)
                .PublishAsync(
                    Arg.Any<string>(),
                    Arg.Any<object>(),
                    Arg.Any<IDictionary<string, string>>(),
                    Arg.Any<CancellationToken>()),
            () => Assert.Null(exception));
    }

    [Fact]
    public async Task Produce_ProduceEventWithoutSensitiveData_ShouldNotThrow()
    {
        // Arrange
        TestData.ProduceEvent @event = new();

        EventBus eventBus = new(serviceProviderMock, capPublisherMock, TimeProvider.System);

        // Act
        Exception exception = await Record.ExceptionAsync(() => eventBus.Produce(@event, Guid.NewGuid().ToString(), null, TimeSpan.FromSeconds(10)));

        // Assert
        Assert.Multiple(
            () => capPublisherMock.Received(1)
                .PublishDelayAsync(
                    Arg.Any<TimeSpan>(),
                    Arg.Any<string>(),
                    Arg.Any<object>(),
                    Arg.Any<IDictionary<string, string>>(),
                    Arg.Any<CancellationToken>()),
            () => Assert.Null(exception));
    }

    [Fact]
    public async Task Produce_ProduceEventWithIncorrectKey_ThrowsInvalidOperationException()
    {
        // Arrange
        TestData.ProduceEvent @event = new();

        // Act
        Task Result() => eventBus.Produce(@event, "key");

        // Assert
        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(Result);
        Assert.Equal("Key must be a valid Guid", exception.Message);
    }
}