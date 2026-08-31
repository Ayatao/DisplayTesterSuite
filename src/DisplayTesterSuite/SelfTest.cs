using System.Drawing.Imaging;

namespace DisplayTesterSuite;

internal static class SelfTest
{
    public static int Run(string logPath)
    {
        var lines = new List<string>
        {
            $"Display Tester Suite self-test · {DateTimeOffset.Now:O}",
            $"OS: {Environment.OSVersion}",
            $"64-bit process: {Environment.Is64BitProcess}"
        };

        try
        {
            var monitors = MonitorService.GetMonitors();
            lines.Add($"Monitors detected: {monitors.Count}");
            foreach (var monitor in monitors)
                lines.Add($"  {monitor.DisplayLabel} · {monitor.ScalingPercent}%");

            var patterns = PatternCatalog.CreateStandardSuite();
            using (var bitmap = new Bitmap(2560, 1440, PixelFormat.Format32bppPArgb))
            {
                foreach (var pattern in patterns)
                {
                    using var graphics = Graphics.FromImage(bitmap);
                    PatternRenderer.Render(graphics, new Rectangle(0, 0, bitmap.Width, bitmap.Height), pattern, 1.25);
                    var probe = bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
                    lines.Add($"PASS full-suite pattern {pattern.Number:00}: {pattern.Name} · center #{probe.R:X2}{probe.G:X2}{probe.B:X2}");
                }
            }

            var responsiveKinds = new[]
            {
                PatternKind.Geometry, PatternKind.GrayGradient, PatternKind.Checkerboard,
                PatternKind.FineLines, PatternKind.TextSharpness, PatternKind.Motion
            };
            foreach (var mode in ResolutionCatalog.SelfTestMatrix)
            {
                var profile = ResolutionCatalog.Detect(mode.Width, mode.Height);
                if (!profile.IsKnown)
                    throw new InvalidDataException($"Resolution profile was not recognized: {mode.Width}x{mode.Height}");

                using var bitmap = new Bitmap(mode.Width, mode.Height, PixelFormat.Format32bppPArgb);
                foreach (var kind in responsiveKinds)
                {
                    var pattern = patterns.First(x => x.Kind == kind);
                    using var graphics = Graphics.FromImage(bitmap);
                    PatternRenderer.Render(graphics, new Rectangle(0, 0, bitmap.Width, bitmap.Height), pattern, 1.25);
                }
                lines.Add($"PASS responsive matrix: {mode.Width}×{mode.Height} · {profile.Name} · {profile.AspectLabel}");
            }

            var reportMonitor = monitors.FirstOrDefault() ?? new MonitorInfo
            {
                Index = 0,
                DeviceName = "SELFTEST",
                FriendlyName = "Self-test Display",
                Width = 3840,
                Height = 2160,
                BitsPerPixel = 32,
                RefreshRate = 60
            };
            var session = new TestSession
            {
                SessionId = "selftest",
                Monitor = reportMonitor,
                OperatorName = "SelfTest",
                AssetId = "SELFTEST",
                FinishedAt = DateTimeOffset.Now,
                CompletedNormally = true,
                AutomatedChecks = MonitorService.RunAutomatedChecks(reportMonitor),
                Results = patterns.Select(x => new TestResult
                {
                    Definition = x,
                    Status = TestStatus.Passed,
                    CheckedAt = DateTimeOffset.Now,
                    Note = "rendered"
                }).ToList()
            };
            var logDirectory = Path.GetDirectoryName(Path.GetFullPath(logPath)) ?? Path.GetTempPath();
            var reportPath = ReportService.Export(session, Path.Combine(logDirectory, "self-test-report"));
            if (!File.ReadAllText(reportPath).Contains("多分辨率显示器测试报告", StringComparison.Ordinal))
                throw new InvalidDataException("The generated HTML report failed content validation.");
            lines.Add($"PASS report export: {reportPath}");

            lines.Add("SELF-TEST PASSED");
            WriteLog(logPath, lines);
            return 0;
        }
        catch (Exception ex)
        {
            lines.Add("SELF-TEST FAILED");
            lines.Add(ex.ToString());
            WriteLog(logPath, lines);
            return 1;
        }
    }

    private static void WriteLog(string logPath, List<string> lines)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(logPath));
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        File.WriteAllLines(logPath, lines);
    }
}
