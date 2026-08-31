using System.Text.Json.Serialization;

namespace DisplayTesterSuite;

internal enum PatternKind
{
    Geometry,
    SolidBlack,
    SolidWhite,
    SolidRed,
    SolidGreen,
    SolidBlue,
    Gray25,
    Gray50,
    Gray75,
    GrayGradient,
    ColorGradient,
    ColorBars,
    Checkerboard,
    FineLines,
    TextSharpness,
    Gamma,
    Motion
}

internal enum TestStatus
{
    Pending,
    Viewed,
    Passed,
    Failed
}

internal sealed record TestPatternDefinition(
    int Number,
    PatternKind Kind,
    string Name,
    string Purpose,
    string InspectionHint);

internal sealed class TestResult
{
    [JsonIgnore]
    public TestPatternDefinition Definition { get; init; } = null!;
    public int Number => Definition.Number;
    public string Name => Definition.Name;
    public string Purpose => Definition.Purpose;
    public TestStatus Status { get; set; } = TestStatus.Pending;
    public string StatusText => Status switch
    {
        TestStatus.Passed => "通过",
        TestStatus.Failed => "失败",
        TestStatus.Viewed => "已查看",
        _ => "待测试"
    };
    public DateTimeOffset? CheckedAt { get; set; }
    public string Note { get; set; } = string.Empty;
}

internal sealed class MonitorInfo
{
    public int Index { get; init; }
    public string DeviceName { get; init; } = string.Empty;
    public string FriendlyName { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public int Left { get; init; }
    public int Top { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public int BitsPerPixel { get; init; }
    public int RefreshRate { get; init; }
    public int DpiX { get; init; } = 96;
    public int DpiY { get; init; } = 96;
    public string Orientation { get; init; } = "横向";
    [JsonIgnore]
    public Rectangle Bounds => new(Left, Top, Width, Height);
    public int ScalingPercent => (int)Math.Round(DpiX / 96d * 100);
    [JsonIgnore]
    public ResolutionProfile Resolution => ResolutionCatalog.Detect(Width, Height);
    public string ResolutionClass => Resolution.Name;
    public string AspectRatio => Resolution.AspectLabel;
    public string ExactAspectRatio => ResolutionCatalog.ExactAspectRatio(Width, Height);
    public double Megapixels => Math.Round(Width * (long)Height / 1_000_000d, 2);
    public bool IsTestable => ResolutionCatalog.IsTestable(Width, Height);
    public string DisplayLabel => $"显示器 {Index + 1} · {FriendlyName} · {ResolutionClass} · {Width} × {Height} @ {RefreshRate} Hz{(IsPrimary ? " · 主屏" : "")}";
}

internal sealed class AutomatedCheck
{
    public string Item { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
    public bool Passed { get; init; }
    public bool IsWarningOnly { get; init; }
    public string ResultText => Passed ? "通过" : IsWarningOnly ? "提示" : "失败";
}

internal sealed class TestSession
{
    public string SessionId { get; init; } = DateTime.Now.ToString("yyyyMMdd-HHmmss");
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.Now;
    public DateTimeOffset? FinishedAt { get; set; }
    public string OperatorName { get; init; } = string.Empty;
    public string AssetId { get; init; } = string.Empty;
    public MonitorInfo Monitor { get; init; } = null!;
    public int AutoAdvanceSeconds { get; init; }
    public bool LoopEnabled { get; init; }
    public bool CompletedNormally { get; set; }
    public List<AutomatedCheck> AutomatedChecks { get; init; } = [];
    public List<TestResult> Results { get; init; } = [];
    public int PassedCount => Results.Count(x => x.Status == TestStatus.Passed);
    public int FailedCount => Results.Count(x => x.Status == TestStatus.Failed);
    public int ViewedCount => Results.Count(x => x.Status == TestStatus.Viewed);
    public string OverallResult => FailedCount > 0 ? "不通过" : Results.All(x => x.Status == TestStatus.Passed) ? "通过" : "待确认";
}
