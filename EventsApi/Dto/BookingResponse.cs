using EventsApi.Entities;

using System.Text.Json.Serialization;

namespace EventsApi.Dto;

/// <summary>
/// Модель брони, возвращаемая в ответах API
/// </summary>
public class BookingResponse
{
    /// <summary>
    /// Уникальный идентификатор брони
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор события, к которому относится бронь
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    public Guid EventId { get; set; }

    /// <summary>
    /// Текущий статус брони
    /// </summary>
    /// <example>Pending</example>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public BookingStatus Status { get; set; }

    /// <summary>
    /// Дата и время создания брони (в UTC)
    /// </summary>
    /// <example>2026-11-17T11:00:00Z</example>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Дата и время обработки брони (в UTC, необязательное)
    /// </summary>
    /// <example>2026-11-17T11:05:00Z</example>
    public DateTime? ProcessedAt { get; set; }

    /// <summary>
    /// Создаёт модель ответа из доменной модели брони
    /// </summary>
    /// <param name="booking">Доменная модель брони</param>
    public static BookingResponse FromBooking(Booking booking) => new()
    {
        Id = booking.Id,
        EventId = booking.EventId,
        Status = booking.Status,
        CreatedAt = booking.CreatedAt,
        ProcessedAt = booking.ProcessedAt,
    };
}
