# EventsApi

Простой REST API для управления событиями и бронированиями на ASP.NET Core (minimal API). Приложение хранит события и брони в памяти (без базы данных), предоставляет Swagger UI для интерактивного тестирования и выполняет отложенную фоновую обработку бронирований.

## Требования

- [.NET SDK](https://dotnet.microsoft.com/download) 10.0 или новее

## Структура решения

Корневое решение `SolutionEvents.slnx` содержит два проекта:

| Проект | Назначение |
|---|---|
| `EventsApi` | Web API на ASP.NET Core (minimal API) |
| `EventService.Tests` | Юнит- и интеграционные тесты (xUnit, FluentAssertions, `WebApplicationFactory`) |

## Запуск

Из корня репозитория:

```bash
dotnet run --project EventsApi
```

Или из каталога проекта:

```bash
cd EventsApi
dotnet run
```

Приложение запустится на адресе из `EventsApi/Properties/launchSettings.json` — по умолчанию `http://localhost:5198`.

После запуска:

| Ресурс | Адрес |
|---|---|
| Swagger UI | http://localhost:5198/swagger |
| Swagger JSON (OpenAPI-спецификация) | http://localhost:5198/swagger/v1/swagger.json |

## Запуск тестов

Из корня репозитория:

```bash
dotnet test SolutionEvents.slnx
```

Или только тестовый проект:

```bash
dotnet test EventService.Tests/EventService.Tests.csproj
```

Если сборка уже выполнена, тесты можно запустить без пересборки:

```bash
dotnet test SolutionEvents.slnx --no-build
```

Тесты покрывают сервисы событий и бронирований (CRUD, фильтрация, пагинация, создание броней, смена статусов), в том числе граничные случаи с удалёнными событиями (исключение из списка и пагинации, невозможность обновления, сохранение существующих броней), доменную модель `Booking`, хранилище `InMemoryBookingStore`, фоновую обработку бронирований (включая пропуск броней, исчезнувших до или во время обработки), валидацию входных моделей, глобальную обработку исключений, формат `ProblemDetails` и HTTP-слой через `WebApplicationFactory<Program>`.

## Модель события `Event`

| Поле | Тип | Обязательное | Описание |
|---|---|---|---|
| `id` | `Guid` | да (генерируется автоматически) | Уникальный идентификатор |
| `title` | `string` | да | Название события (до 255 символов) |
| `description` | `string` | нет | Описание события |
| `startAt` | `DateTime` | да | Время начала (в ответах всегда в UTC) |
| `endAt` | `DateTime` | да | Время окончания (в ответах всегда в UTC, должно быть позже `startAt`) |

> Дата и время в теле запроса передаются в формате ISO 8601 **с обязательным указанием часового пояса**: смещения (`2026-11-17T14:00:00+03:00`) или суффикса `Z` (`2026-11-17T11:00:00Z`). Значения без пояса (`2026-11-17T11:00:00`) отклоняются с `400 Bad Request`, так как по ним нельзя определить момент времени. В ответах API даты всегда возвращаются в UTC с суффиксом `Z`.

## Модель брони `Booking`

| Поле | Тип | Обязательное | Описание |
|---|---|---|---|
| `id` | `Guid` | да (генерируется автоматически) | Уникальный идентификатор брони |
| `eventId` | `Guid` | да | Идентификатор события, к которому относится бронь |
| `status` | `BookingStatus` | да | Текущий статус брони |
| `createdAt` | `DateTime` | да (текущее время в UTC) | Дата и время создания брони |
| `processedAt` | `DateTime?` | нет | Дата и время обработки брони (заполняется фоновым сервисом) |

Удаление события не удаляет созданные для него брони: существующая бронь остаётся доступной и обрабатывается в обычном порядке, а создать новую бронь для удалённого события нельзя (`404 Not Found`).

### Статусы `BookingStatus`

| Статус | Описание |
|---|---|
| `Pending` | Бронь создана, ожидает обработки |
| `Confirmed` | Бронь подтверждена |
| `Rejected` | Бронь отклонена |

В JSON-ответах статус передаётся строкой (`"Pending"`, `"Confirmed"`, `"Rejected"`).

## API

Базовые адреса: `/events`, `/bookings`.

### GET /events

Возвращает страницу событий с необязательной фильтрацией. События отсортированы по времени начала.

Query-параметры (все опциональны, применяются совместно по логическому И):

| Параметр | Тип | По умолчанию | Описание |
|---|---|---|---|
| `title` | `string` | — | Поиск по названию: частичное совпадение без учёта регистра |
| `from` | `DateTime` | — | События, которые начинаются не раньше указанной даты (включительно) |
| `to` | `DateTime` | — | События, которые заканчиваются не позже указанной даты (включительно) |
| `page` | `int` | `1` | Номер запрашиваемой страницы (начиная с 1) |
| `pageSize` | `int` | `10` | Количество элементов на странице (от 1 до 100) |

Даты в query-параметрах можно передавать с часовым поясом (`Z` или смещение). Даты без пояса трактуются как UTC. Если `from` позже `to`, возвращается `400 Bad Request` с пояснением в `errors.from`.

Ответ `200 OK` — страница событий и метаданные пагинации:

```json
{
  "totalCount": 42,
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Ежедневный дейлик",
      "description": "Обсуждение текущих задач",
      "startAt": "2026-11-17T11:00:00Z",
      "endAt": "2026-11-17T12:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "count": 1
}
```

| Поле | Описание |
|---|---|
| `totalCount` | Общее количество событий, удовлетворяющих фильтру (до пагинации) |
| `items` | События текущей страницы |
| `page` | Номер текущей страницы |
| `pageSize` | Запрошенный размер страницы |
| `count` | Количество элементов на текущей странице |

Ошибка `400 Bad Request` возвращается, если `page < 1`, `pageSize < 1`, `pageSize > 100` или `from` позже `to`. Те же правила сервис проверяет защитно и при прямом вызове `EventService.GetAllAsync` в обход HTTP.

```bash
# Все события (первая страница, 10 элементов)
curl "http://localhost:5198/events"

# Фильтрация и пагинация
curl "http://localhost:5198/events?title=дейлик&from=2026-11-17T00:00:00Z&to=2026-11-19T00:00:00Z&page=1&pageSize=5"
```

### GET /events/{id}

Получить событие по идентификатору.

Ответы:
- `200 OK` — событие найдено;
- `404 Not Found` — событие не найдено.

```bash
curl http://localhost:5198/events/002d2439-4516-4aff-aba8-5069eb9110a7
```

### POST /events

Создать новое событие. `id` присваивается автоматически.

Ответы:
- `201 Created` — событие создано (в ответе событие с его `id`, заголовок `Location`);
- `400 Bad Request` — ошибка валидации (пропущено обязательное поле, `title` длиннее 255 символов, в дате не указан часовой пояс или `endAt` не позже `startAt`).

```bash
curl -X POST http://localhost:5198/events \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Дейлик",
    "description": "Ежедневная планёрка",
    "startAt": "2026-11-17T11:00:00Z",
    "endAt": "2026-11-17T12:00:00Z"
  }'
```

### PUT /events/{id}

Полностью обновить событие (все поля обязательны, как и при создании).

Ответы:
- `200 OK` — событие обновлено;
- `404 Not Found` — событие не найдено;
- `400 Bad Request` — ошибка валидации.

```bash
curl -X PUT http://localhost:5198/events/002d2439-4516-4aff-aba8-5069eb9110a7 \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Обновлённый дейлик",
    "startAt": "2026-11-17T09:00:00+03:00",
    "endAt": "2026-11-17T10:00:00+03:00"
  }'
```

### DELETE /events/{id}

Удалить событие.

Ответы:
- `204 No Content` — событие удалено;
- `404 Not Found` — событие не найдено.

```bash
curl -X DELETE http://localhost:5198/events/002d2439-4516-4aff-aba8-5069eb9110a7
```

### POST /events/{id}/book

Создать бронь для события. Бронь создаётся в статусе `Pending`, `id` и `createdAt` присваиваются автоматически. Ответ возвращается сразу, а обработка брони выполняется в фоне (см. «Фоновая обработка бронирований»).

Ответы:
- `202 Accepted` — бронь принята к обработке (в теле — созданная бронь, в заголовке `Location` — ссылка `/bookings/{bookingId}`);
- `404 Not Found` — событие не найдено (в том числе если оно было удалено).

```bash
curl -i -X POST http://localhost:5198/events/002d2439-4516-4aff-aba8-5069eb9110a7/book
```

Пример ответа `202 Accepted`:

```
HTTP/1.1 202 Accepted
Location: /bookings/4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5
Content-Type: application/json; charset=utf-8

{
  "id": "4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5",
  "eventId": "002d2439-4516-4aff-aba8-5069eb9110a7",
  "status": "Pending",
  "createdAt": "2026-12-17T18:53:21.6268509Z",
  "processedAt": null
}
```

### GET /bookings/{id}

Получить текущее состояние брони по идентификатору.

Ответы:
- `200 OK` — бронь найдена (в теле — информация о брони с актуальным статусом);
- `404 Not Found` — бронь не найдена.

```bash
curl http://localhost:5198/bookings/4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5
```

Пример ответа после фоновой обработки:

```json
{
  "id": "4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5",
  "eventId": "002d2439-4516-4aff-aba8-5069eb9110a7",
  "status": "Confirmed",
  "createdAt": "2026-12-17T18:53:21.6268509Z",
  "processedAt": "2026-12-17T18:53:24.5310537Z"
}
```

## Фоновая обработка бронирований

Брони обрабатываются фоновым сервисом `BookingProcessingService` (`BackgroundService`), зарегистрированным через `AddHostedService`:

1. Сервис периодически (раз в секунду, `BookingProcessorOptions.PollingInterval`) опрашивает хранилище на наличие броней в статусе `Pending`.
2. Для каждой такой брони выдерживается искусственная задержка 2 секунды (`BookingProcessorOptions.ProcessingDelay`), имитирующая обращение к внешней системе.
3. После задержки бронь переводится в статус `Confirmed` (в будущих спринтах логика выбора статуса будет расширена), поле `processedAt` заполняется текущим временем в UTC.
4. Обновлённая бронь сохраняется в хранилище.

Сервис корректно обрабатывает отмену (`CancellationToken`): при остановке приложения обработка прерывается без перевода брони в конечный статус. Ошибки обработки логируются через `ILogger`, цикл опроса при этом продолжается.

Если бронь исчезла из хранилища между выборкой `Pending`-броней и началом обработки, сервис пропускает её (не выдерживает задержку и не вызывает `MarkProcessedAsync`), записывая предупреждение в лог. Исчезновение брони уже во время обработки (когда `MarkProcessedAsync` возвращает `null`) также логируется как предупреждение без прерывания цикла.

## Пример сценария использования

Полный сценарий бронирования события:

```bash
# 1. Создаём событие
curl -s -X POST http://localhost:5198/events \
  -H "Content-Type: application/json" \
  -d '{
    "title": "Дейлик",
    "description": "Ежедневная планёрка",
    "startAt": "2026-11-17T11:00:00Z",
    "endAt": "2026-11-17T12:00:00Z"
  }'
# => 201 Created, {"id":"0424f2e9-acf9-42b8-aa32-ce6c4aa12b87", ...}

# 2. Бронируем событие
curl -i -X POST http://localhost:5198/events/0424f2e9-acf9-42b8-aa32-ce6c4aa12b87/book
# => 202 Accepted, Location: /bookings/4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5
#    тело: {"status":"Pending","processedAt":null, ...}

# 3. Сразу проверяем бронь — она ещё в статусе Pending
curl http://localhost:5198/bookings/4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5
# => 200 OK, {"status":"Pending","processedAt":null, ...}

# 4. Через несколько секунд проверяем снова — бронь обработана
sleep 3
curl http://localhost:5198/bookings/4f0f15eb-85aa-4f2e-9f8a-6e3582f3aaf5
# => 200 OK, {"status":"Confirmed","processedAt":"2026-12-17T18:53:24.5310537Z", ...}
```

Тот же сценарий удобно выполнить через Swagger UI (`http://localhost:5198/swagger`): `POST /events` → `POST /events/{id}/book` → `GET /bookings/{id}` до и после ожидания.

## Формат ответа при ошибках

Все ошибки возвращаются в едином формате `ProblemDetails` (RFC 7807/9110) с `Content-Type: application/problem+json`:

| Поле | Описание |
|---|---|
| `type` | Ссылка на тип ошибки (RFC 9110) |
| `title` | Краткое описание ошибки (на русском) |
| `status` | HTTP-код состояния |
| `detail` | Подробное описание ошибки |
| `instance` | Путь запроса, на котором произошла ошибка |
| `traceId` | Идентификатор запроса для поиска в логах |
| `errors` | (только для ошибок валидации) Словарь «поле → список сообщений» |

Соответствие ошибок и статусов:

| Статус | Когда возвращается |
|---|---|
| `400 Bad Request` | Ошибки валидации тела/параметров, некорректный JSON, неверный формат query-параметров, недопустимые `page`/`pageSize`, `from` позже `to` |
| `404 Not Found` | Событие, бронь или маршрут не найдены |
| `405 Method Not Allowed` | HTTP-метод не поддерживается для ресурса |
| `415 Unsupported Media Type` | Неподдерживаемый `Content-Type` тела запроса |
| `500 Internal Server Error` | Непредвиденная ошибка (детали показываются только в `Development`) |

Пример `404 Not Found`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Ресурс не найден",
  "status": 404,
  "detail": "Событие с идентификатором 002d2439-4516-4aff-aba8-5069eb9110a7 не найдено!",
  "instance": "/events/002d2439-4516-4aff-aba8-5069eb9110a7",
  "traceId": "00-6f1c0a9d3c2b4e5f8a7d9c1e2f3a4b5c-6a7b8c9d0e1f2a3b-00"
}
```

За обработку ошибок отвечают:

- `ExceptionHandlingMiddleware` — перехватывает необработанные исключения и преобразует их в `ProblemDetails` (400/404/500), логирует ошибки через `ILogger`;
- `ProblemDetailsMapper` — единый маппинг исключений и статус-кодов в заголовок/описание;
- `ProblemDetailsStatusCodePagesExtensions` (`UseProblemDetailsStatusCodePages`) — оформляет ответы без тела (например, `404` для несуществующего маршрута) в том же формате;
- `builder.Services.AddProblemDetails()` — регистрация стандартного сервиса `ProblemDetails`.

## Валидация

Некорректные входные данные возвращают `400 Bad Request` с телом в формате `ProblemDetails`, например:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Некорректный запрос",
  "status": 400,
  "detail": "Один или несколько параметров не прошли валидацию.",
  "instance": "/events",
  "errors": {
    "EndAt": ["Поле EndAt должно быть позже StartAt!"]
  },
  "traceId": "00-..."
}
```

Правила:
- `title`, `startAt`, `endAt` — обязательные;
- `title` — строка не длиннее 255 символов;
- `startAt` и `endAt` должны содержать часовой пояс (смещение или `Z`);
- `endAt` должно быть позже `startAt` (сравнение выполняется после приведения дат к UTC).

Пример ошибки об отсутствии часового пояса:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Некорректный запрос",
  "status": 400,
  "detail": "Один или несколько параметров не прошли валидацию.",
  "instance": "/events",
  "errors": {
    "StartAt": ["Поле StartAt должно содержать часовой пояс: укажите смещение (например, 2026-11-17T14:00:00+03:00) или суффикс Z (2026-11-17T11:00:00Z)!"]
  },
  "traceId": "00-..."
}
```

## Структура проекта

| Путь | Назначение |
|---|---|
| `SolutionEvents.slnx` | Корневое решение (API + тесты) |
| `EventsApi/Program.cs` | Точка входа, настройка DI, Swagger и middleware |
| `EventsApi/Entities/` | Доменные сущности: `Event`, `Booking`, `BookingStatus` |
| `EventsApi/Dto/` | DTO запросов и ответов, фильтры, пагинация и валидация query-параметров (`EventDto`, `EventResponse`, `EventFilter`, `EventQueryValidator`, `PaginationLimits`, `PaginatedResult`, `BookingRequest`, `BookingResponse`) |
| `EventsApi/DataAccess/` | Хранилище бронирований в памяти: `IBookingStore`, `InMemoryBookingStore` |
| `EventsApi/Endpoints/EventEndpoints.cs` | REST-эндпоинты событий (`/events`) |
| `EventsApi/Endpoints/BookingEndpoints.cs` | REST-эндпоинты бронирований (`POST /events/{id}/book`, `GET /bookings/{id}`) |
| `EventsApi/Services/IEventService.cs` | Интерфейс сервиса событий |
| `EventsApi/Services/EventService.cs` | Реализация сервиса событий: CRUD, фильтрация и пагинация |
| `EventsApi/Services/IBookingService.cs` | Интерфейс сервиса бронирований |
| `EventsApi/Services/BookingService.cs` | Реализация сервиса бронирований: создание, получение, смена статуса |
| `EventsApi/Services/BookingProcessingService.cs` | Фоновый сервис обработки броней (`BackgroundService`) |
| `EventsApi/Services/BookingProcessorOptions.cs` | Настройки опроса и задержки фоновой обработки |
| `EventsApi/Extensions/DateTimeExtensions.cs` | Приведение дат к UTC (`ToUtc`) |
| `EventsApi/Filters/ValidationFilter.cs` | Фильтр валидации входных моделей |
| `EventsApi/Exceptions/` | Исключения `NotFoundException` (→ `404`) и `ValidationException` (→ `400`) |
| `EventsApi/Middleware/` | Глобальная обработка ошибок и формирование `ProblemDetails` |
| `EventsApi/Swagger/LocalizedResponseDescriptionsOperationFilter.cs` | Русскоязычные описания ответов в Swagger |
| `EventService.Tests/` | Юнит- и интеграционные тесты |

> Хранение реализовано в памяти. После перезапуска приложения все события и брони очищаются.
