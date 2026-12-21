using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using RoadTcvn.Core.Standards;

namespace RoadTcvn.Civil.Commands;

internal static class CivilSectionHelpers
{
    /// <summary>
    /// Trắc dọc tự nhiên do TCVN_NHAPTD tạo cũng là layout profile (kiểu FG) nên phân biệt bằng tiền tố "TN_".
    /// </summary>
    public static bool IsGroundProfileName(string name) =>
        name.StartsWith("TN_", System.StringComparison.OrdinalIgnoreCase);

    public static string PluginDirectory =>
        System.IO.Path.GetDirectoryName(typeof(CivilSectionHelpers).Assembly.Location)!;

    /// <summary>Hỏi chọn mặt cắt điển hình theo mã (III-DB, IV-MN...).</summary>
    public static TypicalSection? PromptTypicalSection(Editor ed, out TypicalSectionLibrary lib)
    {
        lib = TypicalSectionLibrary.Load(PluginDirectory);
        if (!lib.Verified)
            ed.WriteMessage($"\n[Lưu ý] Kích thước mặt cắt điển hình ({lib.Code}) chưa được đối chiếu với tiêu chuẩn gốc.");
        foreach (var s in lib.Sections)
            ed.WriteMessage($"\n  {s.Id,-8} {s.Name}: {s.LaneCount}x{s.LaneWidth}m, lề gia cố {s.PavedShoulderWidth}m, B nền {s.RoadbedWidth:0.##}m");

        var opts = new PromptStringOptions($"\nMã mặt cắt <{lib.Sections.First().Id}>: ") { AllowSpaces = false };
        var res = ed.GetString(opts);
        if (res.Status != PromptStatus.OK) return null;
        var id = string.IsNullOrWhiteSpace(res.StringResult) ? lib.Sections.First().Id : res.StringResult.Trim();
        try
        {
            return lib.Find(id);
        }
        catch (KeyNotFoundException ex)
        {
            ed.WriteMessage($"\n{ex.Message}");
            return null;
        }
    }

    /// <summary>Hỏi chọn trắc dọc thiết kế (layout profile) của tuyến.</summary>
    public static ObjectId PromptDesignProfile(Editor ed, Transaction tr, Autodesk.Civil.DatabaseServices.Alignment alignment)
    {
        var profiles = alignment.GetProfileIds().Cast<ObjectId>()
            .Select(id => (Autodesk.Civil.DatabaseServices.Profile)tr.GetObject(id, OpenMode.ForRead))
            .Where(p => p.ProfileType == Autodesk.Civil.DatabaseServices.ProfileType.FG && !IsGroundProfileName(p.Name))
            .ToList();
        if (profiles.Count == 0)
        {
            ed.WriteMessage("\nTuyến chưa có trắc dọc thiết kế (layout profile).");
            return ObjectId.Null;
        }
        if (profiles.Count == 1) return profiles[0].ObjectId;

        for (var i = 0; i < profiles.Count; i++) ed.WriteMessage($"\n  {i + 1}. {profiles[i].Name}");
        var opts = new PromptIntegerOptions($"\nChọn trắc dọc thiết kế [1-{profiles.Count}] <1>: ")
        {
            LowerLimit = 1, UpperLimit = profiles.Count, DefaultValue = 1, UseDefaultValue = true,
        };
        var res = ed.GetInteger(opts);
        return res.Status == PromptStatus.OK ? profiles[res.Value - 1].ObjectId : ObjectId.Null;
    }
}
