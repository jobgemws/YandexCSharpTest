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

    [Fact]
    public async Task GetPendingBookingsAsync_ReturnsOnlyPendingBookings()
    {
        var service = new BookingService();
        var pending = await service.CreateBookingAsync(Guid.NewGuid());
        var processed = await service.CreateBookingAsync(Guid.NewGuid());
        await service.MarkProcessedAsync(processed.Id, BookingStatus.Confirmed, DateTime.UtcNow);

        var result = await service.GetPendingBookingsAsync();

        result.Select(b => b.Id).Should().Equal(pending.Id);
    }

    [Fact]
    public async Task MarkProcessedAsync_ExistingBooking_UpdatesStatusAndProcessedAt()
    {
        var service = new BookingService();
        var created = await service.CreateBookingAsync(Guid.NewGuid());
        var processedAt = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        var updated = await service.MarkProcessedAsync(created.Id, BookingStatus.Confirmed, processedAt);

        updated.Should().NotBeNull();
        updated!.Status.Should().Be(BookingStatus.Confirmed);
        updated.ProcessedAt.Should().Be(processedAt);

        var stored = await service.GetBookingByIdAsync(created.Id);
        stored!.Status.Should().Be(BookingStatus.Confirmed);
        stored.ProcessedAt.Should().Be(processedAt);
        stored.CreatedAt.Should().Be(created.CreatedAt);
        stored.EventId.Should().Be(created.EventId);
    }

    [Fact]
    public async Task MarkProcessedAsync_UnknownId_ReturnsNull()
    {
        var service = new BookingService();

        var updated = await service.MarkProcessedAsync(Guid.NewGuid(), BookingStatus.Confirmed, DateTime.UtcNow);

        updated.Should().BeNull();
    }
}
