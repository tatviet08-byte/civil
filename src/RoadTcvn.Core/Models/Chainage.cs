using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace RoadTcvn.Core.Models;

/// <summary>Chuyển đổi lý trình dạng "Km1+250.50" &lt;-&gt; số mét.</summary>
public static class Chainage
{
    private static readonly Regex KmPattern = new(
        @"^\s*(?:km)?\s*(?<km>\d+)\s*\+\s*(?<m>\d+(?:[.,]\d+)?)\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Đọc lý trình. Chấp nhận "Km1+250.5", "1+250,5" hoặc số mét "1250.5".</summary>
    public static double Parse(string text)
    {
        if (TryParse(text, out var value)) return value;
        throw new FormatException($"Không đọc được lý trình: '{text}'");
    }

    public static bool TryParse(string? text, out double meters)
    {
        meters = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var match = KmPattern.Match(text);
        if (match.Success)
        {
            var km = int.Parse(match.Groups["km"].Value, CultureInfo.InvariantCulture);
            var m = NumberParser.ParseDouble(match.Groups["m"].Value);
            meters = km * 1000 + m;
            return true;
        }

        return NumberParser.TryParseDouble(text!, out meters);
    }

    /// <summary>Định dạng mét thành "Km1+250.50".</summary>
    public static string ToChainageString(this double meters, int decimals = 2)
    {
        var sign = meters < 0 ? "-" : "";
        meters = Math.Abs(meters);
        var km = (int)Math.Floor(meters / 1000.0 + 1e-9);
        var rest = meters - km * 1000;
        var format = decimals > 0 ? "000." + new string('0', decimals) : "000";
        return $"{sign}Km{km}+{rest.ToString(format, CultureInfo.InvariantCulture)}";
    }
}
