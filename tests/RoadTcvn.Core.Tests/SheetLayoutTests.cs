using System.Linq;
using RoadTcvn.Core.Sheets;
using Xunit;

namespace RoadTcvn.Core.Tests;

public class SheetLayoutTests
{
    private static LayoutItem[] Items(int n, double w, double h) =>
        Enumerable.Range(0, n).Select(i => new LayoutItem($"C{i}", w, h)).ToArray();

    [Fact]
    public void Fills_columns_top_down_then_left_to_right()
    {
        // A3 tỉ lệ 1:200 => 1 mm giấy = 0.2 m. Vùng in cao (297-10)*0.2 = 57.4 m.
        var r = SheetLayout.Pack(Items(4, 20, 10), SheetSpec.A3(), 200);
        Assert.Single(r.Sheets);
        var p = r.Placements;
        Assert.Equal(p[0].X, p[1].X, 6);          // cùng cột
        Assert.True(p[1].Y < p[0].Y);              // thấp hơn
        Assert.True(p.All(x => x.Sheet == 0));
    }

    [Fact]
    public void Items_never_overlap_title_block_or_each_other()
    {
        var spec = SheetSpec.A3();
        var r = SheetLayout.Pack(Items(40, 18, 9), spec, 200);
        var k = 0.2;
        foreach (var s in r.Sheets)
        {
            var onSheet = r.Placements.Where(p => p.Sheet == s.Index).ToList();
            double tbL = s.X + (spec.PaperWidth - spec.MarginRight - spec.TitleBlockWidth) * k;
            double tbT = s.Y + (spec.MarginBottom + spec.TitleBlockHeight) * k;
            foreach (var p in onSheet)
            {
                Assert.True(p.X >= s.X && p.X + 18 <= s.X + s.Width);
                Assert.True(p.Y >= s.Y && p.Y + 9 <= s.Y + s.Height);
                var overlapTb = p.X + 18 > tbL && p.Y < tbT;
                Assert.False(overlapTb, $"{p.Key} đè khung tên");
            }
            for (var i = 0; i < onSheet.Count; i++)
                for (var j = i + 1; j < onSheet.Count; j++)
                {
                    var a = onSheet[i]; var b = onSheet[j];
                    var overlap = a.X < b.X + 18 && b.X < a.X + 18 && a.Y < b.Y + 9 && b.Y < a.Y + 9;
                    Assert.False(overlap, $"{a.Key} đè {b.Key}");
                }
        }
        Assert.Equal(40, r.Placements.Count);
        Assert.True(r.Sheets.Count > 1);
    }

    [Fact]
    public void Order_is_preserved_across_sheets()
    {
        var r = SheetLayout.Pack(Items(30, 25, 12), SheetSpec.A3(), 200);
        var sheetsInOrder = r.Placements.Select(p => p.Sheet).ToList();
        Assert.Equal(sheetsInOrder.OrderBy(x => x), sheetsInOrder);
    }

    [Fact]
    public void Rejects_section_bigger_than_sheet()
    {
        Assert.Throws<System.ArgumentException>(() => SheetLayout.Pack(Items(1, 200, 10), SheetSpec.A3(), 200));
    }

    [Fact]
    public void Millimetre_drawings_scale_by_1000()
    {
        var r = SheetLayout.Pack(Items(1, 20000, 10000), SheetSpec.A3(), 200, unitsPerMeter: 1000);
        Assert.Equal(420 * 200, r.Sheets[0].Width, 6);
    }
}
