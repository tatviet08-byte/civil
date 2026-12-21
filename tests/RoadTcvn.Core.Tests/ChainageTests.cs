using RoadTcvn.Core.Models;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class ChainageTests
{
    [Theory]
    [InlineData("Km1+250.50", 1250.5)]
    [InlineData("km0+000", 0)]
    [InlineData("2+005,25", 2005.25)]
    [InlineData("1250.5", 1250.5)]
    [InlineData("1250,5", 1250.5)]
    public void Parse_accepts_common_formats(string text, double expected)
    {
        Assert.Equal(expected, Chainage.Parse(text), 6);
    }

    [Fact]
    public void Format_round_trips()
    {
        Assert.Equal("Km1+250.50", 1250.5.ToChainageString());
        Assert.Equal("Km0+005.00", 5.0.ToChainageString());
    }
}
