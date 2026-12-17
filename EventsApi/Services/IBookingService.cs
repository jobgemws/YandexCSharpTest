using EventsApi.Entities;

namespace EventsApi.Services;

/// <summary>
/// Контракт сервиса для работы с бронированиями
/// </summary>
public interface IBookingService
{
    /// <summary>
    /// Создаёт новую бронь для события. Идентификатор и время создания присваиваются сервисом,
    /// статус устанавливается в <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <param name="eventId">Идентификатор события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Созданная бронь</returns>
    /// <exception cref="Exceptions.NotFoundException">Событие с указанным идентификатором не найдено</exception>
    Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="bookingId">Идентификатор брони</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Бронь либо <see langword="null"/>, если она не найдена</returns>
    Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает все брони со статусом <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список необработанных броней</returns>
    Task<IReadOnlyList<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Переводит бронь в указанный статус и заполняет время обработки
    /// </summary>
    /// <param name="bookingId">Идентификатор брони</param>
    /// <param name="status">Новый статус брони</param>
    /// <param name="processedAt">Дата и время обработки (в UTC)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Обновлённая бронь либо <see langword="null"/>, если она не найдена</returns>
    Task<Booking?> MarkProcessedAsync(
        Guid bookingId,
        BookingStatus status,
        DateTime processedAt,
        CancellationToken cancellationToken = default);
}
