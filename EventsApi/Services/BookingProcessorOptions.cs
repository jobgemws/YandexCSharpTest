namespace EventsApi.Services;

/// <summary>
/// Настройки фоновой обработки бронирований
/// </summary>
public class BookingProcessorOptions
{
    /// <summary>
    /// Интервал опроса хранилища на наличие необработанных броней
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Искусственная задержка обработки одной брони (имитация обращения к внешней системе)
    /// </summary>
    public TimeSpan ProcessingDelay { get; set; } = TimeSpan.FromSeconds(2);
}
