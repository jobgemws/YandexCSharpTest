using EventsApi.DataAccess;
using EventsApi.Entities;
using EventsApi.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventsApi.Tests;

/// <summary>
/// Тесты фоновой обработки бронирований <see cref="BookingProcessingService"/>
/// </summary>
public class BookingProcessingServiceTests
{
    private static BookingProcessingService CreateService(
        IBookingService bookingService,
        TimeSpan? pollingInterval = null,
        TimeSpan? processingDelay = null,
        ILogger<BookingProcessingService>? logger = null)
    {
        var options = Options.Create(new BookingProcessorOptions
        {
            PollingInterval = pollingInterval ?? TimeSpan.FromMilliseconds(20),
            ProcessingDelay = processingDelay ?? TimeSpan.FromMilliseconds(20),
        });

        return new BookingProcessingService(
            bookingService,
            options,
            logger ?? new CapturingLogger());
    }

    [Fact]
    public async Task StartAsync_PendingBooking_ProcessesItToConfirmedWithProcessedAt()
    {
        // Arrange
        var eventService = new EventService();
        var createdEvent = await eventService.CreateAsync(TestData.CreateDto());
        var store = new InMemoryBookingStore();
        var bookingService = new BookingService(store, eventService);
        var booking = await bookingService.CreateBookingAsync(createdEvent.Id);
        using var service = CreateService(bookingService);

        // Act
        await service.StartAsync(CancellationToken.None);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        Booking? processed = null;

        while (DateTime.UtcNow < deadline)
        {
            processed = store.GetById(booking.Id);

            if (processed?.Status == BookingStatus.Confirmed)
            {
                break;
            }

            await Task.Delay(20);
        }

        await service.StopAsync(CancellationToken.None);

        // Assert
        processed.Should().NotBeNull();
        processed!.Status.Should().Be(BookingStatus.Confirmed);
        processed.ProcessedAt.Should().NotBeNull();
        processed.ProcessedAt!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task StopAsync_DuringProcessing_StopsWithoutConfirmingBooking()
    {
        // Arrange: длинная задержка обработки, чтобы отменить сервис до её завершения
        var eventService = new EventService();
        var createdEvent = await eventService.CreateAsync(TestData.CreateDto());
        var store = new InMemoryBookingStore();
        var bookingService = new BookingService(store, eventService);
        var booking = await bookingService.CreateBookingAsync(createdEvent.Id);
        using var service = CreateService(
            bookingService,
            pollingInterval: TimeSpan.FromSeconds(30),
            processingDelay: TimeSpan.FromSeconds(30));

        // Act
        await service.StartAsync(CancellationToken.None);
        await Task.Delay(50);

        var stopTask = service.StopAsync(CancellationToken.None);
        var completed = await Task.WhenAny(stopTask, Task.Delay(TimeSpan.FromSeconds(2)));

        // Assert
        completed.Should().BeSameAs(stopTask, "сервис должен корректно завершиться по отмене");
        await stopTask;

        var stored = store.GetById(booking.Id);
        stored.Should().NotBeNull();
        stored!.Status.Should().Be(BookingStatus.Pending);
        stored.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public async Task ExecuteAsync_WhenServiceThrows_LogsErrorAndContinuesPolling()
    {
        // Arrange
        var logger = new CapturingLogger();
        var bookingService = new FailingOnceBookingService();
        using var service = CreateService(
            bookingService,
            pollingInterval: TimeSpan.FromMilliseconds(20),
            processingDelay: TimeSpan.FromMilliseconds(20),
            logger: logger);

        // Act
        await service.StartAsync(CancellationToken.None);

        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline && bookingService.PendingCalls < 2)
        {
            await Task.Delay(20);
        }

        await service.StopAsync(CancellationToken.None);

        // Assert: после ошибки цикл продолжил опрашивать хранилище, ошибка залогирована
        bookingService.PendingCalls.Should().BeGreaterThanOrEqualTo(2);
        logger.Entries.Should().Contain(e => e.Level == LogLevel.Error);
    }

    [Fact]
    public async Task StartAsync_BookingVanishedBeforeProcessing_SkipsItAndLogsWarning()
    {
        // Arrange: бронь возвращается в списке Pending, но к моменту обработки уже исчезла
        var logger = new CapturingLogger();
        var bookingService = new VanishingBookingService();
        using var service = CreateService(
            bookingService,
            pollingInterval: TimeSpan.FromMilliseconds(20),
            processingDelay: TimeSpan.FromMilliseconds(20),
            logger: logger);

        // Act
        await service.StartAsync(CancellationToken.None);

        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline && bookingService.PendingCalls == 0)
        {
            await Task.Delay(20);
        }

        await Task.Delay(100);
        await service.StopAsync(CancellationToken.None);

        // Assert: исчезнувшая бронь пропущена, попытки сохранить результат не было, предупреждение залогировано
        bookingService.PendingCalls.Should().BeGreaterThan(0);
        bookingService.MarkProcessedCalls.Should().Be(0);
        logger.Entries.Should().Contain(e =>
            e.Level == LogLevel.Warning && e.Message.Contains("исчезла до начала обработки"));
    }

    /// <summary>
    /// Тестовая реализация <see cref="IBookingService"/>: возвращает бронь в списке Pending,
    /// но при обращении по идентификатору сообщает, что она исчезла
    /// </summary>
    private sealed class VanishingBookingService : IBookingService
    {
        private readonly Booking _booking = Booking.CreatePending(Guid.NewGuid());
        private int _pendingCalls;
        private int _markProcessedCalls;

        public int PendingCalls => Volatile.Read(ref _pendingCalls);

        public int MarkProcessedCalls => Volatile.Read(ref _markProcessedCalls);

        public Task<IReadOnlyList<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _pendingCalls);
            return Task.FromResult<IReadOnlyList<Booking>>([_booking]);
        }

        public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Booking?>(null);

        public Task<Booking?> MarkProcessedAsync(
            Guid bookingId,
            BookingStatus status,
            DateTime processedAt,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _markProcessedCalls);
            return Task.FromResult<Booking?>(null);
        }
    }

    /// <summary>
    /// Тестовая реализация <see cref="IBookingService"/>: первый вызов
    /// <see cref="GetPendingBookingsAsync"/> завершается ошибкой, последующие возвращают пустой список
    /// </summary>
    private sealed class FailingOnceBookingService : IBookingService
    {
        private int _pendingCalls;

        public int PendingCalls => Volatile.Read(ref _pendingCalls);

        public Task<IReadOnlyList<Booking>> GetPendingBookingsAsync(CancellationToken cancellationToken = default)
        {
            var call = Interlocked.Increment(ref _pendingCalls);

            if (call == 1)
            {
                throw new InvalidOperationException("Имитация ошибки хранилища");
            }

            return Task.FromResult<IReadOnlyList<Booking>>([]);
        }

        public Task<Booking> CreateBookingAsync(Guid eventId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Booking?> GetBookingByIdAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Booking?> MarkProcessedAsync(
            Guid bookingId,
            BookingStatus status,
            DateTime processedAt,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    /// <summary>
    /// Простой логгер, сохраняющий записи в памяти для проверки в тестах
    /// </summary>
    private sealed class CapturingLogger : ILogger<BookingProcessingService>
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
