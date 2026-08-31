using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DisplayTesterSuite;

internal sealed class TestWindow : Form
{
    private readonly TestSession _session;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _patternClock = new();
    private readonly Stopwatch _animationClock = Stopwatch.StartNew();
    private int _currentIndex;
    private int _cycle = 1;
    private bool _autoPaused;
    private bool _overlayPinned;
    private DateTime _overlayUntil;
    private bool _finished;
    private bool _cursorHidden;

    public event Action? ResultsChanged;
    public event Action<TestSession>? SessionEnded;

    public TestWindow(TestSession session)
    {
        _session = session;
        Text = "显示器全屏测试";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = session.Monitor.Bounds;
        TopMost = true;
        KeyPreview = true;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

        _timer = new System.Windows.Forms.Timer { Interval = 50 };
        _timer.Tick += (_, _) => OnTick();
        KeyDown += HandleKeyDown;
        MouseMove += (_, _) => _overlayUntil = DateTime.Now.AddSeconds(1.5);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = _session.Monitor.Bounds;
        WindowState = FormWindowState.Normal;
        Activate();
        Focus();
        Cursor.Hide();
        _cursorHidden = true;
        SetThreadExecutionState(0x80000000 | 0x00000001 | 0x00000002);
        StartPattern(0);
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var pattern = _session.Results[_currentIndex].Definition;
        PatternRenderer.Render(e.Graphics, ClientRectangle, pattern, _animationClock.Elapsed.TotalSeconds);

        if (_overlayPinned || DateTime.Now <= _overlayUntil)
            DrawOverlay(e.Graphics, pattern);
    }

    private void DrawOverlay(Graphics g, TestPatternDefinition pattern)
    {
        g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var scale = Math.Clamp(Math.Min(ClientSize.Width / 3840f, ClientSize.Height / 2160f), 0.65f, 2f);
        var width = Math.Min(ClientSize.Width - (int)(48 * scale), (int)(1280 * scale));
        var height = (int)(205 * scale);
        var x = (ClientSize.Width - width) / 2;
        var y = (int)(30 * scale);
        var rect = new Rectangle(x, y, width, height);
        using var background = new SolidBrush(Color.FromArgb(222, 10, 17, 29));
        using var border = new Pen(Color.FromArgb(110, 255, 255, 255), Math.Max(1, (int)(2 * scale)));
        g.FillRoundedRectangle(background, rect, (int)(18 * scale));
        g.DrawRoundedRectangle(border, rect, (int)(18 * scale));

        using var titleFont = new Font("Microsoft YaHei UI", Math.Max(15, 29 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        using var bodyFont = new Font("Microsoft YaHei UI", Math.Max(11, 18 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        using var smallFont = new Font("Microsoft YaHei UI", Math.Max(10, 15 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        using var white = new SolidBrush(Color.White);
        using var gray = new SolidBrush(Color.FromArgb(190, 210, 220));
        using var accent = new SolidBrush(Color.FromArgb(70, 210, 255));

        var pad = (int)(25 * scale);
        g.DrawString($"{pattern.Number:00}/{_session.Results.Count:00}  {pattern.Name}", titleFont, white, x + pad, y + (int)(16 * scale));
        var progressText = _session.AutoAdvanceSeconds > 0
            ? _autoPaused ? "自动轮播：已暂停" : $"自动切换：{Math.Max(0, _session.AutoAdvanceSeconds - (int)_patternClock.Elapsed.TotalSeconds)} 秒"
            : "手动模式";
        g.DrawString(progressText + (_session.LoopEnabled ? $"  ·  第 {_cycle} 轮" : string.Empty), bodyFont, accent,
            x + width - pad - g.MeasureString(progressText + (_session.LoopEnabled ? $"  ·  第 {_cycle} 轮" : string.Empty), bodyFont).Width,
            y + (int)(22 * scale));
        g.DrawString(pattern.InspectionHint, bodyFont, gray, new RectangleF(x + pad, y + (int)(70 * scale), width - pad * 2, (int)(55 * scale)));
        g.DrawString("空格 / P 通过    F 失败    → 跳过    ← 上一项    A 暂停轮播    F12 固定提示    Esc 结束",
            smallFont, gray, x + pad, y + height - (int)(48 * scale));

        if (_session.AutoAdvanceSeconds > 0 && !_autoPaused)
        {
            var ratio = Math.Clamp(_patternClock.Elapsed.TotalSeconds / _session.AutoAdvanceSeconds, 0, 1);
            using var track = new SolidBrush(Color.FromArgb(80, 255, 255, 255));
            using var fill = new SolidBrush(Color.FromArgb(45, 185, 235));
            var progress = new Rectangle(x + pad, y + height - (int)(17 * scale), width - pad * 2, Math.Max(3, (int)(5 * scale)));
            g.FillRectangle(track, progress);
            g.FillRectangle(fill, progress.X, progress.Y, (int)(progress.Width * ratio), progress.Height);
        }
    }

    private void OnTick()
    {
        if (_session.Results[_currentIndex].Definition.Kind == PatternKind.Motion ||
            _overlayPinned || DateTime.Now <= _overlayUntil)
            Invalidate();

        if (_session.AutoAdvanceSeconds > 0 && !_autoPaused &&
            _patternClock.Elapsed.TotalSeconds >= _session.AutoAdvanceSeconds)
            Advance(TestStatus.Viewed);
    }

    private void HandleKeyDown(object? sender, KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;
        switch (e.KeyCode)
        {
            case Keys.Space:
            case Keys.P:
                Advance(TestStatus.Passed);
                break;
            case Keys.F:
                Advance(TestStatus.Failed);
                break;
            case Keys.Enter:
            case Keys.Right:
            case Keys.Down:
            case Keys.PageDown:
                Advance(TestStatus.Viewed);
                break;
            case Keys.Left:
            case Keys.Up:
            case Keys.PageUp:
                StartPattern(Math.Max(0, _currentIndex - 1));
                break;
            case Keys.A:
                _autoPaused = !_autoPaused;
                _overlayUntil = DateTime.Now.AddSeconds(2.5);
                if (_autoPaused) _patternClock.Stop(); else _patternClock.Start();
                Invalidate();
                break;
            case Keys.F12:
                _overlayPinned = !_overlayPinned;
                _overlayUntil = DateTime.Now.AddSeconds(2.5);
                Invalidate();
                break;
            case Keys.Escape:
                Finish(false);
                break;
            default:
                e.Handled = false;
                e.SuppressKeyPress = false;
                break;
        }
    }

    private void Advance(TestStatus status)
    {
        var result = _session.Results[_currentIndex];
        if (status is TestStatus.Passed or TestStatus.Failed || result.Status == TestStatus.Pending)
        {
            result.Status = status;
            result.CheckedAt = DateTimeOffset.Now;
            ResultsChanged?.Invoke();
        }

        if (_currentIndex < _session.Results.Count - 1)
        {
            StartPattern(_currentIndex + 1);
            return;
        }

        if (_session.LoopEnabled)
        {
            _cycle++;
            StartPattern(0);
        }
        else
        {
            Finish(true);
        }
    }

    private void StartPattern(int index)
    {
        _currentIndex = Math.Clamp(index, 0, _session.Results.Count - 1);
        _patternClock.Restart();
        if (_autoPaused) _patternClock.Stop();
        _overlayUntil = DateTime.Now.AddSeconds(2.7);
        Invalidate();
    }

    private void Finish(bool normal)
    {
        if (_finished) return;
        _finished = true;
        _timer.Stop();
        _session.CompletedNormally = normal;
        _session.FinishedAt = DateTimeOffset.Now;
        RestoreSystemState();
        SessionEnded?.Invoke(_session);
        Close();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        RestoreSystemState();
        if (!_finished)
        {
            _finished = true;
            _session.CompletedNormally = false;
            _session.FinishedAt = DateTimeOffset.Now;
            SessionEnded?.Invoke(_session);
        }
        base.OnFormClosed(e);
    }

    private void RestoreSystemState()
    {
        if (_cursorHidden)
        {
            Cursor.Show();
            _cursorHidden = false;
        }
        SetThreadExecutionState(0x80000000);
    }

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint esFlags);
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics graphics, Brush brush, Rectangle bounds, int radius)
    {
        using var path = RoundedRect(bounds, radius);
        graphics.FillPath(brush, path);
    }

    public static void DrawRoundedRectangle(this Graphics graphics, Pen pen, Rectangle bounds, int radius)
    {
        using var path = RoundedRect(bounds, radius);
        graphics.DrawPath(pen, path);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        var diameter = Math.Max(2, radius * 2);
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter;
        path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter;
        path.AddArc(arc, 0, 90);
        arc.X = bounds.Left;
        path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}
