using System.Collections.Generic;
using System.IO;
using RoadTcvn.Core.Models;

namespace RoadTcvn.Core.Import;

/// <summary>
/// Đọc trắc ngang tự nhiên dạng một dòng mỗi cọc:
/// TênCọc, LýTrình, kc1, z1, kc2, z2, ...
/// Khoảng cách lệch tim: bên trái âm, bên phải dương.
/// </summary>
public sealed class CrossSectionTextReader
{
    public IReadOnlyList<CrossSectionData> Read(string path)
    {
        using var reader = new StreamReader(path);
        return Read(reader);
    }

    public IReadOnlyList<CrossSectionData> Read(TextReader reader)
    {
        var result = new List<CrossSectionData>();
        foreach (var (lineNo, cells) in DelimitedText.ReadRows(reader))
        {
            if (!Chainage.TryParse(cells.Length > 1 ? cells[1] : null, out var chainage))
            {
                if (result.Count == 0) continue; // dòng tiêu đề
                throw new ImportException(lineNo, "không đọc được lý trình.");
            }

            if (cells.Length < 6 || (cells.Length - 2) % 2 != 0)
                throw new ImportException(lineNo, "cần các cặp (khoảng cách, cao độ), tối thiểu 2 điểm.");

            var points = new List<SectionPoint>();
            for (var i = 2; i < cells.Length; i += 2)
            {
                if (!NumberParser.TryParseDouble(cells[i], out var offset) ||
                    !NumberParser.TryParseDouble(cells[i + 1], out var z))
                    throw new ImportException(lineNo, $"cặp số liệu thứ {(i - 2) / 2 + 1} không hợp lệ.");
                points.Add(new SectionPoint(offset, z));
            }

            result.Add(new CrossSectionData(cells[0], chainage, points));
        }
        return result;
    }
}
