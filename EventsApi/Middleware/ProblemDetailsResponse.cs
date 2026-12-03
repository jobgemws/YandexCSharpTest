using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EventsApi.Middleware;

/// <summary>
/// Формирует и записывает единообразный ответ Problem Details.
/// Используется всеми компонентами приложения, возвращающими ошибки,
/// чтобы структура ответа была одинаковой.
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
    public static async Task WriteAsync(
        IProblemDetailsService problemDetailsService,
        HttpContext context,
        int statusCode,
        string title,
        string detail)
    {
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };

        // Идентификатор запроса упрощает поиск ошибки в логах
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problemDetails,
        });
    }
}
