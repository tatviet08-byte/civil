using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RoadTcvn.Core.Standards;

/// <summary>Chỉ tiêu kỹ thuật theo tốc độ thiết kế.</summary>
public sealed class DesignSpeedCriteria
{
    public int Speed { get; set; }
    public double MinRadiusLimit { get; set; }
    public double MinRadiusNormal { get; set; }
    public double MinRadiusNoSuperelevation { get; set; }
    public double MaxGradePercent { get; set; }
}

/// <summary>
/// Một bộ tiêu chuẩn thiết kế đọc từ JSON (data/standards). Tách số liệu ra file
/// để kỹ sư sửa/bổ sung mà không cần build lại plugin.
/// </summary>
public sealed class DesignStandard
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Note { get; set; }
    public bool Verified { get; set; }
    public List<DesignSpeedCriteria> DesignSpeeds { get; set; } = new();

    public static DesignStandard FromJson(string json) =>
        JsonSerializer.Deserialize<DesignStandard>(json, Options)
        ?? throw new InvalidDataException("File tiêu chuẩn rỗng.");

    public static DesignStandard FromFile(string path) => FromJson(File.ReadAllText(path));

    /// <summary>Tải bộ tiêu chuẩn nhúng sẵn trong plugin, ví dụ "tcvn4054-2005".</summary>
    public static DesignStandard LoadEmbedded(string name)
    {
        var asm = typeof(DesignStandard).Assembly;
        var resource = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(name + ".json", StringComparison.OrdinalIgnoreCase))
            ?? throw new FileNotFoundException($"Không có bộ tiêu chuẩn nhúng '{name}'.");
        using var stream = asm.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    }

    public DesignSpeedCriteria For(int speed) =>
        DesignSpeeds.FirstOrDefault(d => d.Speed == speed)
        ?? throw new ArgumentOutOfRangeException(nameof(speed),
            $"{Code} không có chỉ tiêu cho tốc độ {speed} km/h.");
}
