using EventsApi.Extensions;

namespace EventsApi.Dto;

/// <summary>
/// Единая проверка query-параметров <c>GET /events</c>: фильтрации и пагинации.
/// <para>
/// Правила общие для HTTP-слоя и сервиса: эндпоинт возвращает <c>400</c> до вызова сервиса,
/// а сервис защитно проверяет параметры сам — на случай прямого вызова в обход HTTP.
/// </para>
/// </summary>
public static class EventQueryValidator
{
    /// <summary>
    /// Проверяет параметры фильтрации и пагинации
    /// </summary>
    /// <param name="filter">Параметры фильтрации (могут отсутствовать)</param>
    /// <param name="page">Номер страницы</param>
    /// <param name="pageSize">Количество элементов на странице</param>
    /// <returns>
    /// Словарь «параметр → список сообщений»; пустой, если параметры корректны
    /// </returns>
    public static Dictionary<string, string[]> Validate(
        EventFilter? filter,
        int page,
        int pageSize)
    {
        var errors = PaginationLimits.Validate(page, pageSize);

        // Диапазон дат должен быть задан в прямом порядке: from раньше to
        if (filter is { From: { } from, To: { } to } && from.ToUtc() > to.ToUtc())
        {
            errors["from"] = ["Поле from должно быть не позже поля to!"];
        }

        return errors;
    }
}
