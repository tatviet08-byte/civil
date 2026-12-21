using System;
using System.Collections.Generic;
using System.Linq;

namespace RoadTcvn.Core.Sheets;

/// <summary>Khổ giấy và quy cách tờ in (đơn vị mm trên giấy).</summary>
public sealed class SheetSpec
{
    public string Name { get; set; } = "A3";
    public double PaperWidth { get; set; } = 420;
    public double PaperHeight { get; set; } = 297;
    /// <summary>Lề trái (đóng gáy).</summary>
    public double MarginLeft { get; set; } = 25;
    public double MarginRight { get; set; } = 5;
    public double MarginTop { get; set; } = 5;
    public double MarginBottom { get; set; } = 5;
    /// <summary>Khung tên ở góc dưới phải, nằm trong khung bản vẽ.</summary>
    public double TitleBlockWidth { get; set; } = 185;
    public double TitleBlockHeight { get; set; } = 40;
    /// <summary>Khoảng hở giữa các trắc ngang trên giấy.</summary>
    public double Gap { get; set; } = 8;

    public static SheetSpec A3() => new();
    public static SheetSpec A1() => new() { Name = "A1", PaperWidth = 841, PaperHeight = 594 };
    public static SheetSpec A2() => new() { Name = "A2", PaperWidth = 594, PaperHeight = 420 };

    public static SheetSpec ByName(string name) => name.Trim().ToUpperInvariant() switch
    {
        "A1" => A1(),
        "A2" => A2(),
        "A3" => A3(),
        _ => throw new ArgumentException($"Khổ giấy '{name}' chưa hỗ trợ (A1, A2, A3)."),
    };
}

/// <summary>Kích thước một mục cần xếp (đơn vị bản vẽ, thường là m).</summary>
public readonly struct LayoutItem
{
    public LayoutItem(string key, double width, double height)
    {
        Key = key;
        Width = width;
        Height = height;
    }

    public string Key { get; }
    public double Width { get; }
    public double Height { get; }
}

/// <summary>Vị trí đặt một mục: tờ số mấy, toạ độ góc dưới trái trong Model.</summary>
public readonly struct Placement
{
    public Placement(string key, int sheet, double x, double y)
    {
        Key = key;
        Sheet = sheet;
        X = x;
        Y = y;
    }

    public string Key { get; }
    public int Sheet { get; }
    public double X { get; }
    public double Y { get; }
}

/// <summary>Khung một tờ trong Model (góc dưới trái + kích thước, đơn vị bản vẽ).</summary>
public readonly struct SheetFrame
{
    public SheetFrame(int index, double x, double y, double width, double height, double scaleFactor)
    {
        Index = index;
        X = x;
        Y = y;
        Width = width;
        Height = height;
        ScaleFactor = scaleFactor;
    }

    public int Index { get; }
    public double X { get; }
    public double Y { get; }
    public double Width { get; }
    public double Height { get; }
    /// <summary>Số đơn vị bản vẽ ứng với 1 mm giấy.</summary>
    public double ScaleFactor { get; }
}

public sealed class SheetLayoutResult
{
    public SheetLayoutResult(IReadOnlyList<SheetFrame> sheets, IReadOnlyList<Placement> placements)
    {
        Sheets = sheets;
        Placements = placements;
    }

    public IReadOnlyList<SheetFrame> Sheets { get; }
    public IReadOnlyList<Placement> Placements { get; }
}

/// <summary>
/// Xếp trắc ngang lên các tờ in theo thói quen trình bày hồ sơ ở VN:
/// theo cột, từ trên xuống dưới, từ trái sang phải, lý trình tăng dần; tránh vùng khung tên.
/// Các tờ đặt cạnh nhau theo trục X trong Model.
/// </summary>
public static class SheetLayout
{
    /// <param name="items">Các trắc ngang theo thứ tự lý trình.</param>
    /// <param name="spec">Khổ giấy.</param>
    /// <param name="scale">Mẫu số tỉ lệ in (200 = 1:200).</param>
    /// <param name="unitsPerMeter">Số đơn vị bản vẽ trên 1 m (bản vẽ đơn vị m = 1, mm = 1000).</param>
    /// <param name="originX">Toạ độ X góc dưới trái tờ đầu tiên.</param>
    /// <param name="originY">Toạ độ Y góc dưới trái tờ đầu tiên.</param>
    /// <param name="sheetSpacing">Khoảng cách giữa các tờ, mm giấy.</param>
    public static SheetLayoutResult Pack(
        IReadOnlyList<LayoutItem> items,
        SheetSpec spec,
        double scale,
        double unitsPerMeter = 1.0,
        double originX = 0,
        double originY = 0,
        double sheetSpacing = 50)
    {
        if (scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));
        var k = scale / 1000.0 * unitsPerMeter; // đơn vị bản vẽ trên 1 mm giấy

        double W = spec.PaperWidth * k, H = spec.PaperHeight * k;
        double left = spec.MarginLeft * k, right = W - spec.MarginRight * k;
        double bottom = spec.MarginBottom * k, top = H - spec.MarginTop * k;
        double gap = spec.Gap * k;
        double tbLeft = right - spec.TitleBlockWidth * k, tbTop = bottom + spec.TitleBlockHeight * k;

        var usableW = right - left - 2 * gap;
        var usableH = top - bottom - 2 * gap;
        foreach (var it in items)
        {
            if (it.Width > usableW || it.Height > usableH)
                throw new ArgumentException(
                    $"Trắc ngang '{it.Key}' ({it.Width:0.##} x {it.Height:0.##}) lớn hơn vùng in của khổ {spec.Name} tỉ lệ 1:{scale}. Hãy chọn khổ lớn hơn hoặc tỉ lệ nhỏ hơn.");
        }

        var sheets = new List<SheetFrame>();
        var placements = new List<Placement>();
        var sheetIndex = -1;
        double sx = 0, sy = originY;
        double colX = 0, colW = 0, cursorY = 0;

        void NewSheet()
        {
            sheetIndex++;
            sx = originX + sheetIndex * (W + sheetSpacing * k);
            sheets.Add(new SheetFrame(sheetIndex, sx, sy, W, H, k));
            colX = left + gap;
            colW = 0;
            cursorY = top - gap;
        }

        bool HitsTitleBlock(double x0, double x1, double y0) =>
            x1 > tbLeft && x0 < right && y0 < tbTop + gap;

        NewSheet();
        foreach (var it in items)
        {
            while (true)
            {
                var y0 = cursorY - it.Height;
                var fitsVert = y0 >= bottom + gap && !HitsTitleBlock(colX, colX + it.Width, y0);
                var fitsHoriz = colX + it.Width <= right - gap;
                if (fitsVert && fitsHoriz)
                {
                    placements.Add(new Placement(it.Key, sheetIndex, sx + colX, sy + y0));
                    cursorY = y0 - gap;
                    colW = Math.Max(colW, it.Width);
                    break;
                }

                // Sang cột mới
                if (colW > 0)
                {
                    colX += colW + gap;
                    colW = 0;
                    cursorY = top - gap;
                    if (colX + it.Width <= right - gap) continue;
                }
                else if (fitsHoriz && !fitsVert && colX + it.Width > tbLeft)
                {
                    // cột trống nhưng vướng khung tên: thử cột kế tiếp
                    colX += it.Width + gap;
                    if (colX + it.Width <= right - gap) continue;
                }
                NewSheet();
            }
        }

        return new SheetLayoutResult(sheets, placements);
    }
}
