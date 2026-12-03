using EventsApi.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace EventsApi.Tests;

/// <summary>
/// Тесты единого маппинга ошибок в Problem Details
/// </summary>
public class ProblemDetailsMapperTests
{
    [Fact]
    public void MapStatusCode_BadRequest_ReturnsRussianTitle()
    {
        var (title, detail) = ProblemDetailsMapper.MapStatusCode(StatusCodes.Status400BadRequest);

        title.Should().Be("Некорректный запрос");
        detail.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void MapStatusCode_UnmappedStatus_ReturnsGenericDescription()
    {
        var (title, detail) = ProblemDetailsMapper.MapStatusCode(StatusCodes.Status409Conflict);

        title.Should().Be("Ошибка запроса");
        detail.Should().Contain("409");
    }
}
