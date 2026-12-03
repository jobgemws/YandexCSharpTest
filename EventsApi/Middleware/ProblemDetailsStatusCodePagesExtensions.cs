namespace EventsApi.Middleware;

/// <summary>
/// Единообразная отдача Problem Details для статус-кодов без тела ответа.
/// <para>
/// Стандартный <c>UseStatusCodePages</c> формирует ответ с англоязычным заголовком
/// (например, «Not Found») и без полей <c>detail</c>/<c>instance</c>, из-за чего
/// такие ответы отличаются от ошибок, формируемых <see cref="ExceptionHandlingMiddleware"/>.
/// Данный метод заменяет обработчик по умолчанию на такой же по структуре ответ,
/// что и у остальных ошибок приложения.
/// </para>
/// </summary>
public static class ProblemDetailsStatusCodePagesExtensions
{
    /// <summary>
    /// Добавляет в pipeline обработчик статус-кодов, возвращающий Problem Details
    /// с русскоязычным заголовком и описанием, соответствующим коду ответа
    /// </summary>
    /// <param name="app">Построитель приложения</param>
    /// <returns>Тот же <paramref name="app"/> для цепочки вызовов</returns>
    public static IApplicationBuilder UseProblemDetailsStatusCodePages(this IApplicationBuilder app) =>
        app.UseStatusCodePages(async context =>
        {
            var httpContext = context.HttpContext;
            var problemDetailsService = httpContext.RequestServices
                .GetRequiredService<IProblemDetailsService>();

            var statusCode = httpContext.Response.StatusCode;
            var (title, detail) = ProblemDetailsMapper.MapStatusCode(statusCode);

            await ProblemDetailsResponse.WriteAsync(
                problemDetailsService,
                httpContext,
                statusCode,
                title,
                detail);
        });
}
