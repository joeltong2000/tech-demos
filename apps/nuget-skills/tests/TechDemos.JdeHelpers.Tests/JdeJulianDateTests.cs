using TechDemos.JdeHelpers;

namespace TechDemos.JdeHelpers.Tests;

public class JdeJulianDateTests
{
    [Theory]
    [InlineData(2026, 11, 30, 126334)]
    [InlineData(2000, 1, 1, 100001)]
    [InlineData(1999, 12, 31, 99365)]
    [InlineData(1900, 1, 1, 000001)]
    public void ToJulian_known_values(int year, int month, int day, int expected)
    {
        var julian = JdeJulianDate.ToJulian(new DateOnly(year, month, day));
        Assert.Equal(expected, julian);
    }

    [Fact]
    public void FromJulian_round_trips()
    {
        var original = new DateOnly(2024, 2, 29);
        var julian = JdeJulianDate.ToJulian(original);
        Assert.Equal(original, JdeJulianDate.FromJulian(julian));
    }

    [Fact]
    public void Format_zero_pads_to_six_digits()
    {
        Assert.Equal("000001", JdeJulianDate.Format(1));
        Assert.Equal("126334", JdeJulianDate.Format(126334));
    }

    [Fact]
    public void ToJulian_rejects_unsupported_years()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => JdeJulianDate.ToJulian(new DateOnly(1899, 12, 31)));
        Assert.Throws<ArgumentOutOfRangeException>(() => JdeJulianDate.ToJulian(new DateOnly(2100, 1, 1)));
    }
}
