namespace EventsApi.Exceptions;

/// <summary>
/// Исключение, сигнализирующее, что входные данные не прошли валидацию.
/// <para>
/// Хранит ошибки по полям, чтобы глобальный middleware мог вернуть их в поле
/// <c>errors</c> ответа Problem Details в том же виде, что и фильтр валидации
/// и проверка параметров пагинации. Сообщение исключения — объединённый текст
/// всех ошибок, он попадает в лог.
/// </para>
/// </summary>
public sealed class ValidationException : System.ComponentModel.DataAnnotations.ValidationException
{
    /// <summary>
    /// Создаёт исключение с ошибками валидации по полям
    /// </summary>
    /// <param name="errors">Словарь «поле → список сообщений об ошибках»</param>
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(BuildMessage(errors))
    {
        Errors = new Dictionary<string, string[]>(errors);
    }

    /// <summary>
    /// Ошибки валидации по полям
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>
    /// Склеивает все сообщения об ошибках в одно текстовое описание для логов
    /// </summary>
    /// <param name="errors">Ошибки валидации по полям</param>
    /// <returns>Текст всех сообщений через пробел</returns>
    private static string BuildMessage(IReadOnlyDictionary<string, string[]> errors) =>
        string.Join(" ", errors.SelectMany(pair => pair.Value));
}
