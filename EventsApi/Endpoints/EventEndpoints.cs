using EventsApi.Exceptions;
using EventsApi.Filters;
using EventsApi.Models;
using EventsApi.Services;

namespace EventsApi.Endpoints;

/// <summary>
/// Регистрация REST-эндпоинтов для работы с событиями
/// </summary>
public static class EventEndpoints
{
    /// <summary>
    /// Максимально допустимый размер страницы
    /// </summary>
    private const int MaxPageSize = 100;

    /// <summary>
    /// Регистрирует эндпоинты событий по маршруту <c>/events</c>
    /// </summary>
    /// <param name="app">Строитель маршрутов приложения</param>
    public static void MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/events");

        group.MapGet("/", GetAllEvents)
            .Produces<PaginatedResult<EventResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetEventById)
            .Produces<EventResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateEvent)
            .AddEndpointFilter<ValidationFilter<EventDto>>()
            .Produces<EventResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateEvent)
            .AddEndpointFilter<ValidationFilter<EventDto>>()
            .Produces<EventResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        group.MapDelete("/{id:guid}", DeleteEvent)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// Возвращает страницу событий с необязательной фильтрацией
    /// </summary>
    /// <param name="filter">Параметры фильтрации: поиск по названию и диапазон дат</param>
    /// <param name="service">Сервис событий</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <param name="page">Номер возвращаемой страницы (по умолчанию 1)</param>
    /// <param name="pageSize">Количество элементов на странице (по умолчанию 10, максимум 100)</param>
    /// <returns>HTTP 200 со страницей событий и метаданными пагинации, либо HTTP 400 при некорректных параметрах пагинации</returns>
    private static async Task<IResult> GetAllEvents(
        [AsParameters] EventFilter filter,
        IEventService service,
        CancellationToken ct,
        int page = 1,
        int pageSize = 10)
    {
        var paginationErrors = new Dictionary<string, string[]>();

        if (page < 1)
        {
            paginationErrors["page"] = ["Поле page должно быть не меньше 1!"];
        }

        if (pageSize < 1)
        {
            paginationErrors["pageSize"] = ["Поле pageSize должно быть не меньше 1!"];
        }
        else if (pageSize > MaxPageSize)
        {
            paginationErrors["pageSize"] = [$"Поле pageSize должно быть не больше {MaxPageSize}!"];
        }

        if (paginationErrors.Count > 0)
        {
            return Results.ValidationProblem(
                paginationErrors,
                title: "Один или несколько параметров не прошли валидацию!");
        }

        var result = await service.GetAllAsync(filter, page, pageSize, ct);
        return Results.Ok(result.Map(EventResponse.FromEvent));
    }

    /// <summary>
    /// Возвращает событие по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор события (GUID)</param>
    /// <param name="service">Сервис событий</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 200 с событием, либо HTTP 404, если событие не найдено</returns>
    private static async Task<IResult> GetEventById(Guid id, IEventService service, CancellationToken ct)
    {
        var @event = await service.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Событие с идентификатором {id} не найдено!");

        return Results.Ok(EventResponse.FromEvent(@event));
    }

    /// <summary>
    /// Создаёт новое событие. Идентификатор присваивается автоматически
    /// </summary>
    /// <param name="dto">Данные события для создания</param>
    /// <param name="service">Сервис событий</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 201 с созданным событием, либо HTTP 400 при ошибке валидации</returns>
    private static async Task<IResult> CreateEvent(EventDto dto, IEventService service, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return Results.Created($"/events/{created.Id}", EventResponse.FromEvent(created));
    }

    /// <summary>
    /// Полностью обновляет событие по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор события (GUID)</param>
    /// <param name="dto">Новые данные события</param>
    /// <param name="service">Сервис событий</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 200 с обновлённым событием, HTTP 404, если событие не найдено, либо HTTP 400 при ошибке валидации</returns>
    private static async Task<IResult> UpdateEvent(Guid id, EventDto dto, IEventService service, CancellationToken ct)
    {
        var updated = await service.UpdateAsync(id, dto, ct)
            ?? throw new NotFoundException($"Событие с идентификатором {id} не найдено!");

        return Results.Ok(EventResponse.FromEvent(updated));
    }

    /// <summary>
    /// Удаляет событие по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор события (GUID)</param>
    /// <param name="service">Сервис событий</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 204 при успешном удалении, либо HTTP 404, если событие не найдено</returns>
    private static async Task<IResult> DeleteEvent(Guid id, IEventService service, CancellationToken ct)
    {
        var deleted = await service.DeleteAsync(id, ct);

        if (!deleted)
        {
            throw new NotFoundException($"Событие с идентификатором {id} не найдено!");
        }

        return Results.NoContent();
    }
}
