namespace EventsApi.Models;

/// <summary>
/// Результат постраничной выборки
/// </summary>
/// <typeparam name="T">Тип элемента страницы</typeparam>
public sealed class PaginatedResult<T>
{
    /// <summary>
    /// Общее количество записей, удовлетворяющих фильтру, до применения пагинации
    /// </summary>
    /// <example>42</example>
    public int TotalCount { get; init; }

    /// <summary>
    /// Записи текущей страницы
    /// </summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>
    /// Номер текущей страницы (начиная с 1)
    /// </summary>
    /// <example>1</example>
    public int Page { get; init; }

    /// <summary>
    /// Запрошенный размер страницы
    /// </summary>
    /// <example>10</example>
    public int PageSize { get; init; }

    /// <summary>
    /// Количество элементов на текущей странице (на последней странице может быть меньше <see cref="PageSize"/>)
    /// </summary>
    /// <example>10</example>
    public int Count => Items.Count;

    /// <summary>
    /// Проецирует элементы страницы в другой тип, сохраняя метаданные пагинации
    /// </summary>
    /// <typeparam name="TOut">Целевой тип элемента</typeparam>
    /// <param name="selector">Функция преобразования элемента</param>
    /// <returns>Результат пагинации с преобразованными элементами</returns>
    public PaginatedResult<TOut> Map<TOut>(Func<T, TOut> selector) => new()
    {
        TotalCount = TotalCount,
        Items = Items.Select(selector).ToList(),
        Page = Page,
        PageSize = PageSize,
    };
}
