using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Intersections;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Civil.Commands;

public sealed class IntersectionCommands
{
    /// <summary>
    /// Vẽ bình đồ nút giao cùng mức giữa tuyến chính và tuyến nhánh: mép đường, cong rẽ bán kính R,
    /// ký hiệu tiếp đầu/tiếp cuối, ghi chú R và bảng thông số (góc giao, R, T, K, P, lý trình, toạ độ).
    /// Ngã ba được nhận ra tự động khi tuyến nhánh bắt đầu hoặc kết thúc tại tuyến chính.
    /// </summary>
    [CommandMethod("TCVN_NUTGIAO")]
    public void DrawIntersection()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

        var mainId = CivilHelpers.PromptAlignment(ed, "\nChọn tuyến chính: ");
        if (mainId.IsNull) return;
        var branchId = CivilHelpers.PromptAlignment(ed, "\nChọn tuyến nhánh: ");
        if (branchId.IsNull) return;
        if (mainId == branchId)
        {
            ed.WriteMessage("\nHai tuyến phải khác nhau.");
            return;
        }

        var wMain = PromptPositive(ed, "\nBề rộng mặt đường tuyến chính, mép tới mép (m) <7.0>: ", 7.0);
        if (wMain == null) return;
        var wBranch = PromptPositive(ed, "\nBề rộng mặt đường tuyến nhánh, mép tới mép (m) <7.0>: ", 7.0);
        if (wBranch == null) return;
        var radius = PromptPositive(ed, "\nBán kính cong rẽ R (m) <15>: ", 15);
        if (radius == null) return;
        var armLength = PromptPositive(ed, "\nChiều dài vẽ mỗi nhánh tính từ tâm nút (m) <60>: ", 60);
        if (armLength == null) return;
        var scaleRes = ed.GetInteger(new PromptIntegerOptions("\nTỉ lệ bản vẽ 1:<500> (để tính cỡ chữ): ")
            { DefaultValue = 500, UseDefaultValue = true, AllowNegative = false, AllowZero = false });
        if (scaleRes.Status != PromptStatus.OK) return;

        var units = DrawingHelpers.UnitsPerMeter(db);
        var k = scaleRes.Value / 1000.0 * units; // đơn vị bản vẽ / mm giấy

        using (doc.LockDocument())
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var main = (Alignment)tr.GetObject(mainId, OpenMode.ForRead);
            var branch = (Alignment)tr.GetObject(branchId, OpenMode.ForRead);

            var pts = new Point3dCollection();
            main.IntersectWith(branch, Intersect.OnBothOperands, pts, IntPtr.Zero, IntPtr.Zero);
            if (pts.Count == 0)
            {
                ed.WriteMessage("\nHai tuyến không cắt nhau.");
                return;
            }
            var p = pts[0];
            if (pts.Count > 1) ed.WriteMessage($"\nHai tuyến cắt nhau tại {pts.Count} điểm, dùng điểm đầu tiên.");

            double staMain = 0, offMain = 0, staBranch = 0, offBranch = 0;
            main.StationOffset(p.X, p.Y, ref staMain, ref offMain);
            branch.StationOffset(p.X, p.Y, ref staBranch, ref offBranch);

            var arms = new List<Arm>();
            AddArms(arms, main, staMain, "Chính", wMain.Value / 2 * units);
            AddArms(arms, branch, staBranch, "Nhánh", wBranch.Value / 2 * units);

            IntersectionResult result;
            try
            {
                result = IntersectionGeometry.Compute(new Vec2(p.X, p.Y), arms, (_, _) => radius.Value * units);
            }
            catch (ArgumentException ex)
            {
                ed.WriteMessage($"\n{ex.Message}");
                return;
            }

            var draw = new DrawingHelpers(db, tr);
            var L = armLength.Value * units;

            // 1. Mép đường: đoạn thẳng từ tiếp điểm (hoặc từ tâm nếu không có cong) ra ngoài.
            foreach (var arm in result.Arms)
            {
                foreach (var left in new[] { true, false })
                {
                    var off = (left ? 1 : -1) * (left ? arm.HalfWidthLeft : arm.HalfWidthRight);
                    var hasCorner = result.Corners.Any(c => left ? c.FromArm == arm.Name : c.ToArm == arm.Name);
                    var from = hasCorner ? result.TrimDistance(arm, left) : 0; // phía thẳng của ngã ba: mép chạy liền qua tâm
                    if (from >= L) continue;
                    var a = result.Center + arm.Dir * from + arm.Dir.Left * off;
                    var b = result.Center + arm.Dir * L + arm.Dir.Left * off;
                    draw.Line(P3(a), P3(b), "TK_MEPDUONG");
                }
                // tim nhánh
                draw.Line(P3(result.Center), P3(result.Center + arm.Dir * L), "TK_TIMTUYEN");
            }

            // 2. Cong rẽ, ký hiệu và ghi chú.
            var n = 0;
            foreach (var c in result.Corners)
            {
                n++;
                draw.Arc(new Point3d(c.Center.X, c.Center.Y, 0), c.Radius, c.StartAngle, c.EndAngle, "TK_MEPDUONG");
                var mid = c.Center + Vec2.FromAngle(c.StartAngle + c.Deflection / 2) * c.Radius;
                draw.Text($"R{n}={c.Radius / units:0.##}", P3(mid + (mid - c.Center).Unit * (2 * k)), 2.5 * k, "GHICHU_CHU",
                    TextHorizontalMode.TextCenter, TextVerticalMode.TextVerticalMid);
                Mark(draw, c.TangentPointFrom, k, $"TĐ{n}");
                Mark(draw, c.TangentPointTo, k, $"TC{n}");
            }

            // 3. Bảng thông số.
            var tablePt = ed.GetPoint("\nĐiểm đặt bảng thông số (góc trên trái) <bỏ qua>: ");
            if (tablePt.Status == PromptStatus.OK)
                AddTable(db, tr, tablePt.Value, k, units, result, main, branch, staMain, staBranch);

            tr.Commit();
            ed.WriteMessage($"\nĐã vẽ nút giao {main.Name} x {branch.Name}: {result.Arms.Count} nhánh, góc giao {result.CrossingAngleDeg:0.00}°, {result.Corners.Count} cong rẽ.");
            ed.WriteMessage($"\nTâm nút: {main.Name} {staMain.ToChainageString()}, {branch.Name} {staBranch.ToChainageString()}.");
        }
    }

    /// <summary>Thêm nhánh "+" (lý trình tăng) và "−" (lý trình giảm), bỏ nhánh không tồn tại khi tuyến dừng tại nút.</summary>
    private static void AddArms(List<Arm> arms, Alignment al, double sta, string label, double halfWidth)
    {
        const double tol = 1.0;
        var dir = TangentAngle(al, sta);
        if (al.EndingStation - sta > tol)
            arms.Add(new Arm($"{label} (về cuối tuyến)", dir, halfWidth, halfWidth, sta, +1));
        if (sta - al.StartingStation > tol)
            arms.Add(new Arm($"{label} (về đầu tuyến)", dir + Math.PI, halfWidth, halfWidth, sta, -1));
    }

    private static double TangentAngle(Alignment al, double sta)
    {
        var d = Math.Min(1.0, (al.EndingStation - al.StartingStation) / 10);
        var s0 = Math.Max(al.StartingStation, sta - d);
        var s1 = Math.Min(al.EndingStation, sta + d);
        double x0 = 0, y0 = 0, x1 = 0, y1 = 0;
        al.PointLocation(s0, 0, ref x0, ref y0);
        al.PointLocation(s1, 0, ref x1, ref y1);
        return Math.Atan2(y1 - y0, x1 - x0);
    }

    private static void Mark(DrawingHelpers draw, Vec2 p, double k, string label)
    {
        draw.Add(new Circle(P3(p), Vector3d.ZAxis, 0.8 * k), "GHICHU_CHU");
        draw.Text(label, P3(p + new Vec2(1.5 * k, 1.5 * k)), 2.0 * k, "GHICHU_CHU");
    }

    private static Point3d P3(Vec2 v) => new(v.X, v.Y, 0);

    private static double? PromptPositive(Editor ed, string msg, double def)
    {
        var r = ed.GetDouble(new PromptDoubleOptions(msg) { DefaultValue = def, UseDefaultValue = true, AllowNegative = false, AllowZero = false });
        return r.Status == PromptStatus.OK ? r.Value : (double?)null;
    }

    private static void AddTable(Database db, Transaction tr, Point3d at, double k, double units, IntersectionResult r,
        Alignment main, Alignment branch, double staMain, double staBranch)
    {
        var c = CultureInfo.InvariantCulture;
        string F(double v, string fmt = "0.00") => v.ToString(fmt, c);
        string Deg(double rad)
        {
            var deg = rad * 180 / Math.PI;
            var d = (int)Math.Floor(deg);
            var mTotal = (deg - d) * 60;
            var m = (int)Math.Floor(mTotal);
            var s = (mTotal - m) * 60;
            if (s >= 59.995) { s = 0; m++; }
            if (m >= 60) { m = 0; d++; }
            return $"{d}°{m:00}'{s:00}\"";
        }

        string[] header = { "Cong", "Giữa nhánh", "Góc chuyển θ", "R (m)", "T (m)", "K (m)", "P (m)", "Lý trình TĐ", "Lý trình TC", "Tâm X (Bắc)", "Tâm Y (Đông)" };
        var rows = r.Corners.Count + 4;
        var table = new Autodesk.AutoCAD.DatabaseServices.Table
        {
            Position = at,
            TableStyle = db.Tablestyle,
        };
        table.SetSize(rows, header.Length);
        table.SetRowHeight(7 * k);
        table.SetColumnWidth(18 * k);
        table.Columns[1].Width = 45 * k;
        table.Columns[7].Width = 26 * k;
        table.Columns[8].Width = 26 * k;
        table.Columns[9].Width = 30 * k;
        table.Columns[10].Width = 30 * k;

        void Cell(int row, int col, string text, double h = 2.5)
        {
            table.Cells[row, col].TextString = text;
            table.Cells[row, col].TextHeight = h * k;
            table.Cells[row, col].Alignment = CellAlignment.MiddleCenter;
        }

        table.MergeCells(CellRange.Create(table, 0, 0, 0, header.Length - 1));
        Cell(0, 0, $"BẢNG THÔNG SỐ NÚT GIAO {main.Name.ToUpperInvariant()} x {branch.Name.ToUpperInvariant()}", 3.5);

        table.MergeCells(CellRange.Create(table, 1, 0, 1, header.Length - 1));
        // Toạ độ theo quy ước trắc địa VN: X hướng Bắc (= Y của AutoCAD), Y hướng Đông (= X của AutoCAD).
        Cell(1, 0, $"Góc giao {F(r.CrossingAngleDeg)}° | Tâm nút: {main.Name} {staMain.ToChainageString()}, {branch.Name} {staBranch.ToChainageString()} | X={F(r.Center.Y / units, "0.000")}, Y={F(r.Center.X / units, "0.000")}");

        for (var i = 0; i < header.Length; i++) Cell(2, i, header[i]);

        var row = 3;
        var n = 0;
        foreach (var cc in r.Corners)
        {
            n++;
            Cell(row, 0, $"R{n}");
            Cell(row, 1, $"{cc.FromArm} / {cc.ToArm}", 2.0);
            Cell(row, 2, Deg(cc.Deflection));
            Cell(row, 3, F(cc.Radius / units));
            Cell(row, 4, F(cc.Tangent / units));
            Cell(row, 5, F(cc.ArcLength / units));
            Cell(row, 6, F(cc.External / units));
            Cell(row, 7, (cc.StationFrom / units).ToChainageString());
            Cell(row, 8, (cc.StationTo / units).ToChainageString());
            Cell(row, 9, F(cc.Center.Y / units, "0.000"));
            Cell(row, 10, F(cc.Center.X / units, "0.000"));
            row++;
        }

        table.MergeCells(CellRange.Create(table, row, 0, row, header.Length - 1));
        Cell(row, 0, "Ghi chú: TĐ = tiếp đầu, TC = tiếp cuối, T = tiếp tuyến, K = chiều dài cung, P = phân cự. Lý trình TĐ/TC chiếu vuông góc lên tim tuyến tương ứng.", 2.0);
        table.Cells[row, 0].Alignment = CellAlignment.MiddleLeft;

        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
        var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
        if (lt.Has("GHICHU_BANGBIEU")) table.Layer = "GHICHU_BANGBIEU";
        table.GenerateLayout();
        ms.AppendEntity(table);
        tr.AddNewlyCreatedDBObject(table, true);
    }
}
