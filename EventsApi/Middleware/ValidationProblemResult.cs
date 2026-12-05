namespace EventsApi.Middleware;

/// <summary>
/// Результат эндпоинта для ошибок валидации.
/// <para>
/// В отличие от стандартного <c>Results.ValidationProblem</c>, формирует ответ
/// через <see cref="ProblemDetailsResponse"/>: к полю <c>errors</c> добавляются
/// <c>detail</c>, <c>instance</c> и <c>traceId</c>, а заголовок совпадает
/// с остальными ответами <c>400 Bad Request</c>.
/// </para>
/// </summary>
public sealed class ValidationProblemResult : IResult, IStatusCodeHttpResult
{
    private const int BadRequestStatusCode = StatusCodes.Status400BadRequest;

    private readonly IReadOnlyDictionary<string, string[]> _errors;

    /// <summary>
    /// Создаёт результат с ошибками валидации по полям
    /// </summary>
    /// <param name="errors">Словарь «поле → список сообщений об ошибках»</param>
    public ValidationProblemResult(IDictionary<string, string[]> errors)
    {
        _errors = new Dictionary<string, string[]>(errors);
    }

    /// <summary>
    /// HTTP-статус результата
    /// </summary>
    public int? StatusCode => BadRequestStatusCode;

    /// <summary>
    /// Записывает ответ <c>400 Bad Request</c> с ошибками валидации
    /// </summary>
    /// <param name="httpContext">Контекст HTTP-запроса</param>
    public Task ExecuteAsync(HttpContext httpContext)
    {
        var problemDetailsService = httpContext.RequestServices
            .GetRequiredService<IProblemDetailsService>();

        return ProblemDetailsResponse.WriteAsync(
            problemDetailsService,
            httpContext,
            BadRequestStatusCode,
            ProblemDetailsMapper.BadRequestTitle,
            ProblemDetailsMapper.ValidationErrorDetail,
            _errors);
    }
}
