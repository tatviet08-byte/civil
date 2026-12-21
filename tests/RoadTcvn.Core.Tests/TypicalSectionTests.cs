using System.IO;
using System.Linq;
using RoadTcvn.Core.Models;
using RoadTcvn.Core.Quantities;
using RoadTcvn.Core.Standards;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class TypicalSectionTests
{
    private static TypicalSection Simple() => new()
    {
        Id = "T", LaneCount = 2, LaneWidth = 3.5, PavedShoulderWidth = 0.5, UnpavedShoulderWidth = 0.5,
        LaneSlopePercent = 2, PavedShoulderSlopePercent = 2, UnpavedShoulderSlopePercent = 4,
        FillSlope = 1.5, CutSlope = 1.0,
    };

    private static SectionPoint P(double x, double z) => new(x, z);

    [Fact]
    public void Embedded_library_has_class_III_and_IV()
    {
        var lib = TypicalSectionLibrary.Load();
        Assert.False(lib.Verified);
        Assert.Contains(lib.Sections, s => s.Id == "III-DB");
        Assert.Contains(lib.Sections, s => s.Id == "IV-MN");
        Assert.Equal(12.0, lib.Find("III-DB").RoadbedWidth, 9);
    }

    [Fact]
    public void Finished_grade_follows_cross_slopes()
    {
        var pts = Simple().FinishedGrade(10, +1);
        Assert.Equal(4, pts.Count);
        Assert.Equal(3.5, pts[1].Offset, 9);
        Assert.Equal(10 - 0.07, pts[1].Elevation, 9);       // 3.5 m × 2%
        Assert.Equal(4.5, pts[3].Offset, 9);
        Assert.Equal(10 - 0.07 - 0.01 - 0.02, pts[3].Elevation, 9);
        Assert.Equal(-4.5, Simple().FinishedGrade(10, -1)[3].Offset, 9);
    }

    [Fact]
    public void Fill_slope_daylights_on_flat_ground()
    {
        // Mép nền cao 11.90, đất phẳng cao 10 => chênh 1.9 m, taluy 1:1.5 => ra thêm 2.85 m
        var ground = new[] { P(-30, 10), P(30, 10) };
        var d = Simple().Design(12.0, ground);
        Assert.True(d.LeftReachedGround && d.RightReachedGround);
        Assert.Equal(-(4.5 + 2.85), d.Points.First().Offset, 6);
        Assert.Equal(4.5 + 2.85, d.Points.Last().Offset, 6);
        Assert.Equal(10, d.Points.Last().Elevation, 6);
    }

    [Fact]
    public void Cut_slope_daylights_upwards()
    {
        var ground = new[] { P(-30, 12), P(30, 12) };
        var d = Simple().Design(10.0, ground); // mép nền 9.90, đào 2.1 m, taluy 1:1 => 2.1 m
        Assert.Equal(4.5 + 2.1, d.Points.Last().Offset, 6);
        var area = SectionArea.Compute(ground, d.Points);
        Assert.True(area.Cut > 0);
        Assert.Equal(0, area.Fill, 9);
    }

    [Fact]
    public void Reports_when_ground_data_too_short()
    {
        var ground = new[] { P(-5, 10), P(5, 10) };
        var d = Simple().Design(12.0, ground);
        Assert.False(d.RightReachedGround);
    }

    [Fact]
    public void Csv_has_header_and_total()
    {
        var rows = VolumeTable.Build(new[] { new StationArea("H0", 0, 1, 0), new StationArea("H1", 100, 1, 0) });
        var sw = new StringWriter();
        QuantityCsv.Write(sw, rows);
        var lines = sw.ToString().Trim().Split('\n');
        Assert.StartsWith("Tên cọc", lines[0]);
        Assert.StartsWith("Tổng;;;;;100.00;0.00", lines[^1].Trim());
    }
}
