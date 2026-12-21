using System;
using System.Collections.Generic;
using System.Linq;

namespace RoadTcvn.Core.Intersections;

/// <summary>Điểm/vectơ 2D đơn giản (đơn vị bản vẽ).</summary>
public readonly struct Vec2
{
    public Vec2(double x, double y) { X = x; Y = y; }
    public double X { get; }
    public double Y { get; }
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2 operator *(Vec2 a, double k) => new(a.X * k, a.Y * k);
    public double Length => Math.Sqrt(X * X + Y * Y);
    public Vec2 Unit => this * (1.0 / Length);
    /// <summary>Pháp tuyến bên trái (quay +90°).</summary>
    public Vec2 Left => new(-Y, X);
    public double Dot(Vec2 o) => X * o.X + Y * o.Y;
    public double Cross(Vec2 o) => X * o.Y - Y * o.X;
    public static Vec2 FromAngle(double rad) => new(Math.Cos(rad), Math.Sin(rad));
    public double Angle => Math.Atan2(Y, X);
    public override string ToString() => $"({X:0.000}, {Y:0.000})";
}

/// <summary>
/// Một nhánh đường đi ra từ tâm nút giao.
/// Bề rộng tính từ tim tới mép (mép phần xe chạy hoặc mép bó vỉa, tuỳ người dùng chọn).
/// "Trái/phải" theo hướng nhìn từ tâm nút đi ra.
/// </summary>
public sealed class Arm
{
    public Arm(string name, double directionRad, double halfWidthLeft, double halfWidthRight, double stationAtCenter = 0, int stationSign = 1)
    {
        Name = name;
        Direction = directionRad;
        HalfWidthLeft = halfWidthLeft;
        HalfWidthRight = halfWidthRight;
        StationAtCenter = stationAtCenter;
        StationSign = stationSign;
    }

    public string Name { get; }
    /// <summary>Góc phương hướng của nhánh (rad, ngược chiều kim đồng hồ từ trục X).</summary>
    public double Direction { get; }
    public double HalfWidthLeft { get; }
    public double HalfWidthRight { get; }
    /// <summary>Lý trình tim tuyến tại tâm nút (để quy đổi lý trình tiếp đầu/tiếp cuối).</summary>
    public double StationAtCenter { get; }
    /// <summary>+1 nếu đi ra theo nhánh thì lý trình tăng, -1 nếu giảm.</summary>
    public int StationSign { get; }

    public Vec2 Dir => Vec2.FromAngle(Direction);
}

/// <summary>Đường cong rẽ (vuốt nối mép) giữa hai nhánh kề nhau.</summary>
public sealed class CornerCurve
{
    public string FromArm { get; init; } = "";
    public string ToArm { get; init; } = "";
    /// <summary>Góc kẹp giữa hai nhánh (rad), 0 &lt; α &lt; π.</summary>
    public double Alpha { get; init; }
    /// <summary>Góc chuyển hướng của đường cong = π − α (rad).</summary>
    public double Deflection => Math.PI - Alpha;
    public double Radius { get; init; }
    /// <summary>Chiều dài tiếp tuyến T.</summary>
    public double Tangent { get; init; }
    /// <summary>Chiều dài cung K.</summary>
    public double ArcLength { get; init; }
    /// <summary>Phân cự P (đỉnh tới giữa cung).</summary>
    public double External { get; init; }
    public Vec2 Vertex { get; init; }
    /// <summary>Tiếp đầu (trên mép nhánh FromArm).</summary>
    public Vec2 TangentPointFrom { get; init; }
    /// <summary>Tiếp cuối (trên mép nhánh ToArm).</summary>
    public Vec2 TangentPointTo { get; init; }
    public Vec2 Center { get; init; }
    /// <summary>Lý trình tim tuyến ứng với tiếp đầu, tiếp cuối (chiếu vuông góc).</summary>
    public double StationFrom { get; init; }
    public double StationTo { get; init; }
    /// <summary>Góc bắt đầu, kết thúc của cung (rad, CCW) để vẽ Arc.</summary>
    public double StartAngle { get; init; }
    public double EndAngle { get; init; }
}

public sealed class IntersectionResult
{
    public IntersectionResult(Vec2 center, IReadOnlyList<Arm> arms, IReadOnlyList<CornerCurve> corners, double crossingAngleDeg)
    {
        Center = center;
        Arms = arms;
        Corners = corners;
        CrossingAngleDeg = crossingAngleDeg;
    }

    public Vec2 Center { get; }
    /// <summary>Các nhánh, sắp theo góc tăng dần (ngược chiều kim đồng hồ).</summary>
    public IReadOnlyList<Arm> Arms { get; }
    public IReadOnlyList<CornerCurve> Corners { get; }
    /// <summary>Góc giao nhọn giữa hai tuyến, độ (0–90).</summary>
    public double CrossingAngleDeg { get; }

    /// <summary>Khoảng cách từ tâm nút tới tiếp điểm xa nhất trên mỗi nhánh: phần mép nằm ngoài là đoạn thẳng.</summary>
    public double TrimDistance(Arm arm, bool leftEdge) =>
        Corners.Where(c => (leftEdge && c.FromArm == arm.Name) || (!leftEdge && c.ToArm == arm.Name))
            .Select(c => (leftEdge ? c.TangentPointFrom : c.TangentPointTo) - Center)
            .Select(v => v.Dot(arm.Dir))
            .DefaultIfEmpty(0)
            .Max();
}

/// <summary>
/// Tính hình học nút giao cùng mức: các nhánh là tia thẳng từ tâm nút (xấp xỉ tiếp tuyến tuyến tại tâm),
/// mép đường song song tim, nối mép hai nhánh kề nhau bằng cung tròn bán kính R.
/// </summary>
public static class IntersectionGeometry
{
    /// <param name="center">Tâm nút (giao điểm hai tim tuyến).</param>
    /// <param name="arms">3 nhánh (ngã ba) hoặc 4 nhánh (ngã tư).</param>
    /// <param name="radiusFor">Bán kính cong rẽ cho từng cặp nhánh kề nhau (from, to).</param>
    public static IntersectionResult Compute(Vec2 center, IEnumerable<Arm> arms, Func<Arm, Arm, double> radiusFor)
    {
        var sorted = arms.OrderBy(a => Normalize(a.Direction)).ToList();
        if (sorted.Count < 3 || sorted.Count > 4)
            throw new ArgumentException("Nút giao cần 3 hoặc 4 nhánh.");

        var corners = new List<CornerCurve>();
        for (var i = 0; i < sorted.Count; i++)
        {
            var a = sorted[i];
            var b = sorted[(i + 1) % sorted.Count];
            var alpha = Normalize(b.Direction - a.Direction);
            if (alpha <= 1e-6 || alpha >= Math.PI - 1e-6) continue; // hai nhánh thẳng hàng: mép chạy thẳng, không có góc

            var R = radiusFor(a, b);
            if (R <= 0) continue;

            // Mép trái nhánh a (phía b) và mép phải nhánh b (phía a).
            var da = a.Dir;
            var db = b.Dir;
            var pa = center + da.Left * a.HalfWidthLeft;
            var pb = center + db.Left * (-b.HalfWidthRight);
            var vertex = LineIntersect(pa, da, pb, db);

            var tan = R / Math.Tan(alpha / 2);
            var t1 = vertex + da * tan;
            var t2 = vertex + db * tan;
            var bis = (da + db).Unit;
            var dist = R / Math.Sin(alpha / 2);
            var c = vertex + bis * dist;

            // Cung đi từ t2 tới t1 hay ngược lại theo CCW quanh tâm c?
            var s1 = (t1 - c).Angle;
            var s2 = (t2 - c).Angle;
            double start, end;
            if (Normalize(s1 - s2) <= Math.PI) { start = s2; end = s1; } else { start = s1; end = s2; }

            corners.Add(new CornerCurve
            {
                FromArm = a.Name,
                ToArm = b.Name,
                Alpha = alpha,
                Radius = R,
                Tangent = tan,
                ArcLength = R * (Math.PI - alpha),
                External = dist - R,
                Vertex = vertex,
                TangentPointFrom = t1,
                TangentPointTo = t2,
                Center = c,
                StationFrom = a.StationAtCenter + a.StationSign * (t1 - center).Dot(da),
                StationTo = b.StationAtCenter + b.StationSign * (t2 - center).Dot(db),
                StartAngle = Normalize(start),
                EndAngle = Normalize(end),
            });
        }

        // Góc giao nhọn giữa hai tuyến: lấy cặp nhánh tạo góc gần 90° nhất phía nhỏ.
        var gaps = Enumerable.Range(0, sorted.Count)
            .Select(i => Normalize(sorted[(i + 1) % sorted.Count].Direction - sorted[i].Direction))
            .Where(g => g > 1e-6 && g < Math.PI - 1e-6)
            .Select(g => Math.Min(g, Math.PI - g) * 180 / Math.PI)
            .DefaultIfEmpty(90)
            .Min();

        return new IntersectionResult(center, sorted, corners, gaps);
    }

    internal static Vec2 LineIntersect(Vec2 p, Vec2 d, Vec2 q, Vec2 e)
    {
        var den = d.Cross(e);
        if (Math.Abs(den) < 1e-12) throw new ArgumentException("Hai mép đường song song, không giao nhau.");
        var t = (q - p).Cross(e) / den;
        return p + d * t;
    }

    internal static double Normalize(double a)
    {
        var twoPi = 2 * Math.PI;
        a %= twoPi;
        return a < 0 ? a + twoPi : a;
    }
}
