using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.Civil.DatabaseServices;

namespace RoadTcvn.Civil.Commands;

internal static class CivilHelpers
{
    public static ObjectId PromptAlignment(Editor ed, string message = "\nChọn tuyến (Alignment): ")
    {
        var opts = new PromptEntityOptions(message);
        opts.SetRejectMessage("\nĐối tượng không phải Alignment.");
        opts.AddAllowedClass(typeof(Alignment), exactMatch: false);
        var res = ed.GetEntity(opts);
        return res.Status == PromptStatus.OK ? res.ObjectId : ObjectId.Null;
    }

    public static string? PromptOpenFile(Editor ed, string title, string filter = "csv;txt")
    {
        var opts = new PromptOpenFileOptions(title) { Filter = $"Số liệu ({filter})|*.{filter.Replace(";", ";*.")}|Tất cả|*.*" };
        var res = ed.GetFileNameForOpen(opts);
        return res.Status == PromptStatus.OK ? res.StringResult : null;
    }
}
