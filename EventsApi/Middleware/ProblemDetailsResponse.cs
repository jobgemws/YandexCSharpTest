using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventsApi.Middleware;

/// <summary>
/// Формирует и записывает единообразный ответ Problem Details.
/// Используется всеми компонентами приложения, возвращающими ошибки,
/// чтобы структура ответа была одинаковой: <c>status</c>, <c>title</c>,
/// <c>detail</c>, <c>instance</c>, <c>traceId</c> и, для ошибок валидации,
/// <c>errors</c>.
/// </summary>
public static class ProblemDetailsResponse
{
    /// <summary>
    /// Записывает Problem Details-ответ в HTTP-ответ
    /// </summary>
    /// <param name="problemDetailsService">Сервис формирования Problem Details</param>
    /// <param name="context">Контекст HTTP-запроса</param>
    /// <param name="statusCode">Код состояния HTTP</param>
    /// <param name="title">Заголовок ошибки</param>
    /// <param name="detail">Описание ошибки</param>
    /// <param name="errors">
    /// Ошибки валидации по полям. Если заданы, ответ дополняется полем <c>errors</c>
    /// </param>
    public static async Task WriteAsync(
        IProblemDetailsService problemDetailsService,
        HttpContext context,
        int statusCode,
        string title,
        string detail,
        IReadOnlyDictionary<string, string[]>? errors = null)
    {
        ProblemDetails problemDetails = errors is null
            ? new ProblemDetails()
            : new HttpValidationProblemDetails(
                errors.ToDictionary(pair => pair.Key, pair => pair.Value));

        problemDetails.Status = statusCode;
        problemDetails.Title = title;
        problemDetails.Detail = detail;
        problemDetails.Instance = context.Request.Path;

        // Идентификатор запроса упрощает поиск ошибки в логах
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        // Статус выставляем до записи: от него зависит поле type в ProblemDetails.
        // Для ошибок, приходящих из фильтров и эндпоинтов, ответ ещё не начат,
        // и код по умолчанию равен 200
        context.Response.StatusCode = statusCode;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problemDetails,
        });
    }
}
