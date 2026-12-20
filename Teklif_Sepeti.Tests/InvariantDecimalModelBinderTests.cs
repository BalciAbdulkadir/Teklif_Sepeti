using Teklif_Sepeti.Infrastructure;

namespace Teklif_Sepeti.Tests;

public class InvariantDecimalModelBinderTests
{
    [Theory]
    [InlineData("12.50", 12.50)]
    [InlineData("12,50", 12.50)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("1000", 1000)]
    [InlineData("0.01", 0.01)]
    public void Ondalik_sayilar_kulturden_bagimsiz_okunur(string raw, double expected)
    {
        Assert.True(InvariantDecimalModelBinder.TryParse(raw, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Fact]
    public void Gecersiz_metin_okunmaz() => Assert.False(InvariantDecimalModelBinder.TryParse("abc", out _));
}
