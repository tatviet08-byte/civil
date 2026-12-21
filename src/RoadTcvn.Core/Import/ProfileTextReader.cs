using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Core.Import;

/// <summary>
/// Đọc số liệu trắc dọc tự nhiên từ CSV/TXT (xuất từ Excel hoặc sổ đo).
/// Mỗi dòng: TênCọc, LýTrình hoặc KhoảngCáchLẻ, CaoĐộ. Dòng tiêu đề (nếu có) được bỏ qua.
/// </summary>
public sealed class ProfileTextReader
{
    public enum DistanceMode
    {
        /// <summary>Cột 2 là lý trình (Km1+250 hoặc 1250).</summary>
        Chainage,

        /// <summary>Cột 2 là khoảng cách lẻ tới cọc trước, cộng dồn để ra lý trình.</summary>
        Incremental,
    }

    public DistanceMode Mode { get; set; } = DistanceMode.Chainage;

    /// <summary>Lý trình cọc đầu tiên khi dùng khoảng cách lẻ.</summary>
    public double StartChainage { get; set; }

    /// <summary>Đọc từ file .csv/.txt/.xlsx (Excel: sheet đầu tiên hoặc sheet chỉ định).</summary>
    public IReadOnlyList<Station> Read(string path, string? sheetName = null) =>
        Read(TableSource.FromFile(path, sheetName));

    public IReadOnlyList<Station> Read(TextReader reader) => Read(TableSource.FromText(reader));

    public IReadOnlyList<Station> Read(IEnumerable<TableRow> rows)
    {
        var result = new List<Station>();
        var running = StartChainage;
        var first = true;

        foreach (var row in rows)
        {
            var lineNo = row.LineNumber;
            var cells = row.Cells;
            if (cells.Length < 3)
                throw new ImportException(lineNo, "cần ít nhất 3 cột: tên cọc, lý trình/khoảng cách, cao độ.");

            var hasDistance = Chainage.TryParse(cells[1], out var distance);
            var hasElevation = NumberParser.TryParseDouble(cells[2], out var elevation);
            if (!hasDistance || !hasElevation)
            {
                if (result.Count == 0 && first) { first = false; continue; } // dòng tiêu đề
                throw new ImportException(lineNo, $"không đọc được số liệu '{string.Join(" | ", cells)}'.");
            }
            first = false;

            double chainage;
            if (Mode == DistanceMode.Chainage)
            {
                chainage = distance;
            }
            else
            {
                running += result.Count == 0 ? 0 : distance;
                chainage = running;
            }

            if (result.Count > 0 && chainage < result[result.Count - 1].Chainage)
                throw new ImportException(lineNo, $"lý trình {chainage.ToChainageString()} nhỏ hơn cọc trước.");

            result.Add(new Station(cells[0], chainage, elevation));
        }

        return result;
    }
}
