using EventsApi.Exceptions;
using ValidationException = EventsApi.Exceptions.ValidationException;

namespace EventsApi.Middleware;

/// <summary>
/// Единый маппинг ошибок приложения в элементы ответа Problem Details.
/// <para>
/// Используется и <see cref="ExceptionHandlingMiddleware"/>, и обработчиком
/// статус-кодов без тела, и результатами валидации, чтобы заголовки и описания
/// ошибок не расходились между разными источниками ошибок.
/// </para>
/// </summary>
public static class ProblemDetailsMapper
{
    /// <summary>
    /// Заголовок для всех ответов <c>400 Bad Request</c>
    /// </summary>
    public const string BadRequestTitle = "Некорректный запрос";

    /// <summary>
    /// Описание ошибки валидации. Детали по полям возвращаются в поле <c>errors</c>
    /// </summary>
    public const string ValidationErrorDetail =
        "Один или несколько параметров не прошли валидацию.";

    /// <summary>
    /// Сопоставляет тип исключения с HTTP-статусом, заголовком, сообщением ошибки
    /// и, для ошибок валидации, ошибками по полям
    /// </summary>
    /// <param name="exception">Перехваченное исключение</param>
    /// <param name="isDevelopment">Показывать ли детали непредвиденных ошибок</param>
    /// <returns>
    /// Кортеж из HTTP-статуса, заголовка, сообщения об ошибке и (опционально)
    /// словаря ошибок по полям
    /// </returns>
    public static (
        int StatusCode,
        string Title,
        string Detail,
        IReadOnlyDictionary<string, string[]>? Errors) MapException(
        Exception exception,
        bool isDevelopment) => exception switch
    {
        NotFoundException => (
            StatusCodes.Status404NotFound,
            "Ресурс не найден",
            exception.Message,
            null),

        ValidationException validationException => (
            StatusCodes.Status400BadRequest,
            BadRequestTitle,
            ValidationErrorDetail,
            validationException.Errors),

        BadHttpRequestException badRequest => (
            badRequest.StatusCode,
            BadRequestTitle,
            // Сообщение framework содержит английский текст и внутренние типы,
            // поэтому клиенту отдаём нейтральное описание; исходная ошибка
            // остаётся в логе
            "Не удалось обработать запрос: проверьте формат параметров " +
            "и корректность тела запроса.",
            null),

        // Непредвиденные ошибки: детали показываем только в development,
        // чтобы не раскрывать внутреннее устройство приложения
        _ => (
            StatusCodes.Status500InternalServerError,
            "Внутренняя ошибка сервера",
            isDevelopment
                ? exception.Message
                : "Произошла непредвиденная ошибка. Повторите попытку позднее.",
            null),
    };

    /// <summary>
    /// Подбирает заголовок и описание ошибки для HTTP-статуса без тела ответа
    /// </summary>
    /// <param name="statusCode">Код состояния HTTP</param>
    /// <returns>Кортеж из заголовка и описания ошибки</returns>
    public static (string Title, string Detail) MapStatusCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => (
            BadRequestTitle,
            "Запрос не может быть обработан: параметры или тело запроса некорректны."),

        StatusCodes.Status404NotFound => (
            "Ресурс не найден",
            "Запрошенный ресурс не существует."),

        StatusCodes.Status405MethodNotAllowed => (
            "Метод не разрешён",
            "Данный HTTP-метод не поддерживается для запрошенного ресурса."),

        StatusCodes.Status415UnsupportedMediaType => (
            "Неподдерживаемый тип содержимого",
            "Сервер не поддерживает формат тела запроса. Используйте application/json."),

        _ => (
            "Ошибка запроса",
            $"Запрос завершился с кодом состояния {statusCode}."),
    };
}
