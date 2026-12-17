using EventsApi.Models;
using EventsApi.Services;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты работы <see cref="BookingService"/>
/// </summary>
public class BookingServiceTests
{
    [Fact]
    public async Task CreateBookingAsync_SetsPendingStatusUniqueIdAndCurrentCreatedAt()
    {
        var service = new BookingService();
        var eventId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var booking = await service.CreateBookingAsync(eventId);

        var after = DateTime.UtcNow;

        booking.Id.Should().NotBe(Guid.Empty);
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.ProcessedAt.Should().BeNull();
        booking.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        booking.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task CreateBookingAsync_EachBookingGetsUniqueId()
    {
        var service = new BookingService();
        var eventId = Guid.NewGuid();

        var first = await service.CreateBookingAsync(eventId);
        var second = await service.CreateBookingAsync(eventId);

        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task CreateBookingAsync_StoresBooking()
    {
        var service = new BookingService();

        var created = await service.CreateBookingAsync(Guid.NewGuid());
        var stored = await service.GetBookingByIdAsync(created.Id);

        stored.Should().NotBeNull();
        stored!.Id.Should().Be(created.Id);
        stored.EventId.Should().Be(created.EventId);
    }

    [Fact]
    public async Task GetBookingByIdAsync_UnknownId_ReturnsNull()
    {
        var service = new BookingService();

        var found = await service.GetBookingByIdAsync(Guid.NewGuid());

        found.Should().BeNull();
    }
}
