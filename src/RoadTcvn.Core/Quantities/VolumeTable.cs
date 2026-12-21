using System;
using System.Collections.Generic;

namespace RoadTcvn.Core.Quantities;

/// <summary>Diện tích tại một cọc, đầu vào để lập bảng khối lượng.</summary>
public sealed record StationArea(string StationName, double Chainage, double CutArea, double FillArea);

/// <summary>Một dòng bảng khối lượng giữa cọc trước và cọc này.</summary>
public sealed record VolumeRow(
    string StationName,
    double Chainage,
    double Distance,
    double CutArea,
    double FillArea,
    double CutVolume,
    double FillVolume,
    double CumulativeCut,
    double CumulativeFill);

/// <summary>
/// Lập bảng khối lượng đào đắp theo phương pháp trung bình cộng diện tích:
/// V = (F1 + F2) / 2 × L, L là khoảng cách giữa hai cọc liên tiếp.
/// </summary>
public static class VolumeTable
{
    public static IReadOnlyList<VolumeRow> Build(IReadOnlyList<StationArea> stations)
    {
        var rows = new List<VolumeRow>(stations.Count);
        double sumCut = 0, sumFill = 0;
        for (var i = 0; i < stations.Count; i++)
        {
            var s = stations[i];
            if (s.CutArea < 0 || s.FillArea < 0)
                throw new ArgumentException($"Diện tích âm tại cọc {s.StationName}.");

            double dist = 0, vCut = 0, vFill = 0;
            if (i > 0)
            {
                var p = stations[i - 1];
                dist = s.Chainage - p.Chainage;
                if (dist < 0) throw new ArgumentException($"Lý trình cọc {s.StationName} nhỏ hơn cọc trước.");
                vCut = (p.CutArea + s.CutArea) / 2 * dist;
                vFill = (p.FillArea + s.FillArea) / 2 * dist;
            }
            sumCut += vCut;
            sumFill += vFill;
            rows.Add(new VolumeRow(s.StationName, s.Chainage, dist, s.CutArea, s.FillArea, vCut, vFill, sumCut, sumFill));
        }
        return rows;
    }
}
