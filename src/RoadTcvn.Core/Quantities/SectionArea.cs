using System;
using System.Collections.Generic;
using System.Linq;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Core.Quantities;

/// <summary>Diện tích đào và đắp tại một mặt cắt ngang (m²).</summary>
public readonly struct CutFillArea
{
    public CutFillArea(double cut, double fill)
    {
        Cut = cut;
        Fill = fill;
    }

    public double Cut { get; }
    public double Fill { get; }
}

/// <summary>
/// Tính diện tích đào/đắp giữa đường tự nhiên và đường thiết kế trên một trắc ngang.
/// Cả hai là polyline theo (lệch tim, cao độ). Chỉ tính trong đoạn chung của hai đường.
/// Thiết kế cao hơn tự nhiên là đắp, thấp hơn là đào.
/// </summary>
public static class SectionArea
{
    public static CutFillArea Compute(IReadOnlyList<SectionPoint> ground, IReadOnlyList<SectionPoint> design)
    {
        if (ground.Count < 2 || design.Count < 2) return new CutFillArea(0, 0);

        var g = ground.OrderBy(p => p.Offset).ToList();
        var d = design.OrderBy(p => p.Offset).ToList();
        var left = Math.Max(g[0].Offset, d[0].Offset);
        var right = Math.Min(g[g.Count - 1].Offset, d[d.Count - 1].Offset);
        if (right <= left) return new CutFillArea(0, 0);

        // Gom tất cả hoành độ gãy khúc của hai đường trong đoạn chung.
        var xs = g.Select(p => p.Offset).Concat(d.Select(p => p.Offset))
            .Where(x => x > left && x < right)
            .Append(left).Append(right)
            .Distinct().OrderBy(x => x).ToList();

        double cut = 0, fill = 0;
        for (var i = 0; i < xs.Count - 1; i++)
        {
            double x0 = xs[i], x1 = xs[i + 1];
            var h0 = Interp(d, x0) - Interp(g, x0); // >0: đắp
            var h1 = Interp(d, x1) - Interp(g, x1);
            var w = x1 - x0;

            if (h0 >= 0 && h1 >= 0) fill += (h0 + h1) / 2 * w;
            else if (h0 <= 0 && h1 <= 0) cut += -(h0 + h1) / 2 * w;
            else
            {
                // Hai đường cắt nhau trong đoạn: tách thành hai tam giác.
                var xc = w * h0 / (h0 - h1);
                if (h0 > 0)
                {
                    fill += h0 * xc / 2;
                    cut += -h1 * (w - xc) / 2;
                }
                else
                {
                    cut += -h0 * xc / 2;
                    fill += h1 * (w - xc) / 2;
                }
            }
        }
        return new CutFillArea(cut, fill);
    }

    /// <summary>Nội suy tuyến tính cao độ tại hoành độ x (danh sách đã sắp theo Offset).</summary>
    internal static double Interp(IReadOnlyList<SectionPoint> pts, double x)
    {
        if (x <= pts[0].Offset) return pts[0].Elevation;
        for (var i = 1; i < pts.Count; i++)
        {
            if (x <= pts[i].Offset)
            {
                var a = pts[i - 1];
                var b = pts[i];
                var span = b.Offset - a.Offset;
                return span <= 0 ? b.Elevation : a.Elevation + (b.Elevation - a.Elevation) * (x - a.Offset) / span;
            }
        }
        return pts[pts.Count - 1].Elevation;
    }
}
