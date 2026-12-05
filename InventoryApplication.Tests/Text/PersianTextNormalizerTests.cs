using InventoryApplication.Application.Common.Text;
using Xunit;

namespace InventoryApplication.Tests.Text;

public class PersianTextNormalizerTests
{
    [Fact]
    public void Normalize_ArabicAndPersianKafYeh_ShouldProduceSameResult()
    {
        var arabic = PersianTextNormalizer.Normalize("كتاب عربي");
        var persian = PersianTextNormalizer.Normalize("کتاب عربی");

        Assert.Equal(persian, arabic);
        Assert.Equal("کتاب عربی", arabic);
    }

    [Fact]
    public void Normalize_HeWithYehAbove_ShouldEqualRegularHe()
    {
        var withYehAbove = PersianTextNormalizer.Normalize("خانۀ ابزار");
        var regularHe = PersianTextNormalizer.Normalize("خانه ابزار");

        Assert.Equal(regularHe, withYehAbove);
        Assert.Equal("خانه ابزار", withYehAbove);
    }

    [Fact]
    public void Normalize_ZeroWidthNonJoiner_ShouldBeReplacedWithSpace()
    {
        var result = PersianTextNormalizer.Normalize("می\u200Cخواهم   چسب\u200C۱۲۳");

        Assert.Equal("می خواهم چسب 123", result);
    }

    [Theory]
    [InlineData("۱۲۳", "123")]
    [InlineData("٠١٢", "012")]
    [InlineData("123", "123")]
    [InlineData("مدل ۴۵-٦٧", "مدل 45-67")]
    public void NormalizeDigits_PersianArabicAndLatinDigits_ShouldConvertToLatin(string input, string expected)
    {
        var result = PersianTextNormalizer.NormalizeDigits(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t\r\n  ")]
    public void Normalize_NullOrWhitespace_ShouldReturnEmptyString(string? input)
    {
        var result = PersianTextNormalizer.Normalize(input);

        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void EscapeLikePattern_SpecialWildcards_ShouldEscapeBackslashPercentAndUnderscore()
    {
        var result = LikeHelper.EscapeLikePattern(@"50%_\");

        Assert.Equal(@"50\%\_\\", result);
    }
}
