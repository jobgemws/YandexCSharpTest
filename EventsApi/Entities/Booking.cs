namespace EventsApi.Entities;

/// <summary>
/// Доменная модель бронирования
/// </summary>
public class Booking
{
    /// <summary>
    /// Уникальный идентификатор брони
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public required Guid Id { get; set; }

    /// <summary>
    /// Идентификатор события, к которому относится бронь
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public required Guid EventId { get; set; }

    /// <summary>
    /// Текущий статус брони
    /// </summary>
    /// <example>Pending</example>
    public required BookingStatus Status { get; set; }

    /// <summary>
    /// Дата и время создания брони (в UTC)
    /// </summary>
    /// <example>2026-11-17T11:00:00Z</example>
    public required DateTime CreatedAt { get; set; }

    /// <summary>
    /// Дата и время обработки брони (в UTC, необязательное)
    /// </summary>
    /// <example>2026-11-17T11:05:00Z</example>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// Создаёт новую бронь в статусе <see cref="BookingStatus.Pending"/>
    /// с уникальным идентификатором и текущим временем создания (UTC)
    /// </summary>
    /// <param name="eventId">Идентификатор бронируемого события</param>
    /// <returns>Новая бронь в статусе <see cref="BookingStatus.Pending"/></returns>
    public static Booking CreatePending(Guid eventId) => new()
    {
        Id = Guid.NewGuid(),
        EventId = eventId,
        Status = BookingStatus.Pending,
        CreatedAt = DateTime.UtcNow,
        ProcessedAt = null,
    };

    /// <summary>
    /// Подтверждает бронь и фиксирует время обработки (UTC)
    /// </summary>
    /// <param name="processedAt">Дата и время обработки</param>
    /// <exception cref="InvalidOperationException">Бронь уже обработана</exception>
    public void Confirm(DateTime processedAt) => Complete(BookingStatus.Confirmed, processedAt);

    /// <summary>
    /// Отклоняет бронь и фиксирует время обработки (UTC)
    /// </summary>
    /// <param name="processedAt">Дата и время обработки</param>
    /// <exception cref="InvalidOperationException">Бронь уже обработана</exception>
    public void Reject(DateTime processedAt) => Complete(BookingStatus.Rejected, processedAt);

    /// <summary>
    /// Создаёт копию брони для атомарного обновления в хранилище
    /// </summary>
    /// <returns>Копия брони</returns>
    public Booking Clone() => new()
    {
        Id = Id,
        EventId = EventId,
        Status = Status,
        CreatedAt = CreatedAt,
        ProcessedAt = ProcessedAt,
    };

    /// <summary>
    /// Переводит бронь в конечный статус и фиксирует время обработки
    /// </summary>
    /// <param name="status">Новый статус (<see cref="BookingStatus.Confirmed"/> или <see cref="BookingStatus.Rejected"/>)</param>
    /// <param name="processedAt">Дата и время обработки</param>
    private void Complete(BookingStatus status, DateTime processedAt)
    {
        if (Status != BookingStatus.Pending)
        {
            throw new InvalidOperationException(
                $"Бронь {Id} уже обработана (текущий статус: {Status})!");
        }

        Status = status;
        ProcessedAt = processedAt;
    }
}
