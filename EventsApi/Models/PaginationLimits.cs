namespace EventsApi.Models;

/// <summary>
/// Границы и значения по умолчанию для пагинации списка событий.
/// <para>
/// Правила общие для HTTP-слоя и сервиса: эндпоинт возвращает <c>400</c> до вызова сервиса,
/// а сервис защитно проверяет параметры сам — на случай прямого вызова в обход HTTP.
/// </para>
/// </summary>
public static class PaginationLimits
{
    /// <summary>
    /// Номер страницы по умолчанию
    /// </summary>
    public const int DefaultPage = 1;

    /// <summary>
    /// Количество элементов на странице по умолчанию
    /// </summary>
    public const int DefaultPageSize = 10;

    /// <summary>
    /// Максимально допустимый размер страницы
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// Проверяет параметры пагинации
    /// </summary>
    /// <param name="page">Номер страницы</param>
    /// <param name="pageSize">Количество элементов на странице</param>
    /// <returns>
    /// Словарь «параметр → список сообщений»; пустой, если параметры корректны
    /// </returns>
    public static Dictionary<string, string[]> Validate(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>();

        if (page < DefaultPage)
        {
            errors["page"] = ["Поле page должно быть не меньше 1!"];
        }

        if (pageSize < 1)
        {
            errors["pageSize"] = ["Поле pageSize должно быть не меньше 1!"];
        }
        else if (pageSize > MaxPageSize)
        {
            errors["pageSize"] = [$"Поле pageSize должно быть не больше {MaxPageSize}!"];
        }

        return errors;
    }
}
