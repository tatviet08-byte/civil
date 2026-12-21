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

    public static string? PromptOpenFile(Editor ed, string title)
    {
        var opts = new PromptOpenFileOptions(title)
        {
            Filter = "Số liệu (*.xlsx;*.csv;*.txt)|*.xlsx;*.csv;*.txt|Tất cả|*.*",
        };
        var res = ed.GetFileNameForOpen(opts);
        return res.Status == PromptStatus.OK ? res.StringResult : null;
    }

    /// <summary>Với file Excel nhiều sheet, hỏi tên sheet. Trả về null = sheet đầu tiên.</summary>
    public static bool TryPromptSheet(Editor ed, string path, out string? sheet)
    {
        sheet = null;
        if (!path.EndsWith(".xlsx", System.StringComparison.OrdinalIgnoreCase) &&
            !path.EndsWith(".xlsm", System.StringComparison.OrdinalIgnoreCase))
            return true;

        System.Collections.Generic.IReadOnlyList<string> names;
        using (var s = System.IO.File.OpenRead(path))
            names = RoadTcvn.Core.Import.XlsxTable.SheetNames(s);
        if (names.Count <= 1) return true;

        ed.WriteMessage($"\nCác sheet: {string.Join(", ", names)}");
        var opts = new PromptStringOptions($"\nTên sheet <{names[0]}>: ") { AllowSpaces = true };
        var res = ed.GetString(opts);
        if (res.Status != PromptStatus.OK) return false;
        sheet = string.IsNullOrWhiteSpace(res.StringResult) ? null : res.StringResult.Trim();
        return true;
    }
}
