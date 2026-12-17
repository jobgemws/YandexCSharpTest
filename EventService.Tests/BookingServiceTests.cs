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
    public async Task CreateAsync_SetsPendingStatusUniqueIdAndCurrentCreatedAt()
    {
        var service = new BookingService();
        var eventId = Guid.NewGuid();
        var before = DateTime.UtcNow;

        var booking = await service.CreateAsync(eventId);

        var after = DateTime.UtcNow;

        booking.Id.Should().NotBe(Guid.Empty);
        booking.EventId.Should().Be(eventId);
        booking.Status.Should().Be(BookingStatus.Pending);
        booking.ProcessedAt.Should().BeNull();
        booking.CreatedAt.Kind.Should().Be(DateTimeKind.Utc);
        booking.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
    }

    [Fact]
    public async Task CreateAsync_EachBookingGetsUniqueId()
    {
        var service = new BookingService();
        var eventId = Guid.NewGuid();

        var first = await service.CreateAsync(eventId);
        var second = await service.CreateAsync(eventId);

        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public async Task CreateAsync_StoresBooking()
    {
        var service = new BookingService();

        var created = await service.CreateAsync(Guid.NewGuid());
        var stored = await service.GetByIdAsync(created.Id);

        stored.Should().NotBeNull();
        stored!.Id.Should().Be(created.Id);
        stored.EventId.Should().Be(created.EventId);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        var service = new BookingService();

        var found = await service.GetByIdAsync(Guid.NewGuid());

        found.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllCreatedBookings()
    {
        var service = new BookingService();
        var first = await service.CreateAsync(Guid.NewGuid());
        var second = await service.CreateAsync(Guid.NewGuid());

        var all = await service.GetAllAsync();

        all.Should().HaveCount(2);
        all.Select(b => b.Id).Should().Contain(new[] { first.Id, second.Id });
    }
}
