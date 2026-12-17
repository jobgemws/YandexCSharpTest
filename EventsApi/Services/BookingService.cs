using EventsApi.DataAccess;
using EventsApi.Entities;
using EventsApi.Exceptions;

namespace EventsApi.Services;

/// <summary>
/// Реализация сервиса бронирований с хранением в памяти
/// </summary>
public class BookingService : IBookingService
{
    private readonly IBookingStore _store;
    private readonly IEventService _eventService;

    /// <summary>
    /// Создаёт сервис бронирований
    /// </summary>
    /// <param name="store">Хранилище бронирований</param>
    /// <param name="eventService">Сервис событий (проверка существования события при бронировании)</param>
    public BookingService(IBookingStore store, IEventService eventService)
    {
        _store = store;
        _eventService = eventService;
    }

    /// <summary>
    /// Создаёт новую бронь для события. Идентификатор генерируется сервисом,
    /// статус устанавливается в <see cref="BookingStatus.Pending"/>,
    /// время создания — текущее время в UTC
    /// </summary>
    /// <param name="eventId">Идентификатор события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Созданная бронь</returns>
    /// <exception cref="NotFoundException">Событие с указанным идентификатором не найдено</exception>
    public async Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (await _eventService.GetByIdAsync(eventId, cancellationToken) is null)
        {
            throw new NotFoundException($"Событие с идентификатором {eventId} не найдено!");
        }

        var booking = Booking.CreatePending(eventId);
        _store.Add(booking);

        return booking;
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

        return Task.FromResult(_store.GetById(bookingId));
    }

    /// <summary>
    /// Возвращает все брони со статусом <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список необработанных броней</returns>
    public Task<IReadOnlyList<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_store.GetPending());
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
        cancellationToken.ThrowIfCancellationRequested();

        var updated = _store.Update(bookingId, existing =>
        {
            var copy = existing.Clone();

            switch (status)
            {
                case BookingStatus.Confirmed:
                    copy.Confirm(processedAt);
                    break;
                case BookingStatus.Rejected:
                    copy.Reject(processedAt);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(status),
                        status,
                        "Обработать бронь можно только в статус Confirmed или Rejected!");
            }

            return copy;
        });

        return Task.FromResult(updated);
    }
}
