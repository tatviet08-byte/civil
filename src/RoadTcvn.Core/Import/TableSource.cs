using System;
using System.Collections.Generic;
using System.IO;

namespace RoadTcvn.Core.Import;

/// <summary>Một dòng dữ liệu dạng bảng, kèm số dòng gốc để báo lỗi.</summary>
public readonly struct TableRow
{
    public TableRow(int lineNumber, string[] cells)
    {
        LineNumber = lineNumber;
        Cells = cells;
    }

    public int LineNumber { get; }
    public string[] Cells { get; }
}

/// <summary>Đọc bảng từ file theo phần mở rộng: .xlsx, hoặc văn bản (.csv, .txt...).</summary>
public static class TableSource
{
    public static IReadOnlyList<TableRow> FromFile(string path, string? sheetName = null)
    {
        var ext = Path.GetExtension(path);
        if (string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ext, ".xlsm", StringComparison.OrdinalIgnoreCase))
        {
            using var stream = File.OpenRead(path);
            return XlsxTable.Read(stream, sheetName);
        }
        if (string.Equals(ext, ".xls", StringComparison.OrdinalIgnoreCase))
            throw new NotSupportedException("File .xls (Excel 97-2003) chưa hỗ trợ, hãy lưu lại thành .xlsx hoặc .csv.");

        using var reader = new StreamReader(path);
        return FromText(reader);
    }

    public static IReadOnlyList<TableRow> FromText(TextReader reader)
    {
        var rows = new List<TableRow>();
        foreach (var (line, cells) in DelimitedText.ReadRows(reader))
            rows.Add(new TableRow(line, cells));
        return rows;
    }
}
