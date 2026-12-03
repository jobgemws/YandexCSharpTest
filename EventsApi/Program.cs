using EventsApi.Endpoints;
using EventsApi.Middleware;
using EventsApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IEventService, EventService>();

builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var filePath = Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml");
    options.IncludeXmlComments(filePath);
});

var app = builder.Build();

// Глобальная обработка необработанных исключений (единый JSON-ответ Problem Details)
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Единообразные Problem Details-ответы для статус-кодов без тела
// (например, 404 для несуществующего маршрута)
app.UseStatusCodePages();

app.MapEventEndpoints();

app.UseSwagger();
app.UseSwaggerUI();

app.Run();
