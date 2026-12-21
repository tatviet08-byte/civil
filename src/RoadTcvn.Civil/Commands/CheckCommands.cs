using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Models;
using RoadTcvn.Core.Standards;

namespace RoadTcvn.Civil.Commands;

public sealed class CheckCommands
{
    /// <summary>Kiểm tra bán kính cong nằm và độ dốc dọc theo TCVN 4054:2005.</summary>
    [CommandMethod("TCVN_KIEMTRATUYEN")]
    public void CheckAlignment()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;

        var speedOpts = new PromptIntegerOptions("\nTốc độ thiết kế (km/h) <60>: ")
        {
            DefaultValue = 60,
            UseDefaultValue = true,
            AllowNegative = false,
            AllowZero = false,
        };
        var speedRes = ed.GetInteger(speedOpts);
        if (speedRes.Status != PromptStatus.OK) return;

        var standard = DesignStandard.LoadEmbedded("tcvn4054-2005");
        AlignmentChecker checker;
        try
        {
            checker = new AlignmentChecker(standard, speedRes.Value);
        }
        catch (System.ArgumentOutOfRangeException ex)
        {
            ed.WriteMessage($"\n{ex.Message}");
            return;
        }

        if (!standard.Verified)
            ed.WriteMessage($"\n[Lưu ý] Số liệu {standard.Code} trong plugin chưa được đối chiếu với bản gốc.");

        int errors = 0, warnings = 0;
        using var tr = doc.Database.TransactionManager.StartTransaction();
        var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);

        ed.WriteMessage($"\n--- Kiểm tra tuyến '{alignment.Name}', V={speedRes.Value} km/h ---");
        foreach (AlignmentEntity entity in alignment.Entities)
        {
            AlignmentSubEntityArc? arc = null;
            for (var i = 0; i < entity.SubEntityCount; i++)
                if (entity[i] is AlignmentSubEntityArc a) { arc = a; break; }
            if (arc == null) continue;

            var r = checker.CheckRadius(arc.Radius);
            Report(ed, r, $"Cong nằm tại {arc.StartStation.ToChainageString()}", ref errors, ref warnings);
            if (checker.NeedsSuperelevation(arc.Radius))
                ed.WriteMessage("  -> cần bố trí siêu cao.");
        }

        foreach (ObjectId pid in alignment.GetProfileIds())
        {
            var profile = (Profile)tr.GetObject(pid, OpenMode.ForRead);
            if (profile.ProfileType != ProfileType.FG || CivilSectionHelpers.IsGroundProfileName(profile.Name)) continue;
            foreach (ProfilePVI pvi in profile.PVIs)
            {
                if (double.IsNaN(pvi.GradeOut) || double.IsInfinity(pvi.GradeOut)) continue;
                var r = checker.CheckGrade(pvi.GradeOut * 100);
#pragma warning disable CS0618 // RawStation không có ở mọi phiên bản cũ; Station vẫn dùng được.
                var station = pvi.Station;
#pragma warning restore CS0618
                Report(ed, r, $"Dốc dọc '{profile.Name}' sau {station.ToChainageString()}", ref errors, ref warnings);
            }
        }

        tr.Commit();
        ed.WriteMessage($"\nKết quả: {errors} lỗi, {warnings} cảnh báo.\n");
    }

    private static void Report(Editor ed, CheckResult r, string where, ref int errors, ref int warnings)
    {
        if (r.Severity == Severity.Ok) return;
        if (r.Severity == Severity.Error) errors++; else warnings++;
        ed.WriteMessage($"\n[{(r.Severity == Severity.Error ? "LỖI" : "CẢNH BÁO")}] {where}: {r.Message}");
    }
}
