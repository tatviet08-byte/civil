using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Models;
using RoadTcvn.Core.Sheets;

namespace RoadTcvn.Civil.Commands;

public sealed class SectionSheetCommands
{
    /// <summary>
    /// Dàn trắc ngang để in: vẽ section view cho từng sample line, xếp theo cột lên các tờ
    /// khổ A1/A2/A3 theo tỉ lệ, vẽ khung bản vẽ + khung tên, và (tuỳ chọn) tạo layout + viewport cho từng tờ.
    /// Không cần file template.
    /// </summary>
    [CommandMethod("TCVN_DANTN")]
    public void LayoutSectionSheets()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;

        var paper = PromptKeyword(ed, "\nKhổ giấy [A1/A2/A3] <A3>: ", new[] { "A1", "A2", "A3" }, "A3");
        if (paper == null) return;
        var scaleRes = ed.GetInteger(new PromptIntegerOptions("\nTỉ lệ in 1:<200>: ")
            { DefaultValue = 200, UseDefaultValue = true, AllowNegative = false, AllowZero = false });
        if (scaleRes.Status != PromptStatus.OK) return;
        var makeLayouts = PromptKeyword(ed, "\nTạo layout để in [Co/Khong] <Co>: ", new[] { "Co", "Khong" }, "Co");
        if (makeLayouts == null) return;
        var origin = ed.GetPoint("\nĐiểm đặt tờ đầu tiên (góc dưới trái): ");
        if (origin.Status != PromptStatus.OK) return;

        var spec = SheetSpec.ByName(paper);
        var scale = scaleRes.Value;
        var units = DrawingHelpers.UnitsPerMeter(db);

        using (doc.LockDocument())
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);
            var group = PromptSampleLineGroup(ed, tr, alignment);
            if (group == null) return;

            var lines = group.GetSampleLineIds().Cast<ObjectId>()
                .Select(id => (SampleLine)tr.GetObject(id, OpenMode.ForRead))
                .OrderBy(s => s.Station)
                .ToList();
            if (lines.Count == 0)
            {
                ed.WriteMessage("\nNhóm không có sample line.");
                return;
            }

            // 1. Tạo section view ở vùng tạm phía dưới, đo kích thước thật (gồm cả band).
            var temp = new Point3d(origin.Value.X, origin.Value.Y - 2000 * units, 0); // vùng tạm cách 2 km phía dưới
            var views = new List<(SampleLine Line, ObjectId ViewId, Extents3d Ext)>();
            foreach (var sl in lines)
            {
                var viewId = SectionView.Create($"TN_{sl.Name}", sl.ObjectId, temp);
                var view = (Autodesk.AutoCAD.DatabaseServices.Entity)tr.GetObject(viewId, OpenMode.ForRead);
                views.Add((sl, viewId, view.GeometricExtents));
                temp = new Point3d(temp.X + (view.GeometricExtents.MaxPoint.X - view.GeometricExtents.MinPoint.X) + 10, temp.Y, 0);
            }

            // 2. Xếp lên tờ.
            var items = views.Select(v => new LayoutItem(v.ViewId.Handle.ToString(),
                v.Ext.MaxPoint.X - v.Ext.MinPoint.X, v.Ext.MaxPoint.Y - v.Ext.MinPoint.Y)).ToList();
            SheetLayoutResult result;
            try
            {
                result = SheetLayout.Pack(items, spec, scale, units, origin.Value.X, origin.Value.Y);
            }
            catch (ArgumentException ex)
            {
                ed.WriteMessage($"\n{ex.Message}");
                return; // không commit: các section view tạm bị huỷ
            }

            // 3. Dời section view vào vị trí.
            for (var i = 0; i < views.Count; i++)
            {
                var p = result.Placements[i];
                var e = (Autodesk.AutoCAD.DatabaseServices.Entity)tr.GetObject(views[i].ViewId, OpenMode.ForWrite);
                var d = new Vector3d(p.X - views[i].Ext.MinPoint.X, p.Y - views[i].Ext.MinPoint.Y, 0);
                e.TransformBy(Matrix3d.Displacement(d));
            }

            // 4. Khung bản vẽ + khung tên.
            var draw = new DrawingHelpers(db, tr);
            var total = result.Sheets.Count;
            foreach (var s in result.Sheets)
            {
                var k = s.ScaleFactor;
                draw.Rect(s.X, s.Y, s.Width, s.Height, "DEFPOINTS_KHUNGNHIN");
                draw.Rect(s.X + spec.MarginLeft * k, s.Y + spec.MarginBottom * k,
                    s.Width - (spec.MarginLeft + spec.MarginRight) * k,
                    s.Height - (spec.MarginTop + spec.MarginBottom) * k, "KHUNG_TEN");

                var onSheet = result.Placements.Select((p, i) => (p, i)).Where(t => t.p.Sheet == s.Index).ToList();
                var from = views[onSheet.First().i].Line.Station.ToChainageString();
                var to = views[onSheet.Last().i].Line.Station.ToChainageString();
                draw.TitleBlock(s.X + s.Width - spec.MarginRight * k, s.Y + spec.MarginBottom * k, k,
                    spec.TitleBlockWidth, spec.TitleBlockHeight,
                    $"TRẮC NGANG TUYẾN {alignment.Name.ToUpperInvariant()}",
                    $"Từ {from} đến {to}",
                    $"TỈ LỆ 1:{scale}",
                    $"TỜ {s.Index + 1}/{total}");
            }

            tr.Commit();

            // 5. Layout + viewport (sau commit để các đối tượng đã có trong Model).
            if (makeLayouts == "Co")
                CreateLayouts(db, ed, result, spec, $"TN {alignment.Name}");

            ed.WriteMessage($"\nĐã dàn {views.Count} trắc ngang lên {total} tờ {spec.Name}, tỉ lệ 1:{scale}.");
        }
    }

    internal static void CreateLayouts(Database db, Editor ed, SheetLayoutResult result, SheetSpec spec, string prefix)
    {
        var lm = LayoutManager.Current;
        using var tr = db.TransactionManager.StartTransaction();
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var dict = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
        foreach (DBDictionaryEntry e in dict) existing.Add(e.Key);

        foreach (var s in result.Sheets)
        {
            var name = $"{prefix} - {s.Index + 1:00}";
            for (var n = 2; existing.Contains(name); n++) name = $"{prefix} - {s.Index + 1:00} ({n})";
            existing.Add(name);

            var layoutId = lm.CreateLayout(name);
            var layout = (Layout)tr.GetObject(layoutId, OpenMode.ForWrite);
            var space = (BlockTableRecord)tr.GetObject(layout.BlockTableRecordId, OpenMode.ForWrite);

            // Xoá viewport mặc định (nếu có) rồi tạo viewport phủ đúng khổ giấy, tỉ lệ cố định.
            foreach (ObjectId id in space)
            {
                if (tr.GetObject(id, OpenMode.ForRead) is Viewport vp0 && vp0.Number != 1)
                {
                    vp0.UpgradeOpen();
                    vp0.Erase();
                }
            }

            var vp = new Viewport
            {
                CenterPoint = new Point3d(spec.PaperWidth / 2, spec.PaperHeight / 2, 0),
                Width = spec.PaperWidth,
                Height = spec.PaperHeight,
            };
            space.AppendEntity(vp);
            tr.AddNewlyCreatedDBObject(vp, true);
            vp.ViewCenter = new Point2d(s.X + s.Width / 2, s.Y + s.Height / 2);
            vp.CustomScale = 1.0 / s.ScaleFactor;
            vp.Locked = true;
            vp.On = true;
        }
        tr.Commit();
        ed.WriteMessage($"\nĐã tạo {result.Sheets.Count} layout. Chọn máy in và khổ giấy {spec.Name} trong Page Setup trước khi in.");
    }

    internal static string? PromptKeyword(Editor ed, string message, string[] keywords, string def)
    {
        var opts = new PromptKeywordOptions(message) { AllowNone = true };
        foreach (var k in keywords) opts.Keywords.Add(k);
        opts.Keywords.Default = def;
        var res = ed.GetKeywords(opts);
        if (res.Status == PromptStatus.None) return def;
        return res.Status == PromptStatus.OK ? res.StringResult : null;
    }

    private static SampleLineGroup? PromptSampleLineGroup(Editor ed, Transaction tr, Alignment alignment)
    {
        var groups = alignment.GetSampleLineGroupIds().Cast<ObjectId>()
            .Select(id => (SampleLineGroup)tr.GetObject(id, OpenMode.ForRead)).ToList();
        if (groups.Count == 0)
        {
            ed.WriteMessage("\nTuyến chưa có nhóm sample line (chạy TCVN_NHAPTN trước).");
            return null;
        }
        if (groups.Count == 1) return groups[0];
        for (var i = 0; i < groups.Count; i++) ed.WriteMessage($"\n  {i + 1}. {groups[i].Name}");
        var gi = ed.GetInteger(new PromptIntegerOptions($"\nChọn nhóm [1-{groups.Count}] <1>: ")
            { LowerLimit = 1, UpperLimit = groups.Count, DefaultValue = 1, UseDefaultValue = true });
        return gi.Status == PromptStatus.OK ? groups[gi.Value - 1] : null;
    }
}
