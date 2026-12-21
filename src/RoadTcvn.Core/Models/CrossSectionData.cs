using System.Collections.Generic;
using System.Linq;

namespace RoadTcvn.Core.Models;

/// <summary>Một điểm trên trắc ngang: khoảng cách lệch tim (trái âm, phải dương) và cao độ.</summary>
public readonly struct SectionPoint
{
    public SectionPoint(double offset, double elevation)
    {
        Offset = offset;
        Elevation = elevation;
    }

    public double Offset { get; }
    public double Elevation { get; }
}

/// <summary>Số liệu trắc ngang tự nhiên tại một cọc.</summary>
public sealed class CrossSectionData
{
    public CrossSectionData(string stationName, double chainage, IEnumerable<SectionPoint> points)
    {
        StationName = stationName;
        Chainage = chainage;
        Points = points.OrderBy(p => p.Offset).ToList();
    }

    public string StationName { get; }
    public double Chainage { get; }
    public IReadOnlyList<SectionPoint> Points { get; }
}
