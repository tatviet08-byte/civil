using System;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Import;
using RoadTcvn.Core.Models;
using CoreStation = RoadTcvn.Core.Models.Station;

namespace RoadTcvn.Civil.Commands;

public sealed class ImportCommands
{
    /// <summary>Nhập trắc dọc tự nhiên từ CSV/TXT và tạo Profile trên tuyến đã chọn.</summary>
    [CommandMethod("TCVN_NHAPTD")]
    public void ImportGroundProfile()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;

        var path = CivilHelpers.PromptOpenFile(ed, "Chọn file trắc dọc tự nhiên");
        if (path == null) return;
        if (!CivilHelpers.TryPromptSheet(ed, path, out var sheet)) return;

        var modeOpts = new PromptKeywordOptions("\nCột 2 là [LyTrinh/KhoangCachLe] <LyTrinh>: ");
        modeOpts.Keywords.Add("LyTrinh");
        modeOpts.Keywords.Add("KhoangCachLe");
        modeOpts.Keywords.Default = "LyTrinh";
        modeOpts.AllowNone = true;
        var modeRes = ed.GetKeywords(modeOpts);
        if (modeRes.Status != PromptStatus.OK && modeRes.Status != PromptStatus.None) return;

        var reader = new ProfileTextReader
        {
            Mode = modeRes.StringResult == "KhoangCachLe"
                ? ProfileTextReader.DistanceMode.Incremental
                : ProfileTextReader.DistanceMode.Chainage,
        };

        System.Collections.Generic.IReadOnlyList<CoreStation> stations;
        try
        {
            stations = reader.Read(path, sheet);
        }
        catch (System.Exception ex) when (ex is ImportException || ex is System.IO.IOException || ex is System.NotSupportedException)
        {
            ed.WriteMessage($"\nLỗi đọc file: {ex.Message}");
            return;
        }

        if (stations.Count < 2)
        {
            ed.WriteMessage("\nFile cần ít nhất 2 cọc.");
            return;
        }

        var civilDoc = CivilApplication.ActiveDocument;
        using var tr = db.TransactionManager.StartTransaction();
        var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);

        var outside = stations.Where(s => s.Chainage < alignment.StartingStation - 1e-6 ||
                                          s.Chainage > alignment.EndingStation + 1e-6).ToList();
        if (outside.Count > 0)
            ed.WriteMessage($"\nCảnh báo: {outside.Count} cọc nằm ngoài phạm vi tuyến, sẽ bỏ qua (vd {outside[0]}).");

        var styleId = civilDoc.Styles.ProfileStyles[0];
        var labelSetId = civilDoc.Styles.LabelSetStyles.ProfileLabelSetStyles[0];
        var name = $"TN_{System.IO.Path.GetFileNameWithoutExtension(path)}";

        var profileId = Profile.CreateByLayout(name, alignmentId, db.Clayer, styleId, labelSetId);
        var profile = (Profile)tr.GetObject(profileId, OpenMode.ForWrite);

        var added = 0;
        foreach (var s in stations.Except(outside))
        {
            profile.PVIs.AddPVI(s.Chainage, s.GroundElevation);
            added++;
        }

        tr.Commit();
        ed.WriteMessage($"\nĐã tạo trắc dọc '{name}' với {added} cọc.");
    }
}
