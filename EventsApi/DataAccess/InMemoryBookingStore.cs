using System.Collections.Concurrent;
using EventsApi.Entities;

namespace EventsApi.DataAccess;

/// <summary>
/// Хранилище бронирований в памяти
/// </summary>
public class InMemoryBookingStore : IBookingStore
{
    private readonly ConcurrentDictionary<Guid, Booking> _bookings = new();

    /// <summary>
    /// Добавляет бронь в хранилище
    /// </summary>
    /// <param name="booking">Бронь для добавления</param>
    /// <exception cref="ArgumentException">Бронь с таким идентификатором уже существует</exception>
    public void Add(Booking booking)
    {
        if (!_bookings.TryAdd(booking.Id, booking))
        {
            throw new ArgumentException($"Бронь с идентификатором {booking.Id} уже существует!", nameof(booking));
        }
    }

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор брони</param>
    /// <returns>Бронь либо <see langword="null"/>, если она не найдена</returns>
    public Booking? GetById(Guid id)
    {
        _bookings.TryGetValue(id, out var booking);
        return booking;
    }

    /// <summary>
    /// Возвращает все брони в статусе <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <returns>Список необработанных броней</returns>
    public IReadOnlyList<Booking> GetPending() => _bookings.Values
        .Where(b => b.Status == BookingStatus.Pending)
        .ToList();

    /// <summary>
    /// Атомарно обновляет бронь: находит текущую запись и заменяет её результатом делегата.
    /// Если запись успели изменить между чтением и записью, обновление повторяется
    /// с актуальным состоянием
    /// </summary>
    /// <param name="id">Идентификатор брони</param>
    /// <param name="update">Функция, возвращающая новую версию брони</param>
    /// <returns>Обновлённая бронь либо <see langword="null"/>, если она не найдена</returns>
    public Booking? Update(Guid id, Func<Booking, Booking> update)
    {
        while (true)
        {
            if (!_bookings.TryGetValue(id, out var existing))
            {
                return null;
            }

            var updated = update(existing);

            if (_bookings.TryUpdate(id, updated, existing))
            {
                return updated;
            }
        }
    }
}
