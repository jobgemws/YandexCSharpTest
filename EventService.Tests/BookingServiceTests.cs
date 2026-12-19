using EventsApi.DataAccess;
using EventsApi.Entities;
using EventsApi.Exceptions;
using EventsApi.Services;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты работы <see cref="BookingService"/>
/// </summary>
public class BookingServiceTests
{
    /// <summary>
    /// Создаёт сервис бронирований на основе реального сервиса событий и хранилища в памяти
    /// </summary>
    private static BookingService CreateService(out EventService eventService)
    {
        eventService = new EventService();
        return new BookingService(new InMemoryBookingStore(), eventService);
    }

    /// <summary>
    /// Создаёт событие и возвращает его идентификатор
    /// </summary>
    private static async Task<Guid> CreateEventAsync(EventService eventService)
    {
        var created = await eventService.CreateAsync(TestData.CreateDto());
        return created.Id;
    }

    // ---------- Успешные сценарии ----------

    [Fact]
    public async Task CreateBookingAsync_ExistingEvent_ReturnsPendingBooking()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        var before = DateTime.UtcNow;

        // Act
        var booking = await service.CreateBookingAsync(eventId);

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
    public async Task CreateBookingAsync_MultipleBookingsForSameEvent_AllHaveUniqueIds()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);

        // Act
        var bookings = new List<Booking>();

        for (var i = 0; i < 5; i++)
        {
            bookings.Add(await service.CreateBookingAsync(eventId));
        }

        // Assert
        bookings.Select(b => b.Id).Should().OnlyHaveUniqueItems();
        bookings.Should().OnlyContain(b => b.EventId == eventId);
        bookings.Should().OnlyContain(b => b.Status == BookingStatus.Pending);
    }

    [Fact]
    public async Task GetBookingByIdAsync_ExistingBooking_ReturnsCorrectInfo()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        var created = await service.CreateBookingAsync(eventId);

        // Act
        var found = await service.GetBookingByIdAsync(created.Id);

        // Assert
        found.Should().NotBeNull();
        found!.Id.Should().Be(created.Id);
        found.EventId.Should().Be(eventId);
        found.Status.Should().Be(BookingStatus.Pending);
        found.CreatedAt.Should().Be(created.CreatedAt);
        found.ProcessedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Rejected)]
    public async Task GetBookingByIdAsync_AfterStatusChange_ReflectsUpdatedStatus(BookingStatus newStatus)
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        var created = await service.CreateBookingAsync(eventId);
        var processedAt = new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var updated = await service.MarkProcessedAsync(created.Id, newStatus, processedAt);
        var found = await service.GetBookingByIdAsync(created.Id);

        // Assert
        updated.Should().NotBeNull();
        found.Should().NotBeNull();
        found!.Status.Should().Be(newStatus);
        found.ProcessedAt.Should().Be(processedAt);
        found.CreatedAt.Should().Be(created.CreatedAt);
        found.EventId.Should().Be(created.EventId);
    }

    [Fact]
    public async Task GetPendingBookingsAsync_ReturnsOnlyPendingBookings()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        var pending = await service.CreateBookingAsync(eventId);
        var processed = await service.CreateBookingAsync(eventId);
        await service.MarkProcessedAsync(processed.Id, BookingStatus.Confirmed, DateTime.UtcNow);

        // Act
        var result = await service.GetPendingBookingsAsync();

        // Assert
        result.Select(b => b.Id).Should().Equal(pending.Id);
    }

    // ---------- Неуспешные сценарии ----------

    [Fact]
    public async Task CreateBookingAsync_UnknownEvent_ThrowsNotFoundException()
    {
        // Arrange
        var service = CreateService(out _);
        var eventId = Guid.NewGuid();

        // Act
        var act = () => service.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{eventId}*");
    }

    [Fact]
    public async Task CreateBookingAsync_DeletedEvent_ThrowsNotFoundException()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        (await eventService.DeleteAsync(eventId)).Should().BeTrue();

        // Act
        var act = () => service.CreateBookingAsync(eventId);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>()
            .WithMessage($"*{eventId}*");
    }

    [Fact]
    public async Task GetPendingBookingsAsync_AfterEventDeleted_KeepsExistingPendingBooking()
    {
        // Arrange
        var service = CreateService(out var eventService);
        var eventId = await CreateEventAsync(eventService);
        var booking = await service.CreateBookingAsync(eventId);
        (await eventService.DeleteAsync(eventId)).Should().BeTrue();

        // Act
        var pending = await service.GetPendingBookingsAsync();
        var found = await service.GetBookingByIdAsync(booking.Id);

        // Assert
        pending.Select(b => b.Id).Should().Equal(booking.Id);
        found.Should().NotBeNull();
        found!.Status.Should().Be(BookingStatus.Pending);
    }

    [Fact]
    public async Task GetBookingByIdAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var found = await service.GetBookingByIdAsync(Guid.NewGuid());

        // Assert
        found.Should().BeNull();
    }

    [Fact]
    public async Task MarkProcessedAsync_UnknownId_ReturnsNull()
    {
        // Arrange
        var service = CreateService(out _);

        // Act
        var updated = await service.MarkProcessedAsync(Guid.NewGuid(), BookingStatus.Confirmed, DateTime.UtcNow);

        // Assert
        updated.Should().BeNull();
    }
}
