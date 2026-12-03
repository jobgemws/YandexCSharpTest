using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using EventsApi.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace EventsApi.Middleware;

/// <summary>
/// Глобальный middleware обработки необработанных исключений.
/// <para>
/// Перехватывает любое исключение, возникшее при обработке запроса, регистрирует его
/// в логе и возвращает клиенту единообразный ответ в формате Problem Details (RFC 7807)
/// с HTTP-статусом, соответствующим типу ошибки:
/// <list type="bullet">
/// <item><description>400 Bad Request — ошибки валидации;</description></item>
/// <item><description>404 Not Found — ресурс не найден;</description></item>
/// <item><description>500 Internal Server Error — любые непредвиденные ошибки.</description></item>
/// </list>
/// </para>
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    /// <summary>
    /// Создаёт middleware
    /// </summary>
    /// <param name="next">Следующий делегат в pipeline</param>
    /// <param name="problemDetails">Сервис формирования ответов Problem Details</param>
    /// <param name="logger">Логгер</param>
    /// <param name="environment">Окружение приложения (для скрытия деталей ошибок в production)</param>
    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        IProblemDetailsService problemDetails,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _problemDetails = problemDetails;
        _logger = logger;
        _environment = environment;
    }

    /// <summary>
    /// Выполняет запрос и обрабатывает необработанные исключения
    /// </summary>
    /// <param name="context">Контекст HTTP-запроса</param>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Клиент разорвал соединение — отвечать уже некому
            _logger.LogInformation(
                "Запрос {Method} {Path} отменён клиентом.",
                context.Request.Method,
                context.Request.Path);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                // Заголовки и тело ответа уже отправлены — изменить ответ нельзя,
                // остаётся только зафиксировать ошибку в логе
                _logger.LogError(
                    exception,
                    "Необработанное исключение при обработке {Method} {Path}, ответ уже частично отправлен.",
                    context.Request.Method,
                    context.Request.Path);

                throw;
            }

            await WriteProblemDetailsAsync(context, exception);
        }
    }

    /// <summary>
    /// Формирует Problem Details-ответ и записывает его в HTTP-ответ
    /// </summary>
    /// <param name="context">Контекст HTTP-запроса</param>
    /// <param name="exception">Перехваченное исключение</param>
    private async Task WriteProblemDetailsAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Необработанное исключение при обработке {Method} {Path}.",
                context.Request.Method,
                context.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Обработанная ошибка {StatusCode} при обработке {Method} {Path}.",
                statusCode,
                context.Request.Method,
                context.Request.Path);
        }

        context.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
        };

        // Идентификатор запроса упрощает поиск ошибки в логах
        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        await _problemDetails.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problemDetails,
        });
    }

    /// <summary>
    /// Сопоставляет тип исключения с HTTP-статусом, заголовком и сообщением ошибки
    /// </summary>
    /// <param name="exception">Перехваченное исключение</param>
    /// <returns>Кортеж из HTTP-статуса, заголовка и сообщения об ошибке</returns>
    private (int StatusCode, string Title, string Detail) MapException(Exception exception) => exception switch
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
            badRequest.Message),

        // Непредвиденные ошибки: детали показываем только в development,
        // чтобы не раскрывать внутреннее устройство приложения
        _ => (
            StatusCodes.Status500InternalServerError,
            "Внутренняя ошибка сервера",
            _environment.IsDevelopment()
                ? exception.Message
                : "Произошла непредвиденная ошибка. Повторите попытку позднее."),
    };
}
