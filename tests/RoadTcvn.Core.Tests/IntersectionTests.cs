using System;
using System.Linq;
using RoadTcvn.Core.Intersections;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class IntersectionTests
{
    private static readonly Vec2 O = new(0, 0);

    [Fact]
    public void Right_angle_crossing_has_four_quarter_circle_corners()
    {
        // Ngã tư vuông góc, mỗi đường rộng 7 m (3.5 m mỗi bên), R = 15
        var arms = new[]
        {
            new Arm("Chinh+", 0, 3.5, 3.5, 100, +1),
            new Arm("Nhanh+", Math.PI / 2, 3.5, 3.5),
            new Arm("Chinh-", Math.PI, 3.5, 3.5, 100, -1),
            new Arm("Nhanh-", 3 * Math.PI / 2, 3.5, 3.5),
        };
        var r = IntersectionGeometry.Compute(O, arms, (_, _) => 15);
        Assert.Equal(4, r.Corners.Count);
        Assert.Equal(90, r.CrossingAngleDeg, 6);

        var c = r.Corners.First(k => k.FromArm == "Chinh+");
        Assert.Equal(15, c.Tangent, 6);                      // α = 90° => T = R
        Assert.Equal(15 * Math.PI / 2, c.ArcLength, 6);
        Assert.Equal(15 * Math.Sqrt(2) - 15, c.External, 6);
        Assert.Equal(3.5, c.Vertex.X, 6);
        Assert.Equal(3.5, c.Vertex.Y, 6);
        Assert.Equal(18.5, c.Center.X, 6);
        Assert.Equal(18.5, c.Center.Y, 6);
        Assert.Equal(118.5, c.StationFrom, 6);               // 100 + 3.5 + 15
        // Hai tiếp điểm cách tâm đúng R
        Assert.Equal(15, (c.TangentPointFrom - c.Center).Length, 6);
        Assert.Equal(15, (c.TangentPointTo - c.Center).Length, 6);
    }

    [Fact]
    public void T_junction_has_two_corners_and_straight_far_side()
    {
        var arms = new[]
        {
            new Arm("Chinh+", 0, 4, 4),
            new Arm("Nhanh", Math.PI / 2, 3, 3),
            new Arm("Chinh-", Math.PI, 4, 4),
        };
        var r = IntersectionGeometry.Compute(O, arms, (_, _) => 12);
        Assert.Equal(2, r.Corners.Count); // phía đối diện nhánh là mép thẳng
    }

    [Fact]
    public void Skewed_crossing_tangent_formula()
    {
        var alpha = 60 * Math.PI / 180;
        var arms = new[]
        {
            new Arm("A+", 0, 3, 3),
            new Arm("B+", alpha, 3, 3),
            new Arm("A-", Math.PI, 3, 3),
            new Arm("B-", Math.PI + alpha, 3, 3),
        };
        var r = IntersectionGeometry.Compute(O, arms, (_, _) => 20);
        Assert.Equal(60, r.CrossingAngleDeg, 6);
        var acute = r.Corners.First(c => c.FromArm == "A+");
        Assert.Equal(20 / Math.Tan(alpha / 2), acute.Tangent, 6);
        var obtuse = r.Corners.First(c => c.FromArm == "B+");
        Assert.Equal(20 / Math.Tan((Math.PI - alpha) / 2), obtuse.Tangent, 6);
        foreach (var c in r.Corners)
        {
            Assert.Equal(20, (c.TangentPointFrom - c.Center).Length, 6);
            Assert.Equal(20, (c.TangentPointTo - c.Center).Length, 6);
            // cung CCW từ Start tới End dài đúng góc chuyển hướng
            var sweep = (c.EndAngle - c.StartAngle + 2 * Math.PI) % (2 * Math.PI);
            Assert.Equal(c.Deflection, sweep, 6);
        }
    }

    [Fact]
    public void Rejects_two_arms()
    {
        Assert.Throws<ArgumentException>(() =>
            IntersectionGeometry.Compute(O, new[] { new Arm("a", 0, 3, 3), new Arm("b", 1, 3, 3) }, (_, _) => 10));
    }
}
