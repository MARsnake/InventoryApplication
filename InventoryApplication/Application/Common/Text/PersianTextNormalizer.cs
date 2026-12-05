using System.Text;

namespace InventoryApplication.Application.Common.Text;

/// <summary>
/// نرمال‌سازی متن و ارقام فارسی/عربی برای جستجوی دقیق و یکسان در دیتابیس.
/// </summary>
public static class PersianTextNormalizer
{
    private const char Tatweel = '\u0640';            // کشیده (ـ)
    private const char LeftToRightMark = '\u200E';    // کاراکتر جهت‌دهی چپ‌به‌راست
    private const char RightToLeftMark = '\u200F';    // کاراکتر جهت‌دهی راست‌به‌چپ
    private const char ZeroWidthNonJoiner = '\u200C'; // نیم‌فاصله

    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var builder = new StringBuilder(input.Length);
        var previousWasSpace = true;

        foreach (var ch in input)
        {
            // حذف کشیده و کاراکترهای جهت‌دهی نامرئی متن
            if (ch is Tatweel or LeftToRightMark or RightToLeftMark)
                continue;

            // تبدیل نیم‌فاصله و فاصله‌های مختلف به یک فاصله معمولی
            if (ch == ZeroWidthNonJoiner || char.IsWhiteSpace(ch))
            {
                if (!previousWasSpace)
                {
                    builder.Append(' ');
                    previousWasSpace = true;
                }

                continue;
            }

            var normalizedChar = ch switch
            {
                'ي' or 'ى' => 'ی',          // ی عربی و الف مقصوره به ی فارسی
                'ك' => 'ک',                 // ک عربی به ک فارسی
                'ة' or 'ۀ' => 'ه',          // تاء مربوطه و هاء همزه‌دار به ه
                'أ' or 'إ' or 'آ' => 'ا',   // الف همزه‌دار و آ به ا

                // تبدیل ارقام فارسی به انگلیسی
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),

                // تبدیل ارقام عربی به انگلیسی
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),

                _ => char.ToLowerInvariant(ch)
            };

            builder.Append(normalizedChar);
            previousWasSpace = false;
        }

        // حذف فاصله اضافی انتهای متن
        if (builder.Length > 0 && builder[^1] == ' ')
            builder.Length--;

        return builder.ToString();
    }

    public static string NormalizeDigits(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var builder = new StringBuilder(input.Length);

        foreach (var ch in input)
        {
            var converted = ch switch
            {
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                _ => ch
            };

            builder.Append(converted);
        }

        return builder.ToString();
    }
}
