using EventsApi.Models;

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
    Task<Booking> CreateAsync(Guid eventId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор брони</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Бронь либо <see langword="null"/>, если она не найдена</returns>
    Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Возвращает все брони
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список всех броней</returns>
    Task<IReadOnlyList<Booking>> GetAllAsync(CancellationToken cancellationToken = default);
}
