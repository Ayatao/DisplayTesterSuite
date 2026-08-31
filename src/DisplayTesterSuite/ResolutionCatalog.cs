namespace DisplayTesterSuite;

internal sealed record ResolutionProfile(
    int Width,
    int Height,
    string Name,
    string AspectLabel,
    int GridColumns,
    int GridRows,
    bool IsKnown)
{
    public string FullName => IsKnown ? $"{Name} · {Width} × {Height}" : $"{Name} · {Width} × {Height}";
    public bool IsUltraWide => Width / (double)Math.Max(1, Height) >= 2.1;
}

internal static class ResolutionCatalog
{
    private sealed record KnownMode(int Width, int Height, string Name, string Aspect, int GridColumns, int GridRows);

    private static readonly KnownMode[] KnownModes =
    [
        new(1280, 720,  "HD",          "16:9",  16, 9),
        new(1366, 768,  "HD",          "16:9",  16, 9),
        new(1600, 900,  "HD+",         "16:9",  16, 9),
        new(1920, 1080, "FHD",         "16:9",  16, 9),
        new(1920, 1200, "WUXGA",       "16:10", 16, 10),
        new(2560, 1080, "UltraWide FHD","21:9", 21, 9),
        new(2560, 1440, "QHD / 2K",    "16:9",  16, 9),
        new(2560, 1600, "WQXGA",       "16:10", 16, 10),
        new(2880, 1800, "2.8K",        "16:10", 16, 10),
        new(3200, 1800, "QHD+",        "16:9",  16, 9),
        new(3440, 1440, "UWQHD",       "21:9",  21, 9),
        new(3840, 1080, "Dual FHD",    "32:9",  32, 9),
        new(3840, 1600, "UWQHD+",      "24:10", 24, 10),
        new(3840, 2160, "4K UHD",      "16:9",  16, 9),
        new(4096, 2160, "DCI 4K",      "≈17:9", 17, 9),
        new(5120, 1440, "Dual QHD",    "32:9",  32, 9),
        new(5120, 2160, "5K2K",        "21:9",  21, 9),
        new(5120, 2880, "5K",          "16:9",  16, 9),
        new(6016, 3384, "6K",          "16:9",  16, 9),
        new(7680, 2160, "Dual 4K",     "32:9",  32, 9),
        new(7680, 4320, "8K UHD",      "16:9",  16, 9)
    ];

    public static ResolutionProfile Detect(int width, int height)
    {
        var landscapeWidth = Math.Max(width, height);
        var landscapeHeight = Math.Min(width, height);
        var known = KnownModes.FirstOrDefault(x => x.Width == landscapeWidth && x.Height == landscapeHeight);
        if (known is not null)
            return new ResolutionProfile(landscapeWidth, landscapeHeight, known.Name, known.Aspect,
                known.GridColumns, known.GridRows, true);

        var aspect = landscapeWidth / (double)Math.Max(1, landscapeHeight);
        var (label, columns, rows) = MatchAspect(aspect);
        var megapixels = landscapeWidth * (long)landscapeHeight / 1_000_000d;
        var name = megapixels >= 1 ? $"自定义 {megapixels:0.0}MP" : "自定义分辨率";
        return new ResolutionProfile(landscapeWidth, landscapeHeight, name, label, columns, rows, false);
    }

    public static bool IsTestable(int width, int height)
    {
        var longEdge = Math.Max(width, height);
        var shortEdge = Math.Min(width, height);
        return longEdge >= 1024 && shortEdge >= 600;
    }

    public static string ExactAspectRatio(int width, int height)
    {
        var divisor = GreatestCommonDivisor(Math.Max(1, width), Math.Max(1, height));
        return $"{width / divisor}:{height / divisor}";
    }

    public static IReadOnlyList<(int Width, int Height, string Name)> SelfTestMatrix =>
    [
        (1280, 720, "HD"),
        (1366, 768, "HD"),
        (1920, 1080, "FHD"),
        (1920, 1200, "WUXGA"),
        (2560, 1440, "QHD"),
        (2560, 1600, "WQXGA"),
        (3440, 1440, "UWQHD"),
        (3840, 1600, "UWQHD+"),
        (3840, 2160, "4K UHD"),
        (5120, 1440, "Dual QHD"),
        (5120, 2880, "5K"),
        (7680, 4320, "8K UHD"),
        (1080, 1920, "FHD Portrait")
    ];

    private static (string Label, int Columns, int Rows) MatchAspect(double ratio)
    {
        var candidates = new (double Ratio, string Label, int Columns, int Rows, double Tolerance)[]
        {
            (4d / 3, "4:3", 12, 9, 0.018),
            (5d / 4, "5:4", 10, 8, 0.018),
            (16d / 10, "16:10", 16, 10, 0.025),
            (16d / 9, "16:9", 16, 9, 0.025),
            (21d / 9, "21:9", 21, 9, 0.035),
            (24d / 10, "24:10", 24, 10, 0.025),
            (32d / 9, "32:9", 32, 9, 0.025)
        };

        foreach (var candidate in candidates)
            if (Math.Abs(ratio - candidate.Ratio) / candidate.Ratio <= candidate.Tolerance)
                return (candidate.Label, candidate.Columns, candidate.Rows);

        const int rows = 9;
        return ($"{ratio:0.00}:1", Math.Clamp((int)Math.Round(ratio * rows), 9, 36), rows);
    }

    private static int GreatestCommonDivisor(int a, int b)
    {
        while (b != 0)
        {
            var remainder = a % b;
            a = b;
            b = remainder;
        }
        return Math.Max(1, a);
    }
}
