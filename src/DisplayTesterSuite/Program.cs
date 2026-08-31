namespace DisplayTesterSuite;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Contains("--self-test", StringComparer.OrdinalIgnoreCase))
        {
            var logIndex = Array.FindIndex(args, x => x.Equals("--self-test-log", StringComparison.OrdinalIgnoreCase));
            var logPath = logIndex >= 0 && logIndex + 1 < args.Length
                ? args[logIndex + 1]
                : Path.Combine(Path.GetTempPath(), "DisplayTesterSuite-self-test.log");
            Environment.ExitCode = SelfTest.Run(logPath);
            return;
        }

        Application.ThreadException += (_, e) =>
        {
            MessageBox.Show($"程序遇到错误：\n\n{e.Exception.Message}", "多分辨率显示器测试工具",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        };

        Application.Run(new MainForm());
    }
}
