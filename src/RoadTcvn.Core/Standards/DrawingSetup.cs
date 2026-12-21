using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace RoadTcvn.Core.Standards;

public sealed class LayerDef
{
    public string Name { get; set; } = "";
    public short Color { get; set; } = 7;
    public string Linetype { get; set; } = "Continuous";
    /// <summary>Bề rộng nét theo 1/100 mm (25 = 0.25 mm).</summary>
    public int Lineweight { get; set; } = 25;
    public string? Description { get; set; }
    public bool Plot { get; set; } = true;
}

public sealed class TextStyleDef
{
    public string Name { get; set; } = "";
    public string Font { get; set; } = "Arial";
    public double WidthFactor { get; set; } = 1.0;
    /// <summary>Góc nghiêng chữ, độ.</summary>
    public double Oblique { get; set; }
    public bool Bold { get; set; }
}

/// <summary>Cấu hình layer, kiểu chữ cho bản vẽ (data/drawing/thiet-lap-ban-ve.json).</summary>
public sealed class DrawingSetup
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public List<TextStyleDef> TextStyles { get; set; } = new();
    public List<LayerDef> Layers { get; set; } = new();

    public static DrawingSetup FromJson(string json) =>
        JsonSerializer.Deserialize<DrawingSetup>(json, Options) ?? new DrawingSetup();

    /// <summary>
    /// Ưu tiên file cạnh DLL (người dùng sửa được), không có thì dùng bản nhúng sẵn.
    /// </summary>
    public static DrawingSetup Load(string? overrideDirectory = null)
    {
        if (overrideDirectory != null)
        {
            var file = Path.Combine(overrideDirectory, "thiet-lap-ban-ve.json");
            if (File.Exists(file)) return FromJson(File.ReadAllText(file));
        }
        var asm = typeof(DrawingSetup).Assembly;
        var res = asm.GetManifestResourceNames().First(n => n.EndsWith("thiet-lap-ban-ve.json"));
        using var s = asm.GetManifestResourceStream(res)!;
        using var r = new StreamReader(s);
        return FromJson(r.ReadToEnd());
    }

    /// <summary>Kiểm tra cấu hình, trả về danh sách lỗi (rỗng nếu hợp lệ).</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        foreach (var dup in Layers.GroupBy(l => l.Name.ToUpperInvariant()).Where(g => g.Count() > 1))
            errors.Add($"Layer trùng tên: {dup.Key}");
        foreach (var l in Layers)
        {
            if (string.IsNullOrWhiteSpace(l.Name)) errors.Add("Có layer không có tên.");
            if (l.Color < 1 || l.Color > 255) errors.Add($"Layer {l.Name}: màu {l.Color} ngoài khoảng 1–255.");
            if (!ValidLineweights.Contains(l.Lineweight)) errors.Add($"Layer {l.Name}: nét {l.Lineweight} không phải giá trị chuẩn của AutoCAD.");
        }
        return errors;
    }

    /// <summary>Các giá trị bề rộng nét AutoCAD chấp nhận (1/100 mm).</summary>
    public static readonly int[] ValidLineweights =
        { 0, 5, 9, 13, 15, 18, 20, 25, 30, 35, 40, 50, 53, 60, 70, 80, 90, 100, 106, 120, 140, 158, 200, 211 };
}
