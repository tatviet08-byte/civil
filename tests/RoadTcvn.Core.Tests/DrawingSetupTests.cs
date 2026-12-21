using RoadTcvn.Core.Standards;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class DrawingSetupTests
{
    [Fact]
    public void Embedded_setup_is_valid()
    {
        var setup = DrawingSetup.Load();
        Assert.NotEmpty(setup.Layers);
        Assert.NotEmpty(setup.TextStyles);
        Assert.Empty(setup.Validate());
    }

    [Fact]
    public void Validate_reports_duplicates_and_bad_values()
    {
        var setup = DrawingSetup.FromJson(@"{ ""layers"": [
            { ""name"": ""A"", ""color"": 300, ""lineweight"": 25 },
            { ""name"": ""a"", ""color"": 1, ""lineweight"": 27 } ] }");
        var errors = setup.Validate();
        Assert.Equal(3, errors.Count);
    }
}
