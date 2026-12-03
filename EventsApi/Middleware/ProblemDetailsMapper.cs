using System.ComponentModel.DataAnnotations;
using EventsApi.Exceptions;

namespace EventsApi.Middleware;

/// <summary>
/// Единый маппинг ошибок приложения в элементы ответа Problem Details.
/// <para>
/// Используется и <see cref="ExceptionHandlingMiddleware"/>, и обработчиком
/// статус-кодов без тела, чтобы заголовки и описания ошибок не расходились
/// между разными источниками ошибок.
/// </para>
/// </summary>
public static class ProblemDetailsMapper
{
    /// <summary>
    /// Сопоставляет тип исключения с HTTP-статусом, заголовком и сообщением ошибки
    /// </summary>
    /// <param name="exception">Перехваченное исключение</param>
    /// <param name="isDevelopment">Показывать ли детали непредвиденных ошибок</param>
    /// <returns>Кортеж из HTTP-статуса, заголовка и сообщения об ошибке</returns>
    public static (int StatusCode, string Title, string Detail) MapException(
        Exception exception,
        bool isDevelopment) => exception switch
    {
        NotFoundException => (
            StatusCodes.Status404NotFound,
            "Ресурс не найден",
            exception.Message),

        ValidationException => (
            StatusCodes.Status400BadRequest,
            "Ошибка валидации",
            exception.Message),

        BadHttpRequestException badRequest => (
            badRequest.StatusCode,
            "Некорректный запрос",
            // Сообщение framework содержит английский текст и внутренние типы,
            // поэтому клиенту отдаём нейтральное описание; исходная ошибка
            // остаётся в логе
            "Не удалось обработать запрос: проверьте формат параметров " +
            "и корректность тела запроса."),

        // Непредвиденные ошибки: детали показываем только в development,
        // чтобы не раскрывать внутреннее устройство приложения
        _ => (
            StatusCodes.Status500InternalServerError,
            "Внутренняя ошибка сервера",
            isDevelopment
                ? exception.Message
                : "Произошла непредвиденная ошибка. Повторите попытку позднее."),
    };

    /// <summary>
    /// Подбирает заголовок и описание ошибки для HTTP-статуса без тела ответа
    /// </summary>
    /// <param name="statusCode">Код состояния HTTP</param>
    /// <returns>Кортеж из заголовка и описания ошибки</returns>
    public static (string Title, string Detail) MapStatusCode(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => (
            "Некорректный запрос",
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
