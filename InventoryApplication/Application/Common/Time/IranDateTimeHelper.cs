using System.Globalization;
using InventoryApplication.Application.Exceptions;

namespace InventoryApplication.Application.Common.Time;

public readonly record struct UtcDateRange(DateTime StartUtc, DateTime EndUtc, bool IsEndExclusive);

public static class IranDateTimeHelper
{
    private static readonly TimeZoneInfo IranTimeZone = ResolveIranTimeZone();
    private static readonly PersianCalendar PersianCalendar = new();

    public static UtcDateRange GetTodayRangeUtc(DateTime? utcNow = null)
    {
        var nowUtc = NormalizeUtc(utcNow ?? DateTime.UtcNow);
        var iranNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, IranTimeZone);

        var startIran = new DateTime(iranNow.Year, iranNow.Month, iranNow.Day, 0, 0, 0, DateTimeKind.Unspecified);
        var endIran = startIran.AddDays(1);

        return new UtcDateRange(
            ToUtcFromIranTime(startIran),
            ToUtcFromIranTime(endIran),
            IsEndExclusive: true);
    }

    public static UtcDateRange GetCurrentPersianMonthRangeUtc(DateTime? utcNow = null)
    {
        var nowUtc = NormalizeUtc(utcNow ?? DateTime.UtcNow);
        var iranNow = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, IranTimeZone);

        var persianYear = PersianCalendar.GetYear(iranNow);
        var persianMonth = PersianCalendar.GetMonth(iranNow);

        var monthStartIran = PersianCalendar.ToDateTime(persianYear, persianMonth, 1, 0, 0, 0, 0);

        var nextYear = persianMonth == 12 ? persianYear + 1 : persianYear;
        var nextMonth = persianMonth == 12 ? 1 : persianMonth + 1;
        var nextMonthStartIran = PersianCalendar.ToDateTime(nextYear, nextMonth, 1, 0, 0, 0, 0);

        return new UtcDateRange(
            ToUtcFromIranTime(monthStartIran),
            ToUtcFromIranTime(nextMonthStartIran),
            IsEndExclusive: true);
    }

    public static UtcDateRange CreateRangeUtc(DateTime fromDate, DateTime toDate)
    {
        if (fromDate == default || toDate == default)
            throw new BusinessRuleException("تاریخ شروع و تاریخ پایان هر دو الزامی هستند.");

        var startUtc = ConvertToUtc(fromDate);
        var rawEndUtc = ConvertToUtc(toDate);

        if (startUtc > rawEndUtc)
            throw new BusinessRuleException("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");

        var (endUtc, isEndExclusive) = GetToUtcBound(toDate);
        return new UtcDateRange(startUtc, endUtc, isEndExclusive);
    }

    public static DateTime ConvertToUtc(DateTime value) => ConvertInputToUtc(value, value.Kind);

    public static DateTime GetFromUtc(DateTime fromDate) => ConvertInputToUtc(fromDate, fromDate.Kind);

    public static (DateTime EndUtc, bool IsExclusive) GetToUtcBound(DateTime toDate)
    {
        if (toDate.TimeOfDay == TimeSpan.Zero)
        {
            var nextDayEndUtc = ConvertInputToUtc(toDate.Date.AddDays(1), toDate.Kind);
            return (nextDayEndUtc, true);
        }

        return (ConvertInputToUtc(toDate, toDate.Kind), false);
    }

    public static void ValidateOptionalRange(DateTime? fromDate, DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && ConvertToUtc(fromDate.Value) > ConvertToUtc(toDate.Value))
            throw new BusinessRuleException("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد.");
    }

    public static DateTime GetIranDayStartUtc(DateTime utcDateTime)
    {
        var normalized = NormalizeUtc(utcDateTime);
        var iranTime = TimeZoneInfo.ConvertTimeFromUtc(normalized, IranTimeZone);
        var dayStartIran = new DateTime(iranTime.Year, iranTime.Month, iranTime.Day, 0, 0, 0, DateTimeKind.Unspecified);
        return ToUtcFromIranTime(dayStartIran);
    }

    public static DateTime GetPersianMonthStartUtc(DateTime utcDateTime)
    {
        var normalized = NormalizeUtc(utcDateTime);
        var iranTime = TimeZoneInfo.ConvertTimeFromUtc(normalized, IranTimeZone);
        var persianYear = PersianCalendar.GetYear(iranTime);
        var persianMonth = PersianCalendar.GetMonth(iranTime);
        var monthStartIran = PersianCalendar.ToDateTime(persianYear, persianMonth, 1, 0, 0, 0, 0);
        return ToUtcFromIranTime(monthStartIran);
    }

    public static string ToPersianDateLabel(DateTime utcDateTime)
    {
        var normalized = NormalizeUtc(utcDateTime);
        var iranTime = TimeZoneInfo.ConvertTimeFromUtc(normalized, IranTimeZone);
        var year = PersianCalendar.GetYear(iranTime);
        var month = PersianCalendar.GetMonth(iranTime);
        var day = PersianCalendar.GetDayOfMonth(iranTime);
        return $"{year:0000}/{month:00}/{day:00}";
    }

    public static string ToPersianYearMonthLabel(DateTime utcDateTime)
    {
        var normalized = NormalizeUtc(utcDateTime);
        var iranTime = TimeZoneInfo.ConvertTimeFromUtc(normalized, IranTimeZone);
        var year = PersianCalendar.GetYear(iranTime);
        var month = PersianCalendar.GetMonth(iranTime);
        return $"{year:0000}/{month:00}";
    }

    private static DateTime ConvertInputToUtc(DateTime value) => ConvertInputToUtc(value, value.Kind);

    private static DateTime ConvertInputToUtc(DateTime value, DateTimeKind kind) => kind switch
    {
        DateTimeKind.Utc => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        DateTimeKind.Local => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime(),
        _ => ToUtcFromIranTime(DateTime.SpecifyKind(value, DateTimeKind.Unspecified))
    };

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static DateTime ToUtcFromIranTime(DateTime unspecifiedIranTime)
    {
        var unspecified = DateTime.SpecifyKind(unspecifiedIranTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, IranTimeZone);
    }

    private static TimeZoneInfo ResolveIranTimeZone()
    {
        if (TimeZoneInfo.TryFindSystemTimeZoneById("Asia/Tehran", out var tehran))
            return tehran;

        if (TimeZoneInfo.TryFindSystemTimeZoneById("Iran Standard Time", out var iran))
            return iran;

        return TimeZoneInfo.CreateCustomTimeZone(
            "Iran Standard Time",
            TimeSpan.FromHours(3.5),
            "Iran Standard Time",
            "Iran Standard Time");
    }
}
