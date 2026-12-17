namespace EventsApi.Models;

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
}
