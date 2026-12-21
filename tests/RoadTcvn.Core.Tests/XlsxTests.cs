using System;
using System.IO;
using RoadTcvn.Core.Import;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class XlsxTests
{
    private static readonly string Fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "so-lieu-mau.xlsx");

    [Fact]
    public void Lists_sheet_names()
    {
        using var s = File.OpenRead(Fixture);
        Assert.Equal(new[] { "TracDoc", "TracNgang" }, XlsxTable.SheetNames(s));
    }

    [Fact]
    public void Reads_profile_from_first_sheet_with_vietnamese_header()
    {
        var stations = new ProfileTextReader().Read(Fixture);
        Assert.Equal(3, stations.Count);
        Assert.Equal("C1", stations[1].Name);
        Assert.Equal(25.5, stations[1].Chainage, 6);
        Assert.Equal(12.75, stations[1].GroundElevation, 6);
        Assert.Equal(100, stations[2].Chainage, 6);
    }

    [Fact]
    public void Reads_cross_sections_from_named_sheet()
    {
        var sections = new CrossSectionTextReader().Read(Fixture, "TracNgang");
        Assert.Equal(2, sections.Count);
        Assert.Equal(100, sections[1].Chainage, 6);
        Assert.Equal(-8, sections[1].Points[0].Offset);
    }

    [Theory]
    [InlineData("A1", 0)]
    [InlineData("C12", 2)]
    [InlineData("AA3", 26)]
    public void Column_index_from_cell_reference(string cellRef, int expected)
    {
        Assert.Equal(expected, XlsxTable.ColumnIndex(cellRef));
    }
}
