using System.Collections.Concurrent;
using EventsApi.Models;

namespace EventsApi.Services;

/// <summary>
/// Реализация сервиса бронирований с хранением в памяти
/// </summary>
public class BookingService : IBookingService
{
    private readonly ConcurrentDictionary<Guid, Booking> _bookings = new();

    /// <summary>
    /// Создаёт новую бронь для события. Идентификатор генерируется сервисом,
    /// статус устанавливается в <see cref="BookingStatus.Pending"/>,
    /// время создания — текущее время в UTC
    /// </summary>
    /// <param name="eventId">Идентификатор события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Созданная бронь</returns>
    public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            ProcessedAt = null,
        };

        _bookings[booking.Id] = booking;

        return Task.FromResult(booking);
    }

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="bookingId">Идентификатор брони</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Бронь либо <see langword="null"/>, если она не найдена</returns>
    public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _bookings.TryGetValue(bookingId, out var booking);
        return Task.FromResult(booking);
    }
}
