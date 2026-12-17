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

    /// <summary>
    /// Возвращает все брони со статусом <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список необработанных броней</returns>
    public Task<IReadOnlyList<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Booking> pending = _bookings.Values
            .Where(b => b.Status == BookingStatus.Pending)
            .ToList();

        return Task.FromResult(pending);
    }

    /// <summary>
    /// Переводит бронь в указанный статус и заполняет время обработки
    /// </summary>
    /// <param name="bookingId">Идентификатор брони</param>
    /// <param name="status">Новый статус брони</param>
    /// <param name="processedAt">Дата и время обработки (в UTC)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Обновлённая бронь либо <see langword="null"/>, если она не найдена</returns>
    public Task<Booking?> MarkProcessedAsync(
        Guid bookingId,
        BookingStatus status,
        DateTime processedAt,
        CancellationToken cancellationToken = default)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_bookings.TryGetValue(bookingId, out var existing))
            {
                return Task.FromResult<Booking?>(null);
            }

            var updated = new Booking
            {
                Id = existing.Id,
                EventId = existing.EventId,
                Status = status,
                CreatedAt = existing.CreatedAt,
                ProcessedAt = processedAt,
            };

            // TryUpdate сравнивает текущее значение со ссылкой existing: если запись
            // заменили между TryGetValue и TryUpdate, повторим попытку с актуальным состоянием
            if (_bookings.TryUpdate(bookingId, updated, existing))
            {
                return Task.FromResult<Booking?>(updated);
            }
        }
    }
}
