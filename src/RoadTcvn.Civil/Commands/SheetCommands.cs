using System.Linq;
using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using Autodesk.Civil.DatabaseServices;

namespace RoadTcvn.Civil.Commands;

public sealed class SheetCommands
{
    /// <summary>Vẽ khung trắc dọc (profile view) cho toàn tuyến tại điểm chọn.</summary>
    [CommandMethod("TCVN_VETD")]
    public void DrawProfileView()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;
        var pt = ed.GetPoint("\nĐiểm đặt trắc dọc (góc dưới trái): ");
        if (pt.Status != PromptStatus.OK) return;

        using (doc.LockDocument())
        using (var tr = doc.Database.TransactionManager.StartTransaction())
        {
            var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);
            var viewId = ProfileView.Create(alignmentId, pt.Value);
            var view = (ProfileView)tr.GetObject(viewId, OpenMode.ForWrite);
            view.Name = $"TD_{alignment.Name}";
            tr.Commit();
            ed.WriteMessage($"\nĐã vẽ trắc dọc '{view.Name}'.");
        }
    }

    /// <summary>
    /// Vẽ hàng loạt trắc ngang cho một nhóm sample line.
    /// Có file template + tên layout dàn trang: dàn theo khổ giấy (production).
    /// Không có: xếp lưới nháp (draft) trong Model.
    /// </summary>
    [CommandMethod("TCVN_VETN")]
    public void DrawSectionViews()
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        var ed = doc.Editor;

        var alignmentId = CivilHelpers.PromptAlignment(ed);
        if (alignmentId.IsNull) return;

        using (doc.LockDocument())
        using (var tr = doc.Database.TransactionManager.StartTransaction())
        {
            var alignment = (Alignment)tr.GetObject(alignmentId, OpenMode.ForRead);
            var groups = alignment.GetSampleLineGroupIds().Cast<ObjectId>()
                .Select(id => (SampleLineGroup)tr.GetObject(id, OpenMode.ForRead)).ToList();
            if (groups.Count == 0)
            {
                ed.WriteMessage("\nTuyến chưa có nhóm sample line (chạy TCVN_NHAPTN trước).");
                return;
            }
            var group = groups[0];
            if (groups.Count > 1)
            {
                for (var i = 0; i < groups.Count; i++) ed.WriteMessage($"\n  {i + 1}. {groups[i].Name}");
                var gi = ed.GetInteger(new PromptIntegerOptions($"\nChọn nhóm [1-{groups.Count}] <1>: ")
                    { LowerLimit = 1, UpperLimit = groups.Count, DefaultValue = 1, UseDefaultValue = true });
                if (gi.Status != PromptStatus.OK) return;
                group = groups[gi.Value - 1];
            }

            var placement = new SectionViewGroupCreationPlacementOptions();
            var tpl = ed.GetString(new PromptStringOptions("\nFile template dàn trang (.dwt) <Enter = xếp nháp trong Model>: ") { AllowSpaces = true });
            if (tpl.Status != PromptStatus.OK) return;
            var template = tpl.StringResult.Trim().Trim('"');
            if (template.Length > 0)
            {
                if (!System.IO.File.Exists(template))
                {
                    ed.WriteMessage($"\nKhông thấy file {template}.");
                    return;
                }
                var layouts = placement.GetAvailableLayoutNames(template);
                if (layouts.Length == 0)
                {
                    ed.WriteMessage("\nTemplate không có layout dàn trắc ngang nào.");
                    return;
                }
                for (var i = 0; i < layouts.Length; i++) ed.WriteMessage($"\n  {i + 1}. {layouts[i]}");
                var li = ed.GetInteger(new PromptIntegerOptions($"\nChọn layout [1-{layouts.Length}] <1>: ")
                    { LowerLimit = 1, UpperLimit = layouts.Length, DefaultValue = 1, UseDefaultValue = true });
                if (li.Status != PromptStatus.OK) return;
                placement.UseProductionPlacement(template, layouts[li.Value - 1]);
            }
            else
            {
                placement.UseDraftPlacement();
            }

            var pt = ed.GetPoint("\nĐiểm đặt nhóm trắc ngang: ");
            if (pt.Status != PromptStatus.OK) return;

            var range = new SectionViewGroupCreationRangeOptions(group.ObjectId);
            var created = group.SectionViewGroups.Add(pt.Value, alignment.StartingStation, alignment.EndingStation, range, placement);
            tr.Commit();
            ed.WriteMessage($"\nĐã vẽ nhóm trắc ngang cho '{group.Name}' ({(template.Length > 0 ? "dàn theo khổ giấy" : "xếp nháp")}).");
        }
    }
}
