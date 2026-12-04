using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EventsApi.Tests;

/// <summary>
/// Интеграционные тесты HTTP-слоя: валидация параметров, пагинация
/// и единый формат ошибок Problem Details
/// </summary>
public class ApiIntegrationTests
{
    [Fact]
    public async Task GetEvents_WithoutParameters_ReturnsEmptyPageWithMetadata()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/events");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("totalCount").GetInt32().Should().Be(0);
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(10);
        root.GetProperty("count").GetInt32().Should().Be(0);
        root.GetProperty("items").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("/events?page=0", "page")]
    [InlineData("/events?page=-1", "page")]
    [InlineData("/events?pageSize=0", "pageSize")]
    [InlineData("/events?pageSize=-5", "pageSize")]
    [InlineData("/events?pageSize=101", "pageSize")]
    public async Task GetEvents_InvalidPagination_Returns400ProblemDetails(string url, string field)
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("title").GetString().Should().Be("Некорректный запрос");
        root.GetProperty("detail").GetString().Should().NotBeNullOrWhiteSpace();
        root.GetProperty("instance").GetString().Should().Be("/events");
        root.GetProperty("errors").GetProperty(field).GetArrayLength().Should().Be(1);
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetEvents_FromAfterTo_Returns400ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/events?from=2026-11-20T00:00:00Z&to=2026-11-19T00:00:00Z");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("title").GetString().Should().Be("Некорректный запрос");
        root.GetProperty("instance").GetString().Should().Be("/events");
        root.GetProperty("errors").GetProperty("from").GetArrayLength().Should().Be(1);
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetEvents_MaxPageSize_IsAccepted()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/events?pageSize=100");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetEventById_UnknownId_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        var response = await client.GetAsync($"/events/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(404);
        root.GetProperty("title").GetString().Should().Be("Ресурс не найден");
        root.GetProperty("detail").GetString().Should().Contain(id.ToString());
        root.GetProperty("instance").GetString().Should().Be($"/events/{id}");
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetUnknownRoute_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/nope");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(404);
        root.GetProperty("title").GetString().Should().Be("Ресурс не найден");
        root.GetProperty("instance").GetString().Should().Be("/nope");
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetEvents_InvalidDateParameter_Returns400WithLocalizedDetail()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/events?from=notadate");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("title").GetString().Should().Be("Некорректный запрос");
        root.GetProperty("detail").GetString().Should().Contain("Не удалось обработать запрос");
    }

    [Fact]
    public async Task PostEvent_InvalidBody_Returns400ValidationProblem()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var payload = new
        {
            startAt = "2026-11-17T09:00:00Z",
            endAt = "2026-11-17T10:00:00Z",
        };

        var response = await client.PostAsJsonAsync("/events", payload);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(400);
        root.GetProperty("title").GetString().Should().Be("Некорректный запрос");
        root.GetProperty("detail").GetString().Should().NotBeNullOrWhiteSpace();
        root.GetProperty("instance").GetString().Should().Be("/events");
        root.GetProperty("errors").GetProperty("Title").GetArrayLength().Should().Be(1);
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    [Fact]
    public async Task PostEvent_UnsupportedContentType_Returns415ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        using var content = new StringContent("hello", Encoding.UTF8, "text/plain");

        var response = await client.PostAsync("/events", content);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(415);
        root.GetProperty("title").GetString().Should().Be("Неподдерживаемый тип содержимого");
    }

    [Fact]
    public async Task PostToEventId_UnsupportedMethod_Returns405ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        var response = await client.PostAsJsonAsync($"/events/{id}", new { });

        response.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("status").GetInt32().Should().Be(405);
        root.GetProperty("title").GetString().Should().Be("Метод не разрешён");
    }

    [Fact]
    public async Task GetEvents_FilterAndPagination_ReturnsFilteredPage()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        await client.PostAsJsonAsync("/events", new
        {
            title = "Daily A",
            startAt = "2026-11-17T09:00:00Z",
            endAt = "2026-11-17T10:00:00Z",
        });
        await client.PostAsJsonAsync("/events", new
        {
            title = "Daily B",
            startAt = "2026-11-18T09:00:00Z",
            endAt = "2026-11-18T10:00:00Z",
        });
        await client.PostAsJsonAsync("/events", new
        {
            title = "Retro",
            startAt = "2026-11-19T09:00:00Z",
            endAt = "2026-11-19T10:00:00Z",
        });

        var response = await client.GetAsync(
            "/events?title=daily&from=2026-11-18T00:00:00Z&page=1&pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("totalCount").GetInt32().Should().Be(1);
        root.GetProperty("count").GetInt32().Should().Be(1);
        var items = root.GetProperty("items");
        items.GetArrayLength().Should().Be(1);
        items[0].GetProperty("title").GetString().Should().Be("Daily B");
    }

    [Fact]
    public async Task GetEventById_ExistingId_Returns200AndEvent()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = await CreateEventAsync(
            client, "Daily", "2026-11-17T09:00:00Z", "2026-11-17T10:00:00Z");

        var response = await client.GetAsync($"/events/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("id").GetGuid().Should().Be(id);
        json.RootElement.GetProperty("title").GetString().Should().Be("Daily");
    }

    [Fact]
    public async Task PutEvent_ExistingId_Returns200AndUpdatesAllFields()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = await CreateEventAsync(
            client, "Daily", "2026-11-17T09:00:00Z", "2026-11-17T10:00:00Z");

        var update = new
        {
            title = "Updated",
            description = "Новое описание",
            startAt = "2026-11-17T11:00:00Z",
            endAt = "2026-11-17T12:00:00Z",
        };

        var response = await client.PutAsJsonAsync($"/events/{id}", update);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = await ReadJsonAsync(response);
        var root = json.RootElement;
        root.GetProperty("id").GetGuid().Should().Be(id);
        root.GetProperty("title").GetString().Should().Be("Updated");
        root.GetProperty("description").GetString().Should().Be("Новое описание");
        root.GetProperty("startAt").GetDateTimeOffset()
            .Should().Be(DateTimeOffset.Parse("2026-11-17T11:00:00Z"));

        var stored = await client.GetFromJsonAsync<JsonElement>($"/events/{id}");
        stored.GetProperty("title").GetString().Should().Be("Updated");
    }

    [Fact]
    public async Task PutEvent_UnknownId_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();
        var update = new
        {
            title = "Updated",
            startAt = "2026-11-17T11:00:00Z",
            endAt = "2026-11-17T12:00:00Z",
        };

        var response = await client.PutAsJsonAsync($"/events/{id}", update);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        json.RootElement.GetProperty("title").GetString().Should().Be("Ресурс не найден");
    }

    [Fact]
    public async Task DeleteEvent_ExistingId_Returns204AndRemovesEvent()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = await CreateEventAsync(
            client, "Daily", "2026-11-17T09:00:00Z", "2026-11-17T10:00:00Z");

        var response = await client.DeleteAsync($"/events/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getAfterDelete = await client.GetAsync($"/events/{id}");
        getAfterDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteEvent_UnknownId_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        var response = await client.DeleteAsync($"/events/{id}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = await ReadJsonAsync(response);
        json.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        json.RootElement.GetProperty("title").GetString().Should().Be("Ресурс не найден");
    }

    private static async Task<Guid> CreateEventAsync(
        HttpClient client,
        string title,
        string startAt,
        string endAt)
    {
        var response = await client.PostAsJsonAsync("/events", new { title, startAt, endAt });
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var json = await ReadJsonAsync(response);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
