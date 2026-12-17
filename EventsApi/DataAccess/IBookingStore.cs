using EventsApi.Entities;

namespace EventsApi.DataAccess;

/// <summary>
/// Контракт хранилища бронирований
/// </summary>
public interface IBookingStore
{
    /// <summary>
    /// Добавляет бронь в хранилище
    /// </summary>
    /// <param name="booking">Бронь для добавления</param>
    void Add(Booking booking);

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор брони</param>
    /// <returns>Бронь либо <see langword="null"/>, если она не найдена</returns>
    Booking? GetById(Guid id);

    /// <summary>
    /// Возвращает все брони в статусе <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <returns>Список необработанных броней</returns>
    IReadOnlyList<Booking> GetPending();

    /// <summary>
    /// Атомарно обновляет бронь: находит текущую запись и заменяет её результатом делегата
    /// </summary>
    /// <param name="id">Идентификатор брони</param>
    /// <param name="update">Функция, возвращающая новую версию брони</param>
    /// <returns>Обновлённая бронь либо <see langword="null"/>, если она не найдена</returns>
    Booking? Update(Guid id, Func<Booking, Booking> update);
}
