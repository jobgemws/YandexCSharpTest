using EventsApi.Exceptions;
using EventsApi.Middleware;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты <see cref="ExceptionHandlingMiddleware"/>: маппинг статусов и ветки обработки
/// </summary>
public class ExceptionHandlingMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_UnexpectedException_Returns500WithDetailsInDevelopment()
    {
        var (middleware, context, problemDetails) = Create(
            _ => throw new InvalidOperationException("boom"),
            isDevelopment: true);
        context.Request.Path = "/events";

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var problem = problemDetails.Problems.Should().ContainSingle().Subject;
        problem.Status.Should().Be(StatusCodes.Status500InternalServerError);
        problem.Title.Should().Be("Внутренняя ошибка сервера");
        problem.Detail.Should().Be("boom");
        problem.Instance.Should().Be("/events");
    }

    [Fact]
    public async Task InvokeAsync_UnexpectedException_HidesDetailsInProduction()
    {
        var (middleware, context, problemDetails) = Create(
            _ => throw new InvalidOperationException("boom"),
            isDevelopment: false);

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var problem = problemDetails.Problems.Should().ContainSingle().Subject;
        problem.Detail.Should().Be("Произошла непредвиденная ошибка. Повторите попытку позднее.");
        problem.Detail.Should().NotContain("boom");
    }

    [Fact]
    public async Task InvokeAsync_ValidationException_Returns400WithFieldErrors()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["Title"] = ["Поле Title обязательно для заполнения!"],
        };
        var (middleware, context, problemDetails) = Create(
            _ => throw new ValidationException(errors));
        context.Request.Path = "/events";

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        var problem = problemDetails.Problems.Should().ContainSingle().Subject;
        problem.Title.Should().Be("Некорректный запрос");
        problem.Detail.Should().Be("Один или несколько параметров не прошли валидацию.");
        problem.Instance.Should().Be("/events");
        problem.Should().BeOfType<HttpValidationProblemDetails>()
            .Which.Errors.Should().ContainKey("Title");
    }

    [Fact]
    public async Task InvokeAsync_NotFoundException_Returns404()
    {
        var (middleware, context, problemDetails) = Create(
            _ => throw new NotFoundException("Событие не найдено!"));

        await middleware.InvokeAsync(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        var problem = problemDetails.Problems.Should().ContainSingle().Subject;
        problem.Title.Should().Be("Ресурс не найден");
        problem.Detail.Should().Be("Событие не найдено!");
    }

    [Fact]
    public async Task InvokeAsync_ClientCancelledRequest_DoesNotWriteResponse()
    {
        var (middleware, context, problemDetails) = Create(
            _ => throw new OperationCanceledException());
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        context.RequestAborted = cancellation.Token;

        await middleware.InvokeAsync(context);

        problemDetails.Problems.Should().BeEmpty();
        context.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
    }

    [Fact]
    public async Task InvokeAsync_ResponseAlreadyStarted_RethrowsException()
    {
        var (middleware, context, problemDetails) = Create(
            _ => throw new InvalidOperationException("boom"));
        context.Features.Set<IHttpResponseFeature>(new AlreadyStartedResponseFeature());

        Func<Task> act = () => middleware.InvokeAsync(context);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
        problemDetails.Problems.Should().BeEmpty();
    }

    private static (
        ExceptionHandlingMiddleware Middleware,
        DefaultHttpContext Context,
        CapturingProblemDetailsService ProblemDetails) Create(
        RequestDelegate next,
        bool isDevelopment = true)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var problemDetails = new CapturingProblemDetailsService();

        var middleware = new ExceptionHandlingMiddleware(
            next,
            problemDetails,
            NullLogger<ExceptionHandlingMiddleware>.Instance,
            new FakeHostEnvironment(isDevelopment));

        return (middleware, context, problemDetails);
    }

    private sealed class FakeHostEnvironment(bool isDevelopment) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } =
            isDevelopment ? Environments.Development : Environments.Production;

        public string ApplicationName { get; set; } = "EventsApi.Tests";

        public string ContentRootPath { get; set; } = string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public List<ProblemDetails> Problems { get; } = [];

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Problems.Add(context.ProblemDetails);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class AlreadyStartedResponseFeature : IHttpResponseFeature
    {
        public int StatusCode { get; set; } = StatusCodes.Status200OK;

        public string? ReasonPhrase { get; set; }

        public IHeaderDictionary Headers { get; set; } = new HeaderDictionary();

        public Stream Body { get; set; } = Stream.Null;

        public bool HasStarted => true;

        public void OnStarting(Func<object, Task> callback, object state)
        {
        }

        public void OnCompleted(Func<object, Task> callback, object state)
        {
        }
    }
}
