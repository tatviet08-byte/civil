namespace RoadTcvn.Core.Models;

/// <summary>Một cọc trên tuyến: tên cọc, lý trình (m) và cao độ tự nhiên (m).</summary>
public sealed class Station
{
    public Station(string name, double chainage, double groundElevation)
    {
        Name = name;
        Chainage = chainage;
        GroundElevation = groundElevation;
    }

    /// <summary>Tên cọc, ví dụ "H1", "TD1", "Km1", "C12".</summary>
    public string Name { get; }

    /// <summary>Lý trình tính từ đầu tuyến, đơn vị mét.</summary>
    public double Chainage { get; }

    /// <summary>Cao độ tự nhiên tại tim tuyến.</summary>
    public double GroundElevation { get; }

    public override string ToString() => $"{Name} ({Chainage.ToChainageString()}) z={GroundElevation:0.000}";
}
