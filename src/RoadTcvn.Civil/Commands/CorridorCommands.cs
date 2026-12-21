using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.ApplicationServices;
using Autodesk.Civil.DatabaseServices;

namespace RoadTcvn.Civil.Commands;

public sealed class CorridorCommands
{
    /// <summary>
    /// Tạo corridor từ tuyến + trắc dọc thiết kế + Assembly, gán mặt phủ tự nhiên làm đích cho taluy,
    /// tạo mặt phủ corridor "Top" và "Datum", rồi rebuild.
    /// </summary>
    [CommandMethod("TCVN_CORRIDOR")]
    public void CreateCorridor()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;
        var civil = CivilApplication.ActiveDocument;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;

        using (doc.LockDocument())
        using (var tr = db.TransactionManager.StartTransaction())
        {
            var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);
            var profileId = CivilSectionHelpers.PromptDesignProfile(ed, tr, alignment);
            if (profileId.IsNull) return;

            var assemblyId = PromptByName(ed, "Assembly", civil.AssemblyCollection.Cast<ObjectId>()
                .Select(id => (id, ((Assembly)tr.GetObject(id, OpenMode.ForRead)).Name)).ToList());
            if (assemblyId.IsNull) return;

            var surfaceId = PromptByName(ed, "mặt phủ tự nhiên (đích taluy)", civil.GetSurfaceIds().Cast<ObjectId>()
                .Select(id => (id, ((Autodesk.Civil.DatabaseServices.Surface)tr.GetObject(id, OpenMode.ForRead)).Name)).ToList());
            if (surfaceId.IsNull) return;

            var freqOpts = new PromptDoubleOptions("\nKhoảng cách áp assembly trên đường thẳng (m) <10>: ")
            {
                DefaultValue = 10, UseDefaultValue = true, AllowNegative = false, AllowZero = false,
            };
            var freq = ed.GetDouble(freqOpts);
            if (freq.Status != PromptStatus.OK) return;

            var name = UniqueCorridorName(civil, tr, $"TCVN_{alignment.Name}");
            var corridorId = civil.CorridorCollection.Add(name);
            var corridor = (Corridor)tr.GetObject(corridorId, OpenMode.ForWrite);

            var baseline = corridor.Baselines.Add("BL_" + alignment.Name, alignmentId, profileId);
            var region = baseline.BaselineRegions.Add("Region1", assemblyId);
            var setting = region.AppliedAssemblySetting;
            setting.FrequencyAlongTangents = freq.Value;
            setting.FrequencyAlongCurves = System.Math.Min(freq.Value, 5);
            setting.FrequencyAlongSpirals = System.Math.Min(freq.Value, 5);
            setting.FrequencyAlongProfileCurves = System.Math.Min(freq.Value, 5);
            setting.AppliedAtHorizontalGeometryPoints = true;
            setting.AppliedAtProfileGeometryPoints = true;
            setting.AppliedAtSuperelevationCriticalPoints = true;

            // Mọi đích kiểu Surface (taluy, rãnh) trỏ về mặt phủ tự nhiên.
            var targets = region.GetTargets();
            var assigned = 0;
            foreach (SubassemblyTargetInfo t in targets)
            {
                if (t.TargetType != SubassemblyLogicalNameType.Surface) continue;
                t.TargetIds = new ObjectIdCollection { surfaceId };
                assigned++;
            }
            region.SetTargets(targets);

            var top = corridor.CorridorSurfaces.Add($"{name}_Top");
            top.AddLinkCode("Top", true);
            var datum = corridor.CorridorSurfaces.Add($"{name}_Datum");
            datum.AddLinkCode("Datum", true);

            corridor.Rebuild();
            tr.Commit();

            ed.WriteMessage($"\nĐã tạo corridor '{name}', {assigned} đích mặt phủ được gán.");
            if (assigned == 0)
                ed.WriteMessage("\n[Cần kiểm tra] Assembly không có subassembly nào cần đích mặt phủ, taluy sẽ không chạm đất.");
        }
    }

    private static ObjectId PromptByName(Editor ed, string what, IReadOnlyList<(ObjectId Id, string Name)> items)
    {
        if (items.Count == 0)
        {
            ed.WriteMessage($"\nBản vẽ chưa có {what}.");
            return ObjectId.Null;
        }
        if (items.Count == 1) return items[0].Id;
        for (var i = 0; i < items.Count; i++) ed.WriteMessage($"\n  {i + 1}. {items[i].Name}");
        var opts = new PromptIntegerOptions($"\nChọn {what} [1-{items.Count}] <1>: ")
        {
            LowerLimit = 1, UpperLimit = items.Count, DefaultValue = 1, UseDefaultValue = true,
        };
        var res = ed.GetInteger(opts);
        return res.Status == PromptStatus.OK ? items[res.Value - 1].Id : ObjectId.Null;
    }

    private static string UniqueCorridorName(CivilDocument civil, Transaction tr, string name)
    {
        var names = new HashSet<string>(civil.CorridorCollection.Cast<ObjectId>()
            .Select(id => ((Corridor)tr.GetObject(id, OpenMode.ForRead)).Name));
        if (!names.Contains(name)) return name;
        for (var i = 2; ; i++)
            if (!names.Contains($"{name} ({i})")) return $"{name} ({i})";
    }
}
