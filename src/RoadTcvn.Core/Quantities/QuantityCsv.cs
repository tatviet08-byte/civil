using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Core.Quantities;

/// <summary>Xuất bảng khối lượng ra CSV (UTF-8 có BOM để Excel hiển thị đúng tiếng Việt).</summary>
public static class QuantityCsv
{
    public static void Write(string path, IReadOnlyList<VolumeRow> rows, string? title = null)
    {
        using var w = new StreamWriter(path, false, new UTF8Encoding(true));
        Write(w, rows, title);
    }

    public static void Write(TextWriter w, IReadOnlyList<VolumeRow> rows, string? title = null)
    {
        var c = CultureInfo.InvariantCulture;
        if (title != null) w.WriteLine(Escape(title));
        w.WriteLine("Tên cọc;Lý trình;Khoảng cách (m);Diện tích đào (m2);Diện tích đắp (m2);KL đào (m3);KL đắp (m3);Cộng dồn đào (m3);Cộng dồn đắp (m3)");
        double sumCut = 0, sumFill = 0;
        foreach (var r in rows)
        {
            w.WriteLine(string.Join(";",
                Escape(r.StationName), r.Chainage.ToChainageString(),
                r.Distance.ToString("0.00", c), r.CutArea.ToString("0.00", c), r.FillArea.ToString("0.00", c),
                r.CutVolume.ToString("0.00", c), r.FillVolume.ToString("0.00", c),
                r.CumulativeCut.ToString("0.00", c), r.CumulativeFill.ToString("0.00", c)));
            sumCut += r.CutVolume;
            sumFill += r.FillVolume;
        }
        w.WriteLine($"Tổng;;;;;{sumCut.ToString("0.00", c)};{sumFill.ToString("0.00", c)};;");
    }

    private static string Escape(string s) =>
        s.IndexOfAny(new[] { ';', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
