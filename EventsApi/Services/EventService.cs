using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using EventsApi.Dto;
using EventsApi.Entities;
using EventsApi.Extensions;
using ValidationException = EventsApi.Exceptions.ValidationException;

namespace EventsApi.Services;

/// <summary>
/// Реализация сервиса событий с хранением в памяти
/// </summary>
public class EventService : IEventService
{
    private readonly ConcurrentDictionary<Guid, Event> _events = new();

    /// <summary>
    /// Возвращает страницу событий, отсортированную по времени начала.
    /// Если заданы параметры фильтрации, они применяются совместно (логическое И):
    /// поиск по названию без учёта регистра, начало не раньше <see cref="EventFilter.From"/>
    /// и окончание не позже <see cref="EventFilter.To"/>.
    /// Затем к отфильтрованному списку применяются <c>Skip</c> и <c>Take</c>
    /// </summary>
    /// <param name="filter">Параметры фильтрации. Если не заданы, фильтрация не применяется</param>
    /// <param name="page">Номер страницы (начиная с 1)</param>
    /// <param name="pageSize">Количество элементов на странице</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Страница событий вместе с общим количеством записей, удовлетворяющих фильтру</returns>
    /// <exception cref="ValidationException">
    /// Параметры фильтрации или пагинации некорректны
    /// </exception>
    public Task<PaginatedResult<Event>> GetAllAsync(
        EventFilter? filter = null,
        int page = PaginationLimits.DefaultPage,
        int pageSize = PaginationLimits.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Защитная валидация: сервис не полагается только на проверку в эндпоинте
        var queryErrors = EventQueryValidator.Validate(filter, page, pageSize);

        if (queryErrors.Count > 0)
        {
            throw new ValidationException(queryErrors);
        }

        IEnumerable<Event> query = _events.Values;

        if (filter is not null)
        {
            // Поиск по названию: частичное совпадение без учёта регистра
            if (!string.IsNullOrWhiteSpace(filter.Title))
            {
                var title = filter.Title.Trim();

                query = query.Where(e => e.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
            }

            // Начало события не раньше указанной даты.
            // События хранятся в UTC, поэтому переводим только границу фильтра
            if (filter.From is { } from)
            {
                var fromUtc = from.ToUtc();

                query = query.Where(e => e.StartAt >= fromUtc);
            }

            // Окончание события не позже указанной даты
            if (filter.To is { } to)
            {
                var toUtc = to.ToUtc();

                query = query.Where(e => e.EndAt <= toUtc);
            }
        }

        // Сортировку, подсчёт и выборку страницы формулируем отдельными запросами:
        // это переводится в SQL (ORDER BY / COUNT / OFFSET-FETCH) при переходе на EF,
        // без выгрузки всей отфильтрованной выборки в память приложения
        var ordered = query.OrderBy(e => e.StartAt);

        var totalCount = ordered.Count();

        // (page - 1) * pageSize считаем в long, чтобы не переполнить int
        // на запросах с очень большим номером страницы
        var skip = ((long)page - 1) * pageSize;

        IReadOnlyList<Event> items = skip >= totalCount
            ? []
            : ordered
                .Skip((int)skip)
                .Take(pageSize)
                .ToList();

        var result = new PaginatedResult<Event>
        {
            TotalCount = totalCount,
            Items = items,
            Page = page,
            PageSize = pageSize,
        };

        return Task.FromResult(result);
    }

    /// <summary>
    /// Возвращает событие по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Событие либо <see langword="null"/>, если оно не найдено</returns>
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _events.TryGetValue(id, out var @event);
        return Task.FromResult(@event);
    }

    /// <summary>
    /// Создаёт новое событие на основе входных данных. Идентификатор генерируется сервисом
    /// </summary>
    /// <param name="dto">Данные события для создания</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Созданное событие</returns>
    /// <exception cref="ValidationException">Данные события не прошли валидацию</exception>
    public Task<Event> CreateAsync(EventDto dto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Защитная валидация: сервис не полагается только на фильтр эндпоинта
        Validate(dto);

        var @event = new Event
        {
            Id = Guid.NewGuid(),
            Title = dto.Title!,
            Description = dto.Description,
            StartAt = dto.StartAt!.Value.ToUtc(),
            EndAt = dto.EndAt!.Value.ToUtc(),
        };

        _events[@event.Id] = @event;

        return Task.FromResult(@event);
    }

    /// <summary>
    /// Полностью обновляет существующее событие
    /// </summary>
    /// <param name="id">Идентификатор события</param>
    /// <param name="dto">Новые данные события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Обновлённое событие либо <see langword="null"/>, если оно не найдено</returns>
    /// <exception cref="ValidationException">Данные события не прошли валидацию</exception>
    public Task<Event?> UpdateAsync(Guid id, EventDto dto, CancellationToken cancellationToken = default)
    {
        Validate(dto);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_events.TryGetValue(id, out var existing))
            {
                return Task.FromResult<Event?>(null);
            }

            var @event = new Event
            {
                Id = id,
                Title = dto.Title!,
                Description = dto.Description,
                StartAt = dto.StartAt!.Value.ToUtc(),
                EndAt = dto.EndAt!.Value.ToUtc(),
            };

            // TryUpdate сравнивает текущее значение со ссылкой existing: если событие
            // удалили или заменили между TryGetValue и TryUpdate, запись не произойдёт
            // и мы повторим попытку с актуальным состоянием словаря
            if (_events.TryUpdate(id, @event, existing))
            {
                return Task.FromResult<Event?>(@event);
            }
        }
    }

    /// <summary>
    /// Удаляет событие по идентификатору
    /// </summary>
    /// <param name="id">Идентификатор события</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns><see langword="true"/>, если событие было удалено, иначе <see langword="false"/></returns>
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(_events.TryRemove(id, out _));
    }

    /// <summary>
    /// Проверяет данные события по правилам валидации <see cref="EventDto"/>.
    /// Вызывается сервисом на случай, если вызов пришёл в обход фильтра эндпоинта
    /// </summary>
    /// <param name="dto">Данные события</param>
    /// <exception cref="ValidationException">Данные события не прошли валидацию</exception>
    private static void Validate(EventDto dto)
    {
        var results = new List<ValidationResult>();

        if (Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true))
        {
            return;
        }

        var errors = results
            .GroupBy(r => r.MemberNames.FirstOrDefault() ?? nameof(EventDto))
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(r => r.ErrorMessage ?? "Некорректные данные события!")
                    .ToArray());

        throw new ValidationException(errors);
    }
}
