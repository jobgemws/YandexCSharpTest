using EventsApi.Dto;
using EventsApi.Entities;
using EventsApi.Services;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты успешных сценариев работы <see cref="EventService"/>
/// </summary>
public class EventServiceTests
{
    private static DateTime At(int day, int hour = 9) =>
        new(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

    // ---------- CRUD ----------

    [Fact]
    public async Task CreateAsync_ValidData_ReturnsEventWithGeneratedIdAndStoresIt()
    {
        var service = new EventService();
        var dto = TestData.CreateDto(title: "Планирование", description: "Спринт");

        var created = await service.CreateAsync(dto);

        created.Id.Should().NotBe(Guid.Empty);
        created.Title.Should().Be(dto.Title);
        created.Description.Should().Be(dto.Description);
        created.StartAt.Should().Be(dto.StartAt!.Value);
        created.EndAt.Should().Be(dto.EndAt!.Value);
        created.StartAt.Kind.Should().Be(DateTimeKind.Utc);

        var stored = await service.GetByIdAsync(created.Id);
        stored.Should().NotBeNull();
        stored!.Id.Should().Be(created.Id);
        stored.Title.Should().Be(created.Title);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllEventsSortedByStart()
    {
        var service = new EventService();
        await service.CreateAsync(TestData.CreateDto("Второе", startAt: At(18)));
        await service.CreateAsync(TestData.CreateDto("Третье", startAt: At(19)));
        await service.CreateAsync(TestData.CreateDto("Первое", startAt: At(17)));

        var result = await service.GetAllAsync();

        result.TotalCount.Should().Be(3);
        result.Items.Select(e => e.Title).Should().Equal("Первое", "Второе", "Третье");
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsEvent()
    {
        var service = new EventService();
        var created = await service.CreateAsync(TestData.CreateDto("Дейлик"));

        var found = await service.GetByIdAsync(created.Id);

        found.Should().NotBeNull();
        found!.Id.Should().Be(created.Id);
        found.Title.Should().Be(created.Title);
    }

    [Fact]
    public async Task UpdateAsync_ExistingEvent_UpdatesAllFields()
    {
        var service = new EventService();
        var created = await service.CreateAsync(TestData.CreateDto("Старое название"));

        var updateDto = TestData.CreateDto(
            title: "Новое название",
            description: "Новое описание",
            startAt: At(20, 10),
            endAt: At(20, 12));

        var updated = await service.UpdateAsync(created.Id, updateDto);

        updated.Should().NotBeNull();
        updated!.Id.Should().Be(created.Id);
        updated.Title.Should().Be("Новое название");
        updated.Description.Should().Be("Новое описание");
        updated.StartAt.Should().Be(At(20, 10));
        updated.EndAt.Should().Be(At(20, 12));

        var stored = await service.GetByIdAsync(created.Id);
        stored.Should().NotBeNull();
        stored!.Title.Should().Be("Новое название");
    }

    [Fact]
    public async Task DeleteAsync_ExistingEvent_RemovesIt()
    {
        var service = new EventService();
        var created = await service.CreateAsync(TestData.CreateDto());

        var deleted = await service.DeleteAsync(created.Id);

        deleted.Should().BeTrue();
        (await service.GetByIdAsync(created.Id)).Should().BeNull();
        (await service.DeleteAsync(created.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task GetAllAsync_AfterDeletingEvent_ExcludesDeletedEventFromItemsAndTotal()
    {
        // Arrange
        var service = new EventService();
        var kept = await service.CreateAsync(TestData.CreateDto("Оставить", startAt: At(17)));
        var removed = await service.CreateAsync(TestData.CreateDto("Удалить", startAt: At(18)));
        (await service.DeleteAsync(removed.Id)).Should().BeTrue();

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle().Which.Id.Should().Be(kept.Id);
    }

    [Fact]
    public async Task UpdateAsync_DeletedEvent_ReturnsNullAndDoesNotRestoreIt()
    {
        // Arrange
        var service = new EventService();
        var created = await service.CreateAsync(TestData.CreateDto("Удалённое"));
        (await service.DeleteAsync(created.Id)).Should().BeTrue();

        // Act
        var updated = await service.UpdateAsync(created.Id, TestData.CreateDto("Восстановленное"));

        // Assert
        updated.Should().BeNull();
        (await service.GetByIdAsync(created.Id)).Should().BeNull();
        (await service.GetAllAsync()).Items.Should().BeEmpty();
    }

    // ---------- Фильтрация ----------

    private static async Task<EventService> CreateServiceWithThreeDailyEventsAsync()
    {
        var service = new EventService();
        await service.CreateAsync(TestData.CreateDto("Daily Standup", startAt: At(17), endAt: At(17, 10)));
        await service.CreateAsync(TestData.CreateDto("Daily planning", startAt: At(18), endAt: At(18, 10)));
        await service.CreateAsync(TestData.CreateDto("Retrospective", startAt: At(19), endAt: At(19, 10)));
        return service;
    }

    [Theory]
    [InlineData("daily", 2)]
    [InlineData("DAILY", 2)]
    [InlineData("DaiLy", 2)]
    [InlineData("stand", 1)]
    [InlineData("plan", 1)]
    [InlineData("не найдено", 0)]
    public async Task GetAllAsync_FilterByTitle_IsCaseInsensitiveAndPartial(string title, int expectedCount)
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        var result = await service.GetAllAsync(new EventFilter { Title = title });

        result.TotalCount.Should().Be(expectedCount);
        result.Items
            .Where(e => !e.Title.Contains(title, StringComparison.OrdinalIgnoreCase))
            .Should().BeEmpty();
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    public async Task GetAllAsync_FilterByTitle_IgnoresBlankTitle(string title)
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        var result = await service.GetAllAsync(new EventFilter { Title = title });

        result.TotalCount.Should().Be(3);
    }

    [Fact]
    public async Task GetAllAsync_FilterByFrom_ReturnsEventsStartingNotEarlierThanBoundary()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        // Граница совпадает с началом события 18-го числа и включает его
        var result = await service.GetAllAsync(new EventFilter { From = At(18) });

        result.TotalCount.Should().Be(2);
        result.Items.Should().OnlyContain(e => e.StartAt >= At(18));
    }

    [Fact]
    public async Task GetAllAsync_FilterByTo_ReturnsEventsEndingNotLaterThanBoundary()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        // Граница совпадает с окончанием события 18-го числа и включает его
        var result = await service.GetAllAsync(new EventFilter { To = At(18, 10) });

        result.TotalCount.Should().Be(2);
        result.Items.Should().OnlyContain(e => e.EndAt <= At(18, 10));
    }

    [Fact]
    public async Task GetAllAsync_FilterByFromEqualToTo_ReturnsEmptyPage()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        // Равные границы допустимы: from должен быть строго позже to, чтобы считаться ошибкой
        var result = await service.GetAllAsync(new EventFilter { From = At(18), To = At(18) });

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAllAsync_FilterByFrom_LocalDateIsComparedInUtc()
    {
        var service = new EventService();
        var localStart = new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Local);
        await service.CreateAsync(TestData.CreateDto(
            "Локальное событие",
            startAt: localStart,
            endAt: localStart.AddHours(1)));

        // Тот же момент времени, заданный в UTC
        var result = await service.GetAllAsync(new EventFilter { From = localStart.ToUniversalTime() });

        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task GetAllAsync_CombinedFilters_AppliesAllConditionsWithAnd()
    {
        var service = new EventService();
        await service.CreateAsync(TestData.CreateDto("Daily 17", startAt: At(17), endAt: At(17, 10)));
        await service.CreateAsync(TestData.CreateDto("Daily 18", startAt: At(18), endAt: At(18, 10)));
        await service.CreateAsync(TestData.CreateDto("Retro 18", startAt: At(18, 11), endAt: At(18, 12)));
        await service.CreateAsync(TestData.CreateDto("Daily 19", startAt: At(19), endAt: At(19, 10)));

        var result = await service.GetAllAsync(new EventFilter
        {
            Title = "daily",
            From = At(18),
            To = At(18, 23),
        });

        var item = result.Items.Should().ContainSingle().Subject;
        item.Title.Should().Be("Daily 18");
    }

    [Fact]
    public async Task GetAllAsync_FilterByTitleAndTo_AppliesBothConditions()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        var result = await service.GetAllAsync(new EventFilter
        {
            Title = "daily",
            To = At(17, 23),
        });

        var item = result.Items.Should().ContainSingle().Subject;
        item.Title.Should().Be("Daily Standup");
    }

    [Fact]
    public async Task GetAllAsync_FilterByFromAndTo_AppliesBothConditions()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        var result = await service.GetAllAsync(new EventFilter
        {
            From = At(18),
            To = At(18, 23),
        });

        var item = result.Items.Should().ContainSingle().Subject;
        item.Title.Should().Be("Daily planning");
    }

    // ---------- Пагинация ----------

    private static async Task<EventService> CreateServiceWith12EventsAsync()
    {
        var service = new EventService();

        for (var i = 0; i < 12; i++)
        {
            await service.CreateAsync(TestData.CreateDto(
                $"Событие {i:D2}",
                startAt: At(17).AddDays(i),
                endAt: At(17).AddDays(i).AddHours(1)));
        }

        return service;
    }

    [Fact]
    public async Task GetAllAsync_DefaultPagination_ReturnsFirstTenOfTwelve()
    {
        var service = await CreateServiceWith12EventsAsync();

        var result = await service.GetAllAsync();

        result.TotalCount.Should().Be(12);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.Count.Should().Be(10);
        result.Items[0].Title.Should().Be("Событие 00");
        result.Items[^1].Title.Should().Be("Событие 09");
    }

    [Fact]
    public async Task GetAllAsync_SecondPage_ReturnsRemainingEvents()
    {
        var service = await CreateServiceWith12EventsAsync();

        var result = await service.GetAllAsync(page: 2, pageSize: 10);

        result.TotalCount.Should().Be(12);
        result.Page.Should().Be(2);
        result.Count.Should().Be(2);
        result.Items[0].Title.Should().Be("Событие 10");
        result.Items[1].Title.Should().Be("Событие 11");
    }

    [Fact]
    public async Task GetAllAsync_CustomPageSize_ReturnsRequestedSlice()
    {
        var service = await CreateServiceWith12EventsAsync();

        var result = await service.GetAllAsync(page: 2, pageSize: 5);

        result.TotalCount.Should().Be(12);
        result.Count.Should().Be(5);
        result.Items[0].Title.Should().Be("Событие 05");
        result.Items[^1].Title.Should().Be("Событие 09");
    }

    [Fact]
    public async Task GetAllAsync_PagePastEnd_ReturnsEmptyItemsButTotalCount()
    {
        var service = await CreateServiceWith12EventsAsync();

        var result = await service.GetAllAsync(page: 4, pageSize: 5);

        result.TotalCount.Should().Be(12);
        result.Items.Should().BeEmpty();
        result.Count.Should().Be(0);
    }

    [Fact]
    public async Task GetAllAsync_PaginationAfterFilter_UsesFilteredTotal()
    {
        var service = await CreateServiceWithThreeDailyEventsAsync();

        var result = await service.GetAllAsync(new EventFilter { Title = "daily" }, page: 1, pageSize: 1);

        result.TotalCount.Should().Be(2);
        result.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task GetAllAsync_AfterDeletingEventOnFirstPage_ShiftsRemainingPages()
    {
        // Arrange
        var service = await CreateServiceWith12EventsAsync();
        var all = await service.GetAllAsync(pageSize: PaginationLimits.MaxPageSize);
        var firstId = all.Items[0].Id;
        (await service.DeleteAsync(firstId)).Should().BeTrue();

        // Act
        var firstPage = await service.GetAllAsync(page: 1, pageSize: 10);
        var secondPage = await service.GetAllAsync(page: 2, pageSize: 10);

        // Assert
        firstPage.TotalCount.Should().Be(11);
        firstPage.Items.Should().HaveCount(10);
        firstPage.Items.Should().NotContain(e => e.Id == firstId);
        firstPage.Items[0].Title.Should().Be("Событие 01");
        firstPage.Items[^1].Title.Should().Be("Событие 10");

        secondPage.TotalCount.Should().Be(11);
        secondPage.Items.Should().ContainSingle().Which.Title.Should().Be("Событие 11");
    }
}
