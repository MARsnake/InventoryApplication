using System.Text;

namespace InventoryApplication.Application.Common.Text;

/// <summary>
/// ایمن‌سازی الگوی LIKE/ILIKE در PostgreSQL برای جلوگیری از تداخل کاراکترهای Wildcard.
/// </summary>
public static class LikeHelper
{
    public const string EscapeCharacter = @"\";

    public static string EscapeLikePattern(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        var builder = new StringBuilder(input.Length + 4);

        foreach (var ch in input)
        {
            if (ch is '\\' or '%' or '_')
                builder.Append('\\');

            builder.Append(ch);
        }

        return builder.ToString();
    }
}
