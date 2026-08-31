using System.Runtime.InteropServices;

namespace DisplayTesterSuite;

internal static class MonitorService
{
    private const int EnumCurrentSettings = -1;

    public static List<MonitorInfo> GetMonitors()
    {
        var screens = Screen.AllScreens;
        var result = new List<MonitorInfo>(screens.Length);

        for (var i = 0; i < screens.Length; i++)
        {
            var screen = screens[i];
            var mode = new DEVMODE { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
            var hasMode = EnumDisplaySettings(screen.DeviceName, EnumCurrentSettings, ref mode);
            var friendlyName = GetFriendlyName(screen.DeviceName);
            var dpi = GetMonitorDpi(screen.Bounds);
            var width = hasMode && mode.dmPelsWidth > 0 ? (int)mode.dmPelsWidth : screen.Bounds.Width;
            var height = hasMode && mode.dmPelsHeight > 0 ? (int)mode.dmPelsHeight : screen.Bounds.Height;

            result.Add(new MonitorInfo
            {
                Index = i,
                DeviceName = screen.DeviceName,
                FriendlyName = friendlyName,
                IsPrimary = screen.Primary,
                Left = screen.Bounds.Left,
                Top = screen.Bounds.Top,
                Width = width,
                Height = height,
                BitsPerPixel = hasMode ? mode.dmBitsPerPel : 0,
                RefreshRate = hasMode ? (int)mode.dmDisplayFrequency : 0,
                DpiX = dpi.X,
                DpiY = dpi.Y,
                Orientation = hasMode && mode.dmDisplayOrientation is 1 or 3 ? "纵向" : "横向"
            });
        }

        return result;
    }

    public static List<AutomatedCheck> RunAutomatedChecks(MonitorInfo monitor)
    {
        var resolution = monitor.Resolution;
        return
        [
            new AutomatedCheck
            {
                Item = "当前分辨率可进行测试",
                Value = $"{monitor.Width} × {monitor.Height}",
                Passed = monitor.IsTestable
            },
            new AutomatedCheck
            {
                Item = "主流分辨率识别",
                Value = resolution.Name,
                Passed = resolution.IsKnown,
                IsWarningOnly = true
            },
            new AutomatedCheck
            {
                Item = "画面比例",
                Value = $"{resolution.AspectLabel}（{monitor.ExactAspectRatio}）",
                Passed = true
            },
            new AutomatedCheck
            {
                Item = "刷新率不低于 59 Hz",
                Value = $"{monitor.RefreshRate} Hz",
                Passed = monitor.RefreshRate >= 59,
                IsWarningOnly = true
            },
            new AutomatedCheck
            {
                Item = "桌面色深",
                Value = $"{monitor.BitsPerPixel} bit",
                Passed = monitor.BitsPerPixel >= 32,
                IsWarningOnly = true
            },
            new AutomatedCheck
            {
                Item = "Windows 缩放信息",
                Value = $"{monitor.ScalingPercent}% ({monitor.DpiX} DPI)",
                Passed = monitor.DpiX >= 96,
                IsWarningOnly = true
            },
            new AutomatedCheck
            {
                Item = "显示方向",
                Value = monitor.Orientation,
                Passed = true
            },
            new AutomatedCheck
            {
                Item = "物理像素数量",
                Value = $"{monitor.Megapixels:0.00} MP",
                Passed = monitor.Width > 0 && monitor.Height > 0
            }
        ];
    }

    private static string GetFriendlyName(string deviceName)
    {
        var monitorDevice = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        return EnumDisplayDevices(deviceName, 0, ref monitorDevice, 0) && !string.IsNullOrWhiteSpace(monitorDevice.DeviceString)
            ? monitorDevice.DeviceString.Trim()
            : deviceName;
    }

    private static (int X, int Y) GetMonitorDpi(Rectangle bounds)
    {
        try
        {
            var point = new POINT { X = bounds.Left + Math.Max(1, bounds.Width / 2), Y = bounds.Top + Math.Max(1, bounds.Height / 2) };
            var handle = MonitorFromPoint(point, 2);
            if (handle != IntPtr.Zero && GetDpiForMonitor(handle, 0, out var x, out var y) == 0)
                return ((int)x, (int)y);
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }

        return (96, 96);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("Shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }
}
