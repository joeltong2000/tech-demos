using TechDemos.JdeHelpers;

namespace TechDemos.JdeHelpers.Tests;

public class JdeDocumentKeyTests
{
    [Fact]
    public void ToCanonical_uppercases_and_joins()
    {
        var key = new JdeDocumentKey("00001", "so", 12345);
        Assert.Equal("00001|SO|12345", key.ToCanonical());
    }

    [Fact]
    public void Parse_round_trips()
    {
        var parsed = JdeDocumentKey.Parse("00001|SO|99");
        Assert.Equal("00001", parsed.Company);
        Assert.Equal("SO", parsed.DocumentType);
        Assert.Equal(99, parsed.DocumentNumber);
        Assert.Equal("00001|SO|99", parsed.ToCanonical());
    }

    [Theory]
    [InlineData("")]
    [InlineData("only-one")]
    [InlineData("A|B")]
    [InlineData("A|B|x")]
    public void Parse_rejects_invalid(string input)
    {
        Assert.ThrowsAny<Exception>(() => JdeDocumentKey.Parse(input));
    }
}
