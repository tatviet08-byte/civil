using System.Collections.Generic;

namespace RoadTcvn.Core.Standards;

public enum Severity { Ok, Warning, Error }

public sealed record CheckResult(Severity Severity, string Message);

/// <summary>Kiểm tra yếu tố hình học của tuyến theo chỉ tiêu tốc độ thiết kế.</summary>
public sealed class AlignmentChecker
{
    private readonly DesignSpeedCriteria _criteria;
    private readonly string _code;

    public AlignmentChecker(DesignStandard standard, int designSpeed)
    {
        _criteria = standard.For(designSpeed);
        _code = standard.Code;
    }

    /// <summary>Bán kính đường cong nằm: nhỏ hơn tối thiểu giới hạn là lỗi, nhỏ hơn tối thiểu thông thường là cảnh báo.</summary>
    public CheckResult CheckRadius(double radius)
    {
        if (radius < _criteria.MinRadiusLimit)
            return new(Severity.Error,
                $"R={radius:0.##}m < Rmin giới hạn {_criteria.MinRadiusLimit}m ({_code}, V={_criteria.Speed}km/h).");
        if (radius < _criteria.MinRadiusNormal)
            return new(Severity.Warning,
                $"R={radius:0.##}m < Rmin thông thường {_criteria.MinRadiusNormal}m, chỉ dùng khi khó khăn.");
        return new(Severity.Ok, $"R={radius:0.##}m đạt.");
    }

    /// <summary>Độ dốc dọc (%, lấy trị tuyệt đối).</summary>
    public CheckResult CheckGrade(double gradePercent)
    {
        var g = System.Math.Abs(gradePercent);
        return g > _criteria.MaxGradePercent
            ? new(Severity.Error, $"i={g:0.##}% > imax {_criteria.MaxGradePercent}% ({_code}, V={_criteria.Speed}km/h).")
            : new(Severity.Ok, $"i={g:0.##}% đạt.");
    }

    public bool NeedsSuperelevation(double radius) => radius < _criteria.MinRadiusNoSuperelevation;

    public IEnumerable<CheckResult> CheckGrades(IEnumerable<double> grades)
    {
        foreach (var g in grades) yield return CheckGrade(g);
    }
}
