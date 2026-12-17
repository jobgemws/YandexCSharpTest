using EventsApi.Extensions;
using FluentAssertions;

namespace EventsApi.Tests;

/// <summary>
/// Тесты приведения дат к UTC
/// </summary>
public class DateTimeExtensionsTests
{
    [Fact]
    public void ToUtc_UtcDate_ReturnsSameValue()
    {
        var value = new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc);

        var utc = value.ToUtc();

        utc.Should().Be(value);
        utc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void ToUtc_UnspecifiedDate_IsTreatedAsUtc()
    {
        var value = new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Unspecified);

        var utc = value.ToUtc();

        utc.Should().Be(new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc));
        utc.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void ToUtc_LocalDate_ConvertsToSameInstant()
    {
        var value = new DateTime(2026, 11, 17, 9, 0, 0, DateTimeKind.Local);

        var utc = value.ToUtc();

        utc.Should().Be(value.ToUniversalTime());
        utc.Kind.Should().Be(DateTimeKind.Utc);
    }
}
