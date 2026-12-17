using EventsApi.Exceptions;
using EventsApi.Dto;
using EventsApi.Entities;
using EventsApi.Services;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты неуспешных сценариев и граничных значений работы <see cref="EventService"/>
/// </summary>
public class EventServiceValidationTests
{
    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        var service = new EventService();

        var result = await service.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_NonExistingId_ReturnsNull()
    {
        var service = new EventService();

        var result = await service.UpdateAsync(Guid.NewGuid(), TestData.CreateDto());

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_WithoutTitle_ThrowsValidationExceptionAndStoresNothing()
    {
        var service = new EventService();
        var invalidDto = TestData.CreateDto(title: null);

        Func<Task> act = () => service.CreateAsync(invalidDto);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;

        exception.Message.Should().Contain("Title");
        exception.Errors.Should().ContainKey("Title")
            .WhoseValue.Should().ContainSingle()
            .Which.Should().Contain("Title");

        var all = await service.GetAllAsync();
        all.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_WithoutDates_ThrowsValidationException()
    {
        var service = new EventService();
        var invalidDto = TestData.CreateDto();
        invalidDto.StartAt = null;
        invalidDto.EndAt = null;

        Func<Task> act = () => service.CreateAsync(invalidDto);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task CreateAsync_EndAtBeforeStartAt_ThrowsValidationException()
    {
        var service = new EventService();
        var invalidDto = TestData.CreateDto(
            startAt: new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc),
            endAt: new DateTime(2026, 11, 17, 11, 0, 0, DateTimeKind.Utc));

        Func<Task> act = () => service.CreateAsync(invalidDto);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*EndAt*позже StartAt*");
    }

    [Fact]
    public async Task CreateAsync_StartEqualsEnd_ThrowsValidationException()
    {
        var service = new EventService();
        var start = new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc);
        var invalidDto = TestData.CreateDto(startAt: start, endAt: start);

        Func<Task> act = () => service.CreateAsync(invalidDto);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*EndAt*позже StartAt*");
    }

    [Fact]
    public async Task CreateAsync_DateWithoutTimeZone_ThrowsValidationException()
    {
        var service = new EventService();
        var invalidDto = TestData.CreateDto(
            startAt: new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Unspecified),
            endAt: new DateTime(2026, 11, 17, 10, 0, 0, DateTimeKind.Unspecified));

        Func<Task> act = () => service.CreateAsync(invalidDto);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*часовой пояс*");
    }

    [Fact]
    public async Task CreateAsync_TitleOfMaxLength_IsAccepted()
    {
        var service = new EventService();
        var title = new string('a', 255);

        var created = await service.CreateAsync(TestData.CreateDto(title: title));

        created.Title.Should().Be(title);
        created.Title.Should().HaveLength(255);
    }

    [Fact]
    public async Task CreateAsync_TitleLongerThanMaxLength_ThrowsValidationException()
    {
        var service = new EventService();
        var invalidDto = TestData.CreateDto(title: new string('a', 256));

        Func<Task> act = () => service.CreateAsync(invalidDto);

        await act.Should().ThrowAsync<ValidationException>()
            .WithMessage("*255*");
    }

    [Theory]
    [InlineData(0, 10, "page")]
    [InlineData(-1, 10, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, -5, "pageSize")]
    [InlineData(1, PaginationLimits.MaxPageSize + 1, "pageSize")]
    public async Task GetAllAsync_InvalidPagination_ThrowsValidationException(
        int page,
        int pageSize,
        string field)
    {
        var service = new EventService();

        Func<Task> act = () => service.GetAllAsync(page: page, pageSize: pageSize);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;
        exception.Errors.Should().ContainKey(field);
    }

    [Fact]
    public async Task GetAllAsync_FromAfterTo_ThrowsValidationException()
    {
        var service = new EventService();
        var filter = new EventFilter
        {
            From = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc),
            To = new DateTime(2026, 11, 19, 9, 0, 0, DateTimeKind.Utc),
        };

        Func<Task> act = () => service.GetAllAsync(filter);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;
        exception.Errors.Should().ContainKey("from");
    }

    [Fact]
    public async Task GetAllAsync_MaxPageSize_IsAccepted()
    {
        var service = new EventService();

        var result = await service.GetAllAsync(pageSize: PaginationLimits.MaxPageSize);

        result.PageSize.Should().Be(PaginationLimits.MaxPageSize);
    }

    [Fact]
    public async Task UpdateAsync_EndAtBeforeStartAt_ThrowsValidationExceptionAndKeepsOldData()
    {
        var service = new EventService();
        var created = await service.CreateAsync(TestData.CreateDto("Событие"));

        var invalidDto = TestData.CreateDto(
            title: "Изменённое событие",
            startAt: new DateTime(2026, 11, 17, 12, 0, 0, DateTimeKind.Utc),
            endAt: new DateTime(2026, 11, 17, 11, 0, 0, DateTimeKind.Utc));

        Func<Task> act = () => service.UpdateAsync(created.Id, invalidDto);

        await act.Should().ThrowAsync<ValidationException>();

        var stored = await service.GetByIdAsync(created.Id);
        stored.Should().NotBeNull();
        stored!.Title.Should().Be(created.Title);
        stored.StartAt.Should().Be(created.StartAt);
        stored.EndAt.Should().Be(created.EndAt);
    }
}
