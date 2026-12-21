using System;
using System.Globalization;

namespace RoadTcvn.Core.Models;

/// <summary>Đọc số chấp nhận cả dấu thập phân "." và "," (thói quen nhập liệu ở VN).</summary>
public static class NumberParser
{
    public static bool TryParseDouble(string text, out double value)
    {
        text = text.Trim();
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            return true;
        // "1250,5" -> "1250.5" (chỉ khi không có dấu chấm, tránh nhầm phân cách hàng nghìn)
        if (text.IndexOf('.') < 0 && text.IndexOf(',') >= 0)
            return double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        return false;
    }

    public static double ParseDouble(string text)
    {
        if (TryParseDouble(text, out var v)) return v;
        throw new FormatException($"Không đọc được số: '{text}'");
    }
}
