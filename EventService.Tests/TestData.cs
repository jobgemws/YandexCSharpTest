using EventsApi.Models;

namespace EventsApi.Tests;

/// <summary>
/// Фабрика тестовых данных
/// </summary>
internal static class TestData
{
    /// <summary>
    /// Дата начала события по умолчанию (UTC)
    /// </summary>
    public static readonly DateTime DefaultStart = new(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Создаёт корректный DTO события. Любое поле можно переопределить
    /// </summary>
    public static EventDto CreateDto(
        string? title = "Ежедневный дейлик",
        string? description = "Обсуждение текущих задач",
        DateTime? startAt = null,
        DateTime? endAt = null)
    {
        var start = startAt ?? DefaultStart;

        return new EventDto
        {
            Title = title,
            Description = description,
            StartAt = start,
            EndAt = endAt ?? start.AddHours(1),
        };
    }
}
