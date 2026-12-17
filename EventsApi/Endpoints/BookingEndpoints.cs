using EventsApi.Exceptions;
using EventsApi.Models;
using EventsApi.Services;

namespace EventsApi.Endpoints;

/// <summary>
/// Регистрация REST-эндпоинтов для работы с бронированиями
/// </summary>
public static class BookingEndpoints
{
    /// <summary>
    /// Регистрирует эндпоинты бронирований: <c>POST /events/{id}/book</c> и <c>GET /bookings/{id}</c>
    /// </summary>
    /// <param name="app">Строитель маршрутов приложения</param>
    public static void MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/events/{id:guid}/book", BookEvent)
            .Produces<BookingResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/bookings/{id:guid}", GetBookingById)
            .Produces<BookingResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    /// <summary>
    /// Создаёт бронь на событие
    /// </summary>
    /// <param name="id">Идентификатор события (GUID)</param>
    /// <param name="eventService">Сервис событий</param>
    /// <param name="bookingService">Сервис бронирований</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 202 с созданной бронью и заголовком Location, либо HTTP 404, если событие не найдено</returns>
    private static async Task<IResult> BookEvent(
        Guid id,
        IEventService eventService,
        IBookingService bookingService,
        CancellationToken ct)
    {
        var @event = await eventService.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Событие с идентификатором {id} не найдено!");

        var booking = await bookingService.CreateBookingAsync(@event.Id, ct);

        return Results.Accepted($"/bookings/{booking.Id}", BookingResponse.FromBooking(booking));
    }

    /// <summary>
    /// Возвращает бронь по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор брони (GUID)</param>
    /// <param name="bookingService">Сервис бронирований</param>
    /// <param name="ct">Токен отмены запроса</param>
    /// <returns>HTTP 200 с бронью, либо HTTP 404, если бронь не найдена</returns>
    private static async Task<IResult> GetBookingById(
        Guid id,
        IBookingService bookingService,
        CancellationToken ct)
    {
        var booking = await bookingService.GetBookingByIdAsync(id, ct)
            ?? throw new NotFoundException($"Бронь с идентификатором {id} не найдена!");

        return Results.Ok(BookingResponse.FromBooking(booking));
    }
}
