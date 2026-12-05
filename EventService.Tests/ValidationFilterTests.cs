using EventsApi.Filters;
using EventsApi.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace EventsApi.Tests;

/// <summary>
/// Тесты <see cref="ValidationFilter{T}"/> для случаев, недостижимых через HTTP-биндинг
/// </summary>
public class ValidationFilterTests
{
    [Fact]
    public async Task InvokeAsync_MissingBody_Returns400AndDoesNotCallNext()
    {
        var filter = new ValidationFilter<EventDto>();
        var context = new FakeInvocationContext(new DefaultHttpContext(), [null]);

        var result = await filter.InvokeAsync(
            context,
            _ => throw new InvalidOperationException("При отсутствии тела следующий делегат вызываться не должен."));

        result.Should().BeAssignableTo<IStatusCodeHttpResult>()
            .Which.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
    }

    private sealed class FakeInvocationContext : EndpointFilterInvocationContext
    {
        public FakeInvocationContext(HttpContext httpContext, params object?[] arguments)
        {
            HttpContext = httpContext;
            Arguments = arguments;
        }

        public override HttpContext HttpContext { get; }

        public override IList<object?> Arguments { get; }

        public override T GetArgument<T>(int index) => (T)Arguments[index]!;
    }
}
