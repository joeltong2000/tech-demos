using TechDemos.JdeHelpers;

namespace TechDemos.JdeHelpers.Tests;

public class JdeBatchNumberTests
{
    [Fact]
    public void Format_zero_pads_eight_digits()
    {
        Assert.Equal("00000042", JdeBatchNumber.Format(42));
        Assert.Equal("00000000", JdeBatchNumber.Format(0));
    }

    [Fact]
    public void TryParse_accepts_numeric_strings()
    {
        Assert.True(JdeBatchNumber.TryParse("00000042", out var n));
        Assert.Equal(42, n);
    }

    [Fact]
    public void Format_rejects_overflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => JdeBatchNumber.Format(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => JdeBatchNumber.Format(100_000_000));
    }
}
