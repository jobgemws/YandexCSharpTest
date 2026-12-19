using EventsApi.Entities;
using Microsoft.Extensions.Options;

namespace EventsApi.Services;

/// <summary>
/// Фоновый сервис обработки бронирований: периодически находит брони в статусе
/// <see cref="BookingStatus.Pending"/>, имитирует обращение к внешней системе
/// и переводит бронь в <see cref="BookingStatus.Confirmed"/>
/// </summary>
public class BookingProcessingService : BackgroundService
{
    private readonly IBookingService _bookingService;
    private readonly BookingProcessorOptions _options;
    private readonly ILogger<BookingProcessingService> _logger;

    /// <summary>
    /// Создаёт фоновый сервис обработки бронирований
    /// </summary>
    /// <param name="bookingService">Сервис бронирований</param>
    /// <param name="options">Настройки опроса и обработки</param>
    /// <param name="logger">Логгер</param>
    public BookingProcessingService(
        IBookingService bookingService,
        IOptions<BookingProcessorOptions> options,
        ILogger<BookingProcessingService> logger)
    {
        _bookingService = bookingService;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Основной цикл фоновой обработки
    /// </summary>
    /// <param name="stoppingToken">Токен остановки приложения</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Фоновая обработка бронирований запущена. Интервал опроса: {PollingInterval}, задержка обработки: {ProcessingDelay}",
            _options.PollingInterval,
            _options.ProcessingDelay);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingBookingsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке бронирований");
            }

            try
            {
                await Task.Delay(_options.PollingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Фоновая обработка бронирований остановлена");
    }

    /// <summary>
    /// Обрабатывает все брони в статусе <see cref="BookingStatus.Pending"/>
    /// </summary>
    /// <param name="stoppingToken">Токен остановки приложения</param>
    private async Task ProcessPendingBookingsAsync(CancellationToken stoppingToken)
    {
        var pendingBookings = await _bookingService.GetPendingBookingsAsync(stoppingToken);

        if (pendingBookings.Count == 0)
        {
            return;
        }

        _logger.LogDebug("Найдено броней в статусе Pending: {Count}", pendingBookings.Count);

        foreach (var booking in pendingBookings)
        {
            // Бронь могла исчезнуть между получением списка Pending и началом обработки
            var current = await _bookingService.GetBookingByIdAsync(booking.Id, stoppingToken);

            if (current is null)
            {
                _logger.LogWarning(
                    "Бронь {BookingId} исчезла до начала обработки и будет пропущена",
                    booking.Id);
                continue;
            }

            _logger.LogInformation(
                "Начата обработка брони {BookingId} (событие {EventId})",
                booking.Id,
                booking.EventId);

            // Искусственная задержка имитирует обращение к внешней системе
            await Task.Delay(_options.ProcessingDelay, stoppingToken);

            var updated = await _bookingService.MarkProcessedAsync(
                booking.Id,
                BookingStatus.Confirmed,
                DateTime.UtcNow,
                stoppingToken);

            if (updated is null)
            {
                _logger.LogWarning(
                    "Бронь {BookingId} исчезла во время обработки — результат не сохранён",
                    booking.Id);
                continue;
            }

            _logger.LogInformation(
                "Бронь {BookingId} обработана, статус: {Status}, время обработки: {ProcessedAt:O}",
                updated.Id,
                updated.Status,
                updated.ProcessedAt);
        }
    }
}
