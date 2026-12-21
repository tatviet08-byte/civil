using System.Collections.Generic;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.Runtime;
using RoadTcvn.Core.Standards;

namespace RoadTcvn.Civil.Commands;

public sealed class AssemblyCommands
{
    // Subassembly có sẵn của Civil 3D: một liên kết với bề rộng + độ dốc cho trước.
    private const string LinkMacro = "Subassembly.LinkWidthAndSlope";
    // Taluy tới mặt đất (đào/đắp tự chọn theo mặt phủ đích của corridor).
    private const string DaylightMacro = "Subassembly.BasicSideSlopeCutDitch";

    /// <summary>
    /// Tạo Assembly từ mặt cắt điển hình (làn, lề gia cố, lề đất, taluy) bằng subassembly có sẵn của Civil 3D.
    /// </summary>
    [CommandMethod("TCVN_MATCAT")]
    public void CreateAssembly()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

        var typical = CivilSectionHelpers.PromptTypicalSection(ed, out _);
        if (typical == null) return;

        var ptRes = ed.GetPoint("\nĐiểm đặt Assembly: ");
        if (ptRes.Status != PromptStatus.OK) return;

        var civil = CivilApplication.ActiveDocument;
        using (doc.LockDocument())
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var name = $"TCVN_{typical.Id}";
            var asmId = civil.AssemblyCollection.Add(UniqueAssemblyName(civil, tr, name), AssemblyType.UndividedCrownedRoad, ptRes.Value);
            var asm = (Assembly)tr.GetObject(asmId, OpenMode.ForWrite);

            var problems = new List<string>();
            foreach (var side in new[] { SubassemblySideType.Right, SubassemblySideType.Left })
            {
                ObjectId? previous = null;
                void AddLink(string label, double width, double slopePercent)
                {
                    if (width <= 0) return;
                    var id = civil.SubassemblyCollection.ImportStockSubassembly($"{label}_{side}", LinkMacro, ptRes.Value);
                    var sa = (Subassembly)tr.GetObject(id, OpenMode.ForWrite);
                    SetSide(sa, side, problems);
                    SetDouble(sa, "Width", width, problems);
                    SetDouble(sa, "Slope", -slopePercent, problems); // âm = dốc xuống ra ngoài
                    Attach(asm, sa, previous, tr);
                    previous = id;
                }

                AddLink("Lan", typical.HalfCarriageway, typical.LaneSlopePercent);
                AddLink("LeGiaCo", typical.PavedShoulderWidth, typical.PavedShoulderSlopePercent);
                AddLink("LeDat", typical.UnpavedShoulderWidth, typical.UnpavedShoulderSlopePercent);

                var dayId = civil.SubassemblyCollection.ImportStockSubassembly($"Taluy_{side}", DaylightMacro, ptRes.Value);
                var day = (Subassembly)tr.GetObject(dayId, OpenMode.ForWrite);
                SetSide(day, side, problems);
                SetDouble(day, "FillSlope", typical.FillSlope, problems);
                SetDouble(day, "CutSlope", typical.CutSlope, problems);
                Attach(asm, day, previous, tr);
            }

            tr.Commit();
            ed.WriteMessage($"\nĐã tạo Assembly '{asm.Name}' cho {typical.Name} (B nền {typical.RoadbedWidth:0.##} m).");
            foreach (var p in problems) ed.WriteMessage($"\n[Cần kiểm tra] {p}");
        }
    }

    private static void Attach(Assembly asm, Subassembly sa, ObjectId? previous, Transaction tr)
    {
        if (previous == null)
        {
            asm.AddSubassembly(sa.ObjectId); // gắn vào điểm gốc của assembly
        }
        else
        {
            // Gắn vào điểm cuối (mép ngoài) của subassembly trước.
            var prev = (Subassembly)tr.GetObject(previous.Value, OpenMode.ForRead);
            var hook = prev.Points[prev.Points.Count - 1];
            asm.AddSubassembly(sa.ObjectId, hook);
        }
    }

    private static void SetSide(Subassembly sa, SubassemblySideType side, List<string> problems)
    {
        try
        {
            sa.Side = side;
        }
        catch (System.Exception ex)
        {
            problems.Add($"{sa.Name}: không đặt được phía {side} ({ex.Message}).");
        }
    }

    /// <summary>
    /// Đặt tham số số thực. So khớp theo khoá nội bộ hoặc tên hiển thị (bỏ dấu cách, không phân biệt hoa thường),
    /// vì tài liệu Autodesk chỉ công bố tên hiển thị ("Fill Slope"). Không khớp thì ghi lại để báo người dùng.
    /// </summary>
    private static void SetDouble(Subassembly sa, string key, double value, List<string> problems)
    {
        static string Norm(string? s) => (s ?? "").Replace(" ", "").ToUpperInvariant();
        foreach (ParamDouble p in sa.ParamsDouble)
        {
            if (Norm(p.Key) == Norm(key) || Norm(p.DisplayName) == Norm(key))
            {
                p.Value = value;
                return;
            }
        }
        var keys = new List<string>();
        foreach (ParamDouble p in sa.ParamsDouble) keys.Add($"{p.Key} ({p.DisplayName})");
        problems.Add($"{sa.Name}: không có tham số '{key}'. Tham số hiện có: {string.Join(", ", keys)}");
    }

    private static string UniqueAssemblyName(CivilDocument civil, Transaction tr, string name)
    {
        var names = new HashSet<string>();
        foreach (ObjectId id in civil.AssemblyCollection)
            names.Add(((Assembly)tr.GetObject(id, OpenMode.ForRead)).Name);
        if (!names.Contains(name)) return name;
        for (var i = 2; ; i++)
            if (!names.Contains($"{name} ({i})")) return $"{name} ({i})";
    }
}
