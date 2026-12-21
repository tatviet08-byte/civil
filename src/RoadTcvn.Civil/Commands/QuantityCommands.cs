using System.Collections.Generic;
using System.IO;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Import;
using RoadTcvn.Core.Models;
using RoadTcvn.Core.Quantities;

namespace RoadTcvn.Civil.Commands;

public sealed class QuantityCommands
{
    /// <summary>
    /// Tính khối lượng đào/đắp nền đường: trắc ngang tự nhiên (file) + cao độ tim từ trắc dọc thiết kế
    /// + mặt cắt điển hình. Diện tích lấy theo mặt hoàn thiện (chưa trừ kết cấu áo đường).
    /// Xuất CSV cạnh file số liệu.
    /// </summary>
    [CommandMethod("TCVN_KHOILUONG")]
    public void ComputeEarthwork()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;
        var path = CivilHelpers.PromptOpenFile(ed, "Chọn file trắc ngang tự nhiên");
        if (path == null) return;
        if (!CivilHelpers.TryPromptSheet(ed, path, out var sheet)) return;

        IReadOnlyList<CrossSectionData> sections;
        try
        {
            sections = new CrossSectionTextReader().Read(path, sheet);
        }
        catch (System.Exception ex) when (ex is ImportException || ex is IOException || ex is System.NotSupportedException)
        {
            ed.WriteMessage($"\nLỗi đọc file: {ex.Message}");
            return;
        }

        var typical = CivilSectionHelpers.PromptTypicalSection(ed, out _);
        if (typical == null) return;

        using var tr = doc.Database.TransactionManager.StartTransaction();
        var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);
        var profileId = CivilSectionHelpers.PromptDesignProfile(ed, tr, alignment);
        if (profileId.IsNull) return;
        var profile = (Profile)tr.GetObject(profileId, OpenMode.ForRead);

        var areas = new List<StationArea>();
        var warnings = 0;
        foreach (var sec in sections)
        {
            if (sec.Chainage < profile.StartingStation - 1e-6 || sec.Chainage > profile.EndingStation + 1e-6)
            {
                ed.WriteMessage($"\n[Bỏ qua] {sec.StationName}: ngoài phạm vi trắc dọc thiết kế.");
                warnings++;
                continue;
            }
            var zDesign = profile.ElevationAt(sec.Chainage);
            var design = typical.Design(zDesign, sec.Points);
            if (!design.LeftReachedGround || !design.RightReachedGround)
            {
                ed.WriteMessage($"\n[Cảnh báo] {sec.StationName}: taluy chưa chạm đất tự nhiên ({(design.LeftReachedGround ? "" : "trái ")}{(design.RightReachedGround ? "" : "phải")}), cần đo rộng thêm.");
                warnings++;
            }
            var a = SectionArea.Compute(sec.Points, design.Points);
            areas.Add(new StationArea(sec.StationName, sec.Chainage, a.Cut, a.Fill));
        }
        tr.Commit();

        if (areas.Count == 0)
        {
            ed.WriteMessage("\nKhông tính được cọc nào.");
            return;
        }

        var rows = VolumeTable.Build(areas);
        var outPath = Path.Combine(Path.GetDirectoryName(path)!,
            $"{Path.GetFileNameWithoutExtension(path)}_khoi-luong_{typical.Id}.csv");
        QuantityCsv.Write(outPath, rows, $"Bảng khối lượng đào đắp - tuyến {alignment.Name} - mặt cắt {typical.Name}");

        var last = rows[rows.Count - 1];
        ed.WriteMessage($"\nTổng đào {last.CumulativeCut:0.00} m3, tổng đắp {last.CumulativeFill:0.00} m3 ({rows.Count} cọc, {warnings} cảnh báo).");
        ed.WriteMessage($"\nĐã ghi: {outPath}");
    }
}
