using RoadTcvn.Core.Models;
using RoadTcvn.Core.Quantities;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class QuantityTests
{
    private static SectionPoint P(double x, double z) => new(x, z);

    [Fact]
    public void Flat_fill_is_rectangle()
    {
        var ground = new[] { P(-5, 10), P(5, 10) };
        var design = new[] { P(-4, 11), P(4, 11) };
        var a = SectionArea.Compute(ground, design);
        Assert.Equal(8, a.Fill, 9);
        Assert.Equal(0, a.Cut, 9);
    }

    [Fact]
    public void Crossing_lines_split_into_cut_and_fill_triangles()
    {
        // Tự nhiên dốc từ 9 lên 11, thiết kế bằng 10: nửa trái đắp, nửa phải đào.
        var ground = new[] { P(-5, 9), P(5, 11) };
        var design = new[] { P(-5, 10), P(5, 10) };
        var a = SectionArea.Compute(ground, design);
        Assert.Equal(2.5, a.Fill, 9);
        Assert.Equal(2.5, a.Cut, 9);
    }

    [Fact]
    public void Only_common_range_is_counted()
    {
        var ground = new[] { P(-20, 10), P(0, 10), P(20, 10) };
        var design = new[] { P(-2, 9), P(2, 9) };
        var a = SectionArea.Compute(ground, design);
        Assert.Equal(4, a.Cut, 9);
    }

    [Fact]
    public void Average_end_area_volumes_and_cumulative()
    {
        var rows = VolumeTable.Build(new[]
        {
            new StationArea("H0", 0, 10, 0),
            new StationArea("C1", 20, 6, 2),
            new StationArea("H1", 100, 0, 4),
        });
        Assert.Equal(0, rows[0].CutVolume);
        Assert.Equal(160, rows[1].CutVolume, 9);   // (10+6)/2*20
        Assert.Equal(20, rows[1].FillVolume, 9);   // (0+2)/2*20
        Assert.Equal(240, rows[2].CutVolume, 9);   // (6+0)/2*80
        Assert.Equal(240, rows[2].FillVolume, 9);  // (2+4)/2*80
        Assert.Equal(400, rows[2].CumulativeCut, 9);
        Assert.Equal(260, rows[2].CumulativeFill, 9);
    }
}
