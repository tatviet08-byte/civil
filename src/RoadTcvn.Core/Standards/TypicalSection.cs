using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Core.Standards;

/// <summary>
/// Mặt cắt ngang điển hình đối xứng, mui luyện ở tim:
/// làn xe | lề gia cố | lề đất | mái taluy (đắp 1:m hoặc đào 1:n) tới mặt đất tự nhiên.
/// Độ dốc ngang tính bằng %, dương = dốc xuống từ tim ra mép.
/// </summary>
public sealed class TypicalSection
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Speed { get; set; }
    public int LaneCount { get; set; } = 2;
    public double LaneWidth { get; set; }
    public double PavedShoulderWidth { get; set; }
    public double UnpavedShoulderWidth { get; set; }
    public double LaneSlopePercent { get; set; } = 2;
    public double PavedShoulderSlopePercent { get; set; } = 2;
    public double UnpavedShoulderSlopePercent { get; set; } = 4;
    /// <summary>Mái taluy đắp 1:m (m = ngang/đứng).</summary>
    public double FillSlope { get; set; } = 1.5;
    /// <summary>Mái taluy đào 1:n.</summary>
    public double CutSlope { get; set; } = 1.0;

    /// <summary>Bề rộng phần xe chạy một bên.</summary>
    public double HalfCarriageway => LaneCount * LaneWidth / 2.0;

    /// <summary>Bề rộng nền đường (B nền) toàn bộ.</summary>
    public double RoadbedWidth => 2 * (HalfCarriageway + PavedShoulderWidth + UnpavedShoulderWidth);

    /// <summary>
    /// Đường mặt hoàn thiện một bên (từ tim tới mép nền), side = -1 trái, +1 phải.
    /// </summary>
    public IReadOnlyList<SectionPoint> FinishedGrade(double centerElevation, int side)
    {
        if (side != -1 && side != 1) throw new ArgumentOutOfRangeException(nameof(side));
        var pts = new List<SectionPoint> { new(0, centerElevation) };
        double x = 0, z = centerElevation;
        void Add(double width, double slopePercent)
        {
            if (width <= 0) return;
            x += width;
            z -= width * slopePercent / 100.0;
            pts.Add(new SectionPoint(side * x, z));
        }
        Add(HalfCarriageway, LaneSlopePercent);
        Add(PavedShoulderWidth, PavedShoulderSlopePercent);
        Add(UnpavedShoulderWidth, UnpavedShoulderSlopePercent);
        return pts;
    }

    /// <summary>
    /// Đường thiết kế đầy đủ hai bên, gồm mái taluy cắt mặt đất tự nhiên.
    /// Nếu mái taluy không gặp mặt đất trong phạm vi số liệu, dừng ở mép số liệu và đánh dấu.
    /// </summary>
    public DesignSection Design(double centerElevation, IReadOnlyList<SectionPoint> ground)
    {
        var g = ground.OrderBy(p => p.Offset).ToList();
        if (g.Count < 2) throw new ArgumentException("Trắc ngang tự nhiên cần ít nhất 2 điểm.");

        var left = WithDaylight(FinishedGrade(centerElevation, -1), g, -1, out var leftOk);
        var right = WithDaylight(FinishedGrade(centerElevation, +1), g, +1, out var rightOk);

        var all = left.Skip(1).Reverse().Concat(right).ToList(); // bỏ điểm tim trùng
        return new DesignSection(all, leftOk, rightOk);
    }

    private SectionPoint[] WithDaylight(IReadOnlyList<SectionPoint> grade, List<SectionPoint> ground, int side, out bool reached)
    {
        var edge = grade[grade.Count - 1];
        var groundAtEdge = SectionAreaInterp(ground, edge.Offset);
        var isFill = edge.Elevation >= groundAtEdge;
        var m = isFill ? FillSlope : CutSlope;
        // cao độ mái taluy tại hoành độ x: đắp đi xuống, đào đi lên khi ra xa tim
        double SlopeZ(double x) => edge.Elevation + (isFill ? -1 : 1) * Math.Abs(x - edge.Offset) / m;

        var limit = side > 0 ? ground[ground.Count - 1].Offset : ground[0].Offset;
        var result = grade.ToList();

        if (side * (limit - edge.Offset) <= 0)
        {
            reached = false; // số liệu tự nhiên không phủ tới mép nền
            return result.ToArray();
        }

        // Duyệt các đoạn mặt đất ra phía ngoài mép nền, tìm giao điểm với mái taluy.
        var xs = ground.Select(p => p.Offset)
            .Where(x => side * (x - edge.Offset) > 0)
            .Append(edge.Offset)
            .Distinct()
            .OrderBy(x => side * x)
            .ToList();

        for (var i = 0; i < xs.Count - 1; i++)
        {
            double x0 = xs[i], x1 = xs[i + 1];
            var d0 = SlopeZ(x0) - SectionAreaInterp(ground, x0);
            var d1 = SlopeZ(x1) - SectionAreaInterp(ground, x1);
            if (Math.Abs(d0) < 1e-9 && i > 0) { result.Add(new SectionPoint(x0, SlopeZ(x0))); reached = true; return result.ToArray(); }
            if (d0 * d1 <= 0 && Math.Abs(d0 - d1) > 1e-12)
            {
                var x = x0 + (x1 - x0) * d0 / (d0 - d1);
                if (Math.Abs(x - edge.Offset) > 1e-9) result.Add(new SectionPoint(x, SlopeZ(x)));
                reached = true;
                return result.ToArray();
            }
        }

        result.Add(new SectionPoint(limit, SlopeZ(limit)));
        reached = false;
        return result.ToArray();
    }

    private static double SectionAreaInterp(IReadOnlyList<SectionPoint> pts, double x) =>
        Quantities.SectionArea.Interp(pts, x);
}

/// <summary>Kết quả dựng mặt cắt thiết kế tại một cọc.</summary>
public sealed class DesignSection
{
    public DesignSection(IReadOnlyList<SectionPoint> points, bool leftReachedGround, bool rightReachedGround)
    {
        Points = points;
        LeftReachedGround = leftReachedGround;
        RightReachedGround = rightReachedGround;
    }

    public IReadOnlyList<SectionPoint> Points { get; }
    public bool LeftReachedGround { get; }
    public bool RightReachedGround { get; }
}

/// <summary>Thư viện mặt cắt điển hình đọc từ JSON.</summary>
public sealed class TypicalSectionLibrary
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public string Code { get; set; } = "";
    public string? Note { get; set; }
    public bool Verified { get; set; }
    public List<TypicalSection> Sections { get; set; } = new();

    public static TypicalSectionLibrary FromJson(string json) =>
        JsonSerializer.Deserialize<TypicalSectionLibrary>(json, Options) ?? new TypicalSectionLibrary();

    /// <summary>Ưu tiên file sửa được cạnh DLL, không có thì dùng bản nhúng.</summary>
    public static TypicalSectionLibrary Load(string? overrideDirectory = null)
    {
        const string file = "mat-cat-dien-hinh-tcvn4054.json";
        if (overrideDirectory != null && File.Exists(Path.Combine(overrideDirectory, file)))
            return FromJson(File.ReadAllText(Path.Combine(overrideDirectory, file)));
        var asm = typeof(TypicalSectionLibrary).Assembly;
        var res = asm.GetManifestResourceNames().First(n => n.EndsWith(file));
        using var s = asm.GetManifestResourceStream(res)!;
        using var r = new StreamReader(s);
        return FromJson(r.ReadToEnd());
    }

    public TypicalSection Find(string id) =>
        Sections.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))
        ?? throw new KeyNotFoundException($"Không có mặt cắt '{id}'. Có: {string.Join(", ", Sections.Select(s => s.Id))}");
}
