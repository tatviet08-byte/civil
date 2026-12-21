using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace RoadTcvn.Core.Import;

/// <summary>
/// Đọc giá trị ô của một sheet trong file .xlsx (Office Open XML) mà không cần Excel hay thư viện ngoài.
/// Chỉ đọc giá trị (kể cả kết quả công thức đã lưu), bỏ qua định dạng.
/// </summary>
public static class XlsxTable
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>Đọc sheet theo tên, hoặc sheet đầu tiên nếu không chỉ định.</summary>
    public static IReadOnlyList<TableRow> Read(Stream stream, string? sheetName = null)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var shared = ReadSharedStrings(zip);
        var sheetPath = ResolveSheetPath(zip, sheetName);
        var sheet = Load(zip, sheetPath) ?? throw new InvalidDataException($"Không tìm thấy {sheetPath} trong file Excel.");

        var rows = new List<TableRow>();
        foreach (var row in sheet.Descendants(Main + "row"))
        {
            var rowNumber = (int?)row.Attribute("r") ?? rows.Count + 1;
            var cells = new SortedDictionary<int, string>();
            var nextCol = 0;
            foreach (var c in row.Elements(Main + "c"))
            {
                var col = ColumnIndex((string?)c.Attribute("r")) ?? nextCol;
                nextCol = col + 1;
                var value = CellValue(c, shared);
                if (!string.IsNullOrWhiteSpace(value)) cells[col] = value!.Trim();
            }
            if (cells.Count == 0) continue;

            var arr = new string[cells.Keys.Max() + 1];
            for (var i = 0; i < arr.Length; i++) arr[i] = cells.TryGetValue(i, out var v) ? v : "";
            rows.Add(new TableRow(rowNumber, arr));
        }
        return rows;
    }

    /// <summary>Danh sách tên sheet trong file.</summary>
    public static IReadOnlyList<string> SheetNames(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        var wb = Load(zip, "xl/workbook.xml") ?? throw new InvalidDataException("File không phải .xlsx hợp lệ.");
        return wb.Descendants(Main + "sheet").Select(s => (string)s.Attribute("name")!).ToList();
    }

    private static string? CellValue(XElement c, IReadOnlyList<string> shared)
    {
        var type = (string?)c.Attribute("t");
        if (type == "inlineStr")
            return string.Concat(c.Descendants(Main + "t").Select(t => t.Value));
        var v = c.Element(Main + "v")?.Value;
        if (v == null) return null;
        switch (type)
        {
            case "s":
                return int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx) && idx < shared.Count
                    ? shared[idx] : null;
            case "b":
                return v == "1" ? "TRUE" : "FALSE";
            default:
                return v; // số luôn lưu dạng invariant ("12.5")
        }
    }

    private static List<string> ReadSharedStrings(ZipArchive zip)
    {
        var doc = Load(zip, "xl/sharedStrings.xml");
        if (doc == null) return new List<string>();
        return doc.Root!.Elements(Main + "si")
            .Select(si => string.Concat(si.Descendants(Main + "t").Select(t => t.Value)))
            .ToList();
    }

    private static string ResolveSheetPath(ZipArchive zip, string? sheetName)
    {
        var wb = Load(zip, "xl/workbook.xml") ?? throw new InvalidDataException("File không phải .xlsx hợp lệ.");
        var sheets = wb.Descendants(Main + "sheet").ToList();
        if (sheets.Count == 0) throw new InvalidDataException("File Excel không có sheet nào.");

        var sheet = sheetName == null
            ? sheets[0]
            : sheets.FirstOrDefault(s => string.Equals((string?)s.Attribute("name"), sheetName, StringComparison.OrdinalIgnoreCase))
              ?? throw new InvalidDataException($"Không có sheet '{sheetName}'.");

        var relId = (string?)sheet.Attribute(Rel + "id");
        var rels = Load(zip, "xl/_rels/workbook.xml.rels");
        var target = rels?.Root!.Elements(PkgRel + "Relationship")
            .FirstOrDefault(r => (string?)r.Attribute("Id") == relId)?.Attribute("Target")?.Value;
        if (target == null) return "xl/worksheets/sheet1.xml";
        target = target.TrimStart('/');
        return target.StartsWith("xl/") ? target : "xl/" + target;
    }

    private static XDocument? Load(ZipArchive zip, string path)
    {
        var entry = zip.GetEntry(path);
        if (entry == null) return null;
        using var s = entry.Open();
        return XDocument.Load(s);
    }

    /// <summary>"C12" -> 2 (cột tính từ 0).</summary>
    internal static int? ColumnIndex(string? cellRef)
    {
        if (string.IsNullOrEmpty(cellRef)) return null;
        var col = 0;
        var any = false;
        foreach (var ch in cellRef!)
        {
            if (ch < 'A' || ch > 'Z') break;
            col = col * 26 + (ch - 'A' + 1);
            any = true;
        }
        return any ? col - 1 : (int?)null;
    }
}
