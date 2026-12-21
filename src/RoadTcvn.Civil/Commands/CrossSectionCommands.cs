using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;
using RoadTcvn.Core.Import;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Civil.Commands;

public sealed class CrossSectionCommands
{
    /// <summary>
    /// Nhập trắc ngang tự nhiên: dựng mặt phủ (TIN surface) từ các điểm trắc ngang
    /// và tạo nhóm sample line tại từng cọc, lấy mẫu mặt phủ vừa tạo.
    /// </summary>
    [CommandMethod("TCVN_NHAPTN")]
    public void ImportGroundCrossSections()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;
        var db = doc.Database;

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
        catch (System.Exception ex) when (ex is ImportException || ex is System.IO.IOException || ex is NotSupportedException)
        {
            ed.WriteMessage($"\nLỗi đọc file: {ex.Message}");
            return;
        }
        if (sections.Count == 0)
        {
            ed.WriteMessage("\nFile không có trắc ngang nào.");
            return;
        }

        var baseName = System.IO.Path.GetFileNameWithoutExtension(path);
        using var tr = db.TransactionManager.StartTransaction();
        var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);

        // 1. Đổi (lý trình, lệch tim, cao độ) sang toạ độ thực và dựng mặt phủ.
        var points = new Point3dCollection();
        var used = new List<CrossSectionData>();
        var skipped = 0;
        foreach (var sec in sections)
        {
            if (sec.Chainage < alignment.StartingStation - 1e-6 || sec.Chainage > alignment.EndingStation + 1e-6)
            {
                skipped++;
                continue;
            }
            used.Add(sec);
            foreach (var p in sec.Points)
            {
                double x = 0, y = 0;
                alignment.PointLocation(sec.Chainage, p.Offset, ref x, ref y);
                points.Add(new Point3d(x, y, p.Elevation));
            }
        }
        if (skipped > 0)
            ed.WriteMessage($"\nCảnh báo: bỏ qua {skipped} trắc ngang nằm ngoài phạm vi tuyến.");
        if (used.Count == 0)
        {
            ed.WriteMessage("\nKhông có trắc ngang nào nằm trên tuyến.");
            return;
        }

        var surfaceName = UniqueName($"TN_{baseName}", n => SurfaceExists(tr, db, n));
        var surfaceId = TinSurface.Create(db, surfaceName);
        var surface = (TinSurface)tr.GetObject(surfaceId, OpenMode.ForWrite);
        surface.AddVertices(points);

        // 2. Nhóm sample line tại từng cọc, bề rộng theo điểm xa nhất mỗi bên.
        var groupName = UniqueName($"TN_{baseName}", n => alignment.GetSampleLineGroupIds()
            .Cast<ObjectId>().Any(id => ((SampleLineGroup)tr.GetObject(id, OpenMode.ForRead)).Name == n));
        var groupId = SampleLineGroup.Create(groupName, alignmentId);

        var lineNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var sec in used)
        {
            var left = Math.Min(sec.Points.Min(p => p.Offset), -1.0);
            var right = Math.Max(sec.Points.Max(p => p.Offset), 1.0);
            double xl = 0, yl = 0, xr = 0, yr = 0;
            alignment.PointLocation(sec.Chainage, left, ref xl, ref yl);
            alignment.PointLocation(sec.Chainage, right, ref xr, ref yr);
            var line = new Point2dCollection { new Point2d(xl, yl), new Point2d(xr, yr) };
            var lineName = UniqueName(SafeName(sec.StationName, sec.Chainage), lineNames.Contains);
            lineNames.Add(lineName);
            SampleLine.Create(lineName, groupId, line);
        }

        // 3. Lấy mẫu mặt phủ tự nhiên cho nhóm sample line.
        var group = (SampleLineGroup)tr.GetObject(groupId, OpenMode.ForWrite);
        foreach (SectionSource source in group.GetSectionSources())
        {
            if (source.SourceId == surfaceId) source.IsSampled = true;
        }

        tr.Commit();
        ed.WriteMessage($"\nĐã tạo mặt phủ '{surfaceName}' ({points.Count} điểm) và nhóm sample line '{groupName}' ({used.Count} cọc).");
    }

    private static bool SurfaceExists(Transaction tr, Database db, string name)
    {
        foreach (ObjectId id in Autodesk.Civil.ApplicationServices.CivilApplication.ActiveDocument.GetSurfaceIds())
            if (((Autodesk.Civil.DatabaseServices.Surface)tr.GetObject(id, OpenMode.ForRead)).Name == name) return true;
        return false;
    }

    private static string UniqueName(string name, Func<string, bool> exists)
    {
        if (!exists(name)) return name;
        for (var i = 2; ; i++)
            if (!exists($"{name} ({i})")) return $"{name} ({i})";
    }

    /// <summary>Tên sample line: tên cọc, hoặc lý trình nếu tên trống.</summary>
    private static string SafeName(string stationName, double chainage)
    {
        var name = string.IsNullOrWhiteSpace(stationName) ? chainage.ToChainageString() : stationName.Trim();
        foreach (var c in "<>/\\\":;?*|,=`") name = name.Replace(c, '_');
        return name;
    }
}
