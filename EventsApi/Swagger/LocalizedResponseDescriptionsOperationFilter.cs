using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace EventsApi.Swagger;

/// <summary>
/// Заменяет стандартные англоязычные описания ответов в Swagger-документе
/// (например, «OK», «Not Found») на русскоязычные, чтобы спецификация
/// соответствовала остальному описанию API.
/// </summary>
public sealed class LocalizedResponseDescriptionsOperationFilter : IOperationFilter
{
    private static readonly Dictionary<string, string> Descriptions = new()
    {
        ["200"] = "Успешно",
        ["201"] = "Создано",
        ["202"] = "Принято",
        ["204"] = "Без содержимого",
        ["400"] = "Некорректный запрос",
        ["404"] = "Ресурс не найден",
        ["405"] = "Метод не разрешён",
        ["415"] = "Неподдерживаемый тип содержимого",
        ["500"] = "Внутренняя ошибка сервера",
    };

    /// <summary>
    /// Проставляет русскоязычные описания ответам операции
    /// </summary>
    /// <param name="operation">Операция OpenAPI</param>
    /// <param name="context">Контекст фильтра</param>
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.Responses is null)
        {
            return;
        }

        foreach (var (statusCode, response) in operation.Responses)
        {
            if (response is not null && Descriptions.TryGetValue(statusCode, out var description))
            {
                response.Description = description;
            }
        }
    }
}
