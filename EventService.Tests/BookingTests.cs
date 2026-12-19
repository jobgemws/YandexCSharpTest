using EventsApi.Entities;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты доменной сущности <see cref="Booking"/>
/// </summary>
public class BookingTests
{
    private static readonly DateTime ProcessedAt = new(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CreatePending_SetsPendingStatusUniqueIdAndCurrentCreatedAt()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        // Act
        var booking = Booking.CreatePending(eventId);

        // Assert
        var after = DateTime.UtcNow;

        booking.Id.Should().NotBe(Guid.Empty);
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.ProcessedAt.Should().BeNull();
        booking.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        booking.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public void CreatePending_CalledTwice_ReturnsBookingsWithDifferentIds()
    {
        // Arrange
        var eventId = Guid.NewGuid();

        // Act
        var first = Booking.CreatePending(eventId);
        var second = Booking.CreatePending(eventId);

        // Assert
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public void Confirm_PendingBooking_SetsConfirmedStatusAndProcessedAt()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid());

        // Act
        booking.Confirm(ProcessedAt);

        // Assert
        booking.Status.Should().Be(BookingStatus.Confirmed);
        booking.ProcessedAt.Should().Be(ProcessedAt);
    }

    [Fact]
    public void Reject_PendingBooking_SetsRejectedStatusAndProcessedAt()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid());

        // Act
        booking.Reject(ProcessedAt);

        // Assert
        booking.Status.Should().Be(BookingStatus.Rejected);
        booking.ProcessedAt.Should().Be(ProcessedAt);
    }

    [Fact]
    public void Confirm_AlreadyProcessedBooking_ThrowsInvalidOperationException()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid());
        booking.Confirm(ProcessedAt);

        // Act
        var act = () => booking.Confirm(ProcessedAt);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Reject_AlreadyProcessedBooking_ThrowsInvalidOperationException()
    {
        // Arrange
        var booking = Booking.CreatePending(Guid.NewGuid());
        booking.Reject(ProcessedAt);

        // Act
        var act = () => booking.Reject(ProcessedAt);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }
}
