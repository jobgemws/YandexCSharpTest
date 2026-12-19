using EventsApi.Entities;
using EventsApi.DataAccess;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты хранилища бронирований <see cref="InMemoryBookingStore"/>
/// </summary>
public class InMemoryBookingStoreTests
{
    private static readonly DateTime ProcessedAt = new(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Add_StoresBookingAndGetByIdReturnsIt()
    {
        // Arrange
        var store = new InMemoryBookingStore();
        var booking = Booking.CreatePending(Guid.NewGuid());

        // Act
        store.Add(booking);

        // Assert
        var found = store.GetById(booking.Id);
        found.Should().BeSameAs(booking);
    }

    [Fact]
    public void Add_DuplicateId_ThrowsArgumentException()
    {
        // Arrange
        var store = new InMemoryBookingStore();
        var booking = Booking.CreatePending(Guid.NewGuid());
        store.Add(booking);

        // Act
        var act = () => store.Add(booking.Clone());

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GetById_UnknownId_ReturnsNull()
    {
        // Arrange
        var store = new InMemoryBookingStore();

        // Act
        var found = store.GetById(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public void GetPending_ReturnsOnlyPendingBookings()
    {
        // Arrange
        var store = new InMemoryBookingStore();
        var pending = Booking.CreatePending(Guid.NewGuid());
        var confirmed = Booking.CreatePending(Guid.NewGuid());
        confirmed.Confirm(ProcessedAt);
        var rejected = Booking.CreatePending(Guid.NewGuid());
        rejected.Reject(ProcessedAt);

        store.Add(pending);
        store.Add(confirmed);
        store.Add(rejected);

        // Act
        var result = store.GetPending();

        // Assert
        result.Select(b => b.Id).Should().Equal(pending.Id);
    }

    [Fact]
    public void Update_ExistingBooking_ReplacesItAndReturnsUpdated()
    {
        // Arrange
        var store = new InMemoryBookingStore();
        var booking = Booking.CreatePending(Guid.NewGuid());
        store.Add(booking);

        // Act
        var updated = store.Update(booking.Id, existing =>
        {
            var copy = existing.Clone();
            copy.Confirm(ProcessedAt);
            return copy;
        });

        // Assert
        updated.Should().NotBeNull();
        updated!.Status.Should().Be(BookingStatus.Confirmed);
        updated.ProcessedAt.Should().Be(ProcessedAt);

        var stored = store.GetById(booking.Id);
        stored.Should().BeSameAs(updated);
    }

    [Fact]
    public void Update_UnknownId_ReturnsNull()
    {
        // Arrange
        var store = new InMemoryBookingStore();

        // Act
        var updated = store.Update(Guid.NewGuid(), existing => existing);

        // Assert
        updated.Should().BeNull();
    }
}
