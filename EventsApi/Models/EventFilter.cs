using Microsoft.AspNetCore.Mvc;

namespace EventsApi.Models;

/// <summary>
/// Параметры фильтрации списка событий. Все параметры опциональны и применяются совместно (логическое И)
/// </summary>
public sealed class EventFilter
{
    /// <summary>
    /// Поиск по названию: регистронезависимое частичное совпадение
    /// </summary>
    /// <example>дейлик</example>
    [FromQuery(Name = "title")]
    public string? Title { get; init; }

    /// <summary>
    /// Нижняя граница по времени начала: возвращаются события, которые начинаются
    /// не раньше указанной даты (включительно)
    /// </summary>
    /// <example>2026-11-17T00:00:00Z</example>
    [FromQuery(Name = "from")]
    public DateTime? From { get; init; }

    /// <summary>
    /// Верхняя граница по времени окончания: возвращаются события, которые заканчиваются
    /// не позже указанной даты (включительно)
    /// </summary>
    /// <example>2026-11-18T00:00:00Z</example>
    [FromQuery(Name = "to")]
    public DateTime? To { get; init; }
}
