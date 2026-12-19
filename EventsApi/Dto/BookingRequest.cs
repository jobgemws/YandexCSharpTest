using System.ComponentModel.DataAnnotations;

namespace EventsApi.Dto;

/// <summary>
/// Входная модель запроса на создание бронирования
/// </summary>
public class BookingRequest
{
    /// <summary>
    /// Идентификатор события, для которого создаётся бронь
    /// </summary>
    /// <example>3fa85f64-5717-4562-b3fc-2c963f66afa6</example>
    [Required(ErrorMessage = "Поле EventId обязательно для заполнения!")]
    public Guid? EventId { get; set; }
}
