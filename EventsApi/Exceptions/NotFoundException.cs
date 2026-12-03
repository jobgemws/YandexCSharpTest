namespace EventsApi.Exceptions;

/// <summary>
/// Исключение, сигнализирующее, что запрошенный ресурс не найден.
/// Глобальный middleware преобразует его в HTTP 404 (Not Found)
/// </summary>
public sealed class NotFoundException : Exception
{
    /// <summary>
    /// Создаёт исключение с сообщением об отсутствии ресурса
    /// </summary>
    /// <param name="message">Сообщение об ошибке</param>
    public NotFoundException(string message) : base(message)
    {
    }

    /// <summary>
    /// Создаёт исключение с сообщением и вложенным исключением
    /// </summary>
    /// <param name="message">Сообщение об ошибке</param>
    /// <param name="innerException">Вложенное исключение</param>
    public NotFoundException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
