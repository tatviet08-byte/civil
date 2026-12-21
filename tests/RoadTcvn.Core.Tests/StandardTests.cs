using RoadTcvn.Core.Standards;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class StandardTests
{
    private static readonly DesignStandard Tcvn4054 = DesignStandard.LoadEmbedded("tcvn4054-2005");

    [Fact]
    public void Embedded_standard_loads()
    {
        Assert.Equal("TCVN 4054:2005", Tcvn4054.Code);
        Assert.NotEmpty(Tcvn4054.DesignSpeeds);
    }

    [Fact]
    public void Radius_check_grades_error_warning_ok()
    {
        var c = new AlignmentChecker(Tcvn4054, 60);
        Assert.Equal(Severity.Error, c.CheckRadius(100).Severity);
        Assert.Equal(Severity.Warning, c.CheckRadius(200).Severity);
        Assert.Equal(Severity.Ok, c.CheckRadius(300).Severity);
    }

    [Fact]
    public void Grade_check_uses_absolute_value()
    {
        var c = new AlignmentChecker(Tcvn4054, 60);
        Assert.Equal(Severity.Error, c.CheckGrade(-7).Severity);
        Assert.Equal(Severity.Ok, c.CheckGrade(5.5).Severity);
    }
}
