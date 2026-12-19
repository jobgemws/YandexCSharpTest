using EventsApi.Endpoints;
using EventsApi.Middleware;
using EventsApi.Services;
using EventsApi.DataAccess;
using EventsApi.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IEventService, EventService>();
builder.Services.AddSingleton<IBookingStore, InMemoryBookingStore>();
builder.Services.AddSingleton<IBookingService, BookingService>();
builder.Services.AddHostedService<BookingProcessingService>();

builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var filePath = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    options.IncludeXmlComments(filePath);

    // Русскоязычные описания ответов вместо стандартных «OK», «Not Found» и т.п.
    options.OperationFilter<LocalizedResponseDescriptionsOperationFilter>();
});

var app = builder.Build();

// Глобальная обработка необработанных исключений (единый JSON-ответ Problem Details)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Единообразные Problem Details-ответы для статус-кодов без тела
// (например, 404 для несуществующего маршрута): русскоязычный заголовок,
// detail и instance — как у остальных ошибок приложения
app.UseProblemDetailsStatusCodePages();

app.MapEventEndpoints();
app.MapBookingEndpoints();

app.UseSwagger();
app.UseSwaggerUI();

app.Run();

/// <summary>
/// Публичный маркер приложения для интеграционных тестов (<c>WebApplicationFactory&lt;Program&gt;</c>)
/// </summary>
public partial class Program { }
