using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace RoadTcvn.Core.Import;

/// <summary>Tách file văn bản có dấu phân cách (tab, ";", ","), tự nhận dạng dấu phân cách.</summary>
internal static class DelimitedText
{
    private static readonly char[] Candidates = { '\t', ';', ',' };

    public static IEnumerable<(int LineNumber, string[] Cells)> ReadRows(TextReader reader)
    {
        var lines = new List<string>();
        string? line;
        while ((line = reader.ReadLine()) != null) lines.Add(line);

        var delimiter = DetectDelimiter(lines);
        for (var i = 0; i < lines.Count; i++)
        {
            var raw = lines[i].Trim();
            if (raw.Length == 0 || raw.StartsWith("#") || raw.StartsWith("//")) continue;
            var cells = delimiter == ' '
                ? raw.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                : raw.Split(delimiter).Select(c => c.Trim()).ToArray();
            yield return (i + 1, cells);
        }
    }

    private static char DetectDelimiter(IReadOnlyList<string> lines)
    {
        var sample = lines.Where(l => l.Trim().Length > 0).Take(20).ToList();
        foreach (var c in Candidates)
        {
            // Dấu "," chỉ được coi là phân cách nếu không có tab/";" — vì "," còn là dấu thập phân.
            if (sample.Count > 0 && sample.All(l => l.IndexOf(c) >= 0)) return c;
        }
        return ' ';
    }
}
