using InventoryApplication.Application.Common.Time;
using InventoryApplication.Application.Exceptions;
using Xunit;

namespace InventoryApplication.Tests.Time;

public class IranDateTimeHelperTests
{
    [Fact]
    public void GetTodayRangeUtc_ConvertsIranDayBoundariesToUtc()
    {
        // 2026-12-12 10:00 UTC => 2026-12-12 13:30 Iran (+03:30)
        var utcNow = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        var range = IranDateTimeHelper.GetTodayRangeUtc(utcNow);

        Assert.True(range.IsEndExclusive);
        Assert.Equal(new DateTime(2026, 12, 11, 20, 30, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 12, 20, 30, 0, DateTimeKind.Utc), range.EndUtc);
    }

    [Fact]
    public void GetTodayRangeUtc_LateNightUtcAfter2030_RollsToNextIranDay()
    {
        // 2026-12-12 21:00 UTC => 2026-12-13 00:30 Iran (+03:30)
        var utcNow = new DateTime(2026, 12, 12, 21, 0, 0, DateTimeKind.Utc);

        var range = IranDateTimeHelper.GetTodayRangeUtc(utcNow);

        Assert.Equal(new DateTime(2026, 12, 12, 20, 30, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 13, 20, 30, 0, DateTimeKind.Utc), range.EndUtc);
    }

    [Fact]
    public void GetCurrentPersianMonthRangeUtc_ReturnsExactPersianMonthBoundaries()
    {
        // 2026-12-12 10:00 UTC => 1405/09/21 (Azar 1405: 2026-11-22 to 2026-12-22 in Iran time)
        var utcNow = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        var range = IranDateTimeHelper.GetCurrentPersianMonthRangeUtc(utcNow);

        Assert.True(range.IsEndExclusive);
        Assert.Equal(new DateTime(2026, 11, 21, 20, 30, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 21, 20, 30, 0, DateTimeKind.Utc), range.EndUtc);
    }

    [Fact]
    public void CreateRangeUtc_DateOnlyInputs_IncludesEntireEndDay()
    {
        var from = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Unspecified);

        var range = IranDateTimeHelper.CreateRangeUtc(from, to);

        Assert.True(range.IsEndExclusive);
        Assert.Equal(new DateTime(2026, 12, 11, 20, 30, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 12, 20, 30, 0, DateTimeKind.Utc), range.EndUtc);
    }

    [Fact]
    public void CreateRangeUtc_WithExplicitTimeOfDay_UsesInclusiveEnd()
    {
        var from = new DateTime(2026, 12, 12, 8, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 12, 12, 18, 30, 0, DateTimeKind.Unspecified);

        var range = IranDateTimeHelper.CreateRangeUtc(from, to);

        Assert.False(range.IsEndExclusive);
        Assert.Equal(new DateTime(2026, 12, 12, 4, 30, 0, DateTimeKind.Utc), range.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 12, 15, 0, 0, DateTimeKind.Utc), range.EndUtc);
    }

    [Fact]
    public void CreateRangeUtc_FromAfterTo_ThrowsBusinessRuleException()
    {
        var from = new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Unspecified);

        Assert.Throws<BusinessRuleException>(() => IranDateTimeHelper.CreateRangeUtc(from, to));
    }

    [Fact]
    public void PersianLabels_FormatCorrectlyInIranTime()
    {
        // 2026-12-12 10:00 UTC => 1405/09/21
        var utc = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        Assert.Equal("1405/09/21", IranDateTimeHelper.ToPersianDateLabel(utc));
        Assert.Equal("1405/09", IranDateTimeHelper.ToPersianYearMonthLabel(utc));
    }

    [Fact]
    public void ValidateOptionalRange_FromAfterTo_ThrowsBusinessRuleException()
    {
        var from = new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified);
        var to = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Unspecified);

        Assert.Throws<BusinessRuleException>(() => IranDateTimeHelper.ValidateOptionalRange(from, to));
    }
}
