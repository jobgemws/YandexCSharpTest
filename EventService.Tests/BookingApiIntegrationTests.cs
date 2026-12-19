using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using EventsApi.Services;

namespace EventsApi.Tests;

/// <summary>
/// Интеграционные тесты HTTP-слоя бронирований
/// </summary>
public class BookingApiIntegrationTests
{
    private static async Task<Guid> CreateEventAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/events", new
        {
            title = "Дейлик",
            startAt = "2026-11-17T11:00:00Z",
            endAt = "2026-11-17T12:00:00Z",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task PostBook_ExistingEvent_Returns202WithBookingAndLocation()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var eventId = await CreateEventAsync(client);

        var response = await client.PostAsync($"/events/{eventId}/book", null);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        var bookingId = root.GetProperty("id").GetGuid();
        root.GetProperty("eventId").GetGuid().Should().Be(eventId);
        root.GetProperty("status").GetString().Should().Be("Pending");
        root.GetProperty("createdAt").GetDateTime().Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));

        response.Headers.Location.Should().Be(new Uri($"/bookings/{bookingId}", UriKind.Relative));
    }

    [Fact]
    public async Task PostBook_UnknownEvent_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var eventId = Guid.NewGuid();

        var response = await client.PostAsync($"/events/{eventId}/book", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        json.RootElement.GetProperty("instance").GetString().Should().Be($"/events/{eventId}/book");
    }

    [Fact]
    public async Task GetBooking_ExistingBooking_Returns200WithBooking()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var eventId = await CreateEventAsync(client);
        var bookResponse = await client.PostAsync($"/events/{eventId}/book", null);
        using var createdJson = JsonDocument.Parse(await bookResponse.Content.ReadAsStringAsync());
        var bookingId = createdJson.RootElement.GetProperty("id").GetGuid();

        var response = await client.GetAsync($"/bookings/{bookingId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        root.GetProperty("id").GetGuid().Should().Be(bookingId);
        root.GetProperty("eventId").GetGuid().Should().Be(eventId);
        root.GetProperty("status").GetString().Should().Be("Pending");
    }

    [Fact]
    public async Task GetBooking_UnknownBooking_Returns404ProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var bookingId = Guid.NewGuid();

        var response = await client.GetAsync($"/bookings/{bookingId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("status").GetInt32().Should().Be(404);
        json.RootElement.GetProperty("instance").GetString().Should().Be($"/bookings/{bookingId}");
    }

    [Fact]
    public async Task PostBook_AfterBackgroundProcessing_StatusBecomesConfirmed()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.Configure<BookingProcessorOptions>(options =>
                {
                    options.PollingInterval = TimeSpan.FromMilliseconds(50);
                    options.ProcessingDelay = TimeSpan.FromMilliseconds(100);
                })));
        using var client = factory.CreateClient();
        var eventId = await CreateEventAsync(client);

        var bookResponse = await client.PostAsync($"/events/{eventId}/book", null);
        using var createdJson = JsonDocument.Parse(await bookResponse.Content.ReadAsStringAsync());
        var bookingId = createdJson.RootElement.GetProperty("id").GetGuid();

        string? status = null;
        JsonElement root = default;

        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            var response = await client.GetAsync($"/bookings/{bookingId}");
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            root = json.RootElement.Clone();
            status = root.GetProperty("status").GetString();

            if (status == "Confirmed")
            {
                break;
            }

            await Task.Delay(50);
        }

        status.Should().Be("Confirmed");
        root.GetProperty("processedAt").ValueKind.Should().Be(JsonValueKind.String);
    }

    [Fact]
    public async Task SwaggerJson_ContainsBookingEndpoints()
    {
        await using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = json.RootElement.GetProperty("paths");
        paths.TryGetProperty("/events/{id}/book", out var bookPath).Should().BeTrue();
        bookPath.TryGetProperty("post", out _).Should().BeTrue();
        paths.TryGetProperty("/bookings/{id}", out var bookingPath).Should().BeTrue();
        bookingPath.TryGetProperty("get", out _).Should().BeTrue();
    }
}
