using System.Text;

namespace InventoryApplication.Application.Common.Text;

/// <summary>
/// نرمال‌سازی متن و ارقام فارسی/عربی برای جستجوی دقیق و یکسان در دیتابیس.
/// </summary>
public static class PersianTextNormalizer
{
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var builder = new StringBuilder(input.Length);
        var previousWasSpace = true;

        foreach (var ch in input)
        {
            if (ch is '\u0640' or '\u200E' or '\u200F')
                continue;

            if (ch == '\u200C' || char.IsWhiteSpace(ch))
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
                '\u064A' or '\u0649' => '\u06CC', // ي و ى -> ی
                '\u0643' => '\u06A9',             // ك -> ک
                '\u0629' or '\u06C0' => '\u0647', // ة و ۀ -> ه
                '\u0623' or '\u0625' or '\u0622' => '\u0627', // أ، إ، آ -> ا
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
                _ => char.ToLowerInvariant(ch)
            };

            builder.Append(normalizedChar);
            previousWasSpace = false;
        }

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
                >= '\u06F0' and <= '\u06F9' => (char)('0' + (ch - '\u06F0')),
                >= '\u0660' and <= '\u0669' => (char)('0' + (ch - '\u0660')),
                _ => ch
            };

            builder.Append(converted);
        }

        return builder.ToString();
    }
}
