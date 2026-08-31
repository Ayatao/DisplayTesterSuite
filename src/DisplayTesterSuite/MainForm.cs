using System.ComponentModel;
using System.Diagnostics;

namespace DisplayTesterSuite;

internal sealed class MainForm : Form
{
    private static readonly Color Background = Color.FromArgb(243, 246, 251);
    private static readonly Color Navy = Color.FromArgb(17, 34, 61);
    private static readonly Color Blue = Color.FromArgb(30, 116, 190);
    private static readonly Color Muted = Color.FromArgb(103, 116, 137);
    private static readonly Color Border = Color.FromArgb(224, 230, 239);

    private readonly ComboBox _monitorCombo = new();
    private readonly Label _monitorDetails = new();
    private readonly ListView _checksList = new();
    private readonly CheckBox _autoAdvance = new();
    private readonly NumericUpDown _seconds = new();
    private readonly CheckBox _loop = new();
    private readonly TextBox _assetId = new();
    private readonly TextBox _operatorName = new();
    private readonly Button _startButton = new();
    private readonly Button _exportButton = new();
    private readonly DataGridView _grid = new();
    private readonly Label _statusLabel = new();
    private readonly Label _summaryLabel = new();
    private List<MonitorInfo> _monitors = [];
    private TestSession? _currentSession;
    private TestWindow? _testWindow;

    public MainForm()
    {
        Text = "多分辨率显示器自动化测试工具";
        MinimumSize = new Size(900, 520);
        Size = new Size(1160, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Background;
        Font = new Font("Microsoft YaHei UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;

        BuildUi();
        Load += (_, _) =>
        {
            FitToWorkingArea();
            RefreshMonitors();
        };
        FormClosing += HandleFormClosing;
    }

    private void BuildUi()
    {
        Controls.Add(BuildContent());
        Controls.Add(BuildStatusBar());
        Controls.Add(BuildHeader());
    }

    private void FitToWorkingArea()
    {
        var workingArea = Screen.FromControl(this).WorkingArea;
        var width = Math.Min(Width, Math.Max(MinimumSize.Width, workingArea.Width - 20));
        var height = Math.Min(Height, Math.Max(MinimumSize.Height, workingArea.Height - 20));
        Bounds = new Rectangle(
            workingArea.Left + (workingArea.Width - width) / 2,
            workingArea.Top + (workingArea.Height - height) / 2,
            width,
            height);
    }

    private Control BuildHeader()
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = Navy, Padding = new Padding(30, 16, 20, 10) };
        var title = new Label
        {
            Text = "多分辨率显示器自动化测试工具",
            ForeColor = Color.White,
            Font = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(28, 14)
        };
        var subtitle = new Label
        {
            Text = "HD 至 8K · 16:9 / 16:10 / 超宽 / 竖屏 · 17 组像素级测试图 · 自动轮播与报告",
            ForeColor = Color.FromArgb(185, 205, 225),
            AutoSize = true,
            Location = new Point(31, 57)
        };
        var help = MakeButton("使用说明", false);
        help.Size = new Size(98, 38);
        help.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        help.Location = new Point(panel.Width - 122, 25);
        help.Click += (_, _) => ShowHelp();
        panel.Resize += (_, _) => help.Left = panel.ClientSize.Width - help.Width - 24;
        panel.Controls.AddRange([title, subtitle, help]);
        return panel;
    }

    private Control BuildStatusBar()
    {
        var panel = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Color.White, Padding = new Padding(18, 8, 15, 0) };
        _statusLabel.Text = "正在读取显示器信息…";
        _statusLabel.ForeColor = Muted;
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.AutoEllipsis = true;
        panel.Controls.Add(_statusLabel);
        return panel;
    }

    private Control BuildContent()
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Background,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 1
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 380));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.Controls.Add(BuildLeftPanel(), 0, 0);
        table.Controls.Add(BuildResultsPanel(), 1, 0);
        return table;
    }

    private Control BuildLeftPanel()
    {
        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(0, 0, 12, 0)
        };
        flow.Controls.Add(BuildMonitorCard());
        flow.Controls.Add(BuildSettingsCard());
        flow.Controls.Add(BuildActionsCard());
        return flow;
    }

    private Control BuildMonitorCard()
    {
        var panel = MakeCard(348, 320);
        var title = MakeSectionTitle("目标显示器与自动预检", 18, 16);
        _monitorCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        _monitorCombo.SetBounds(18, 50, 250, 32);
        _monitorCombo.SelectedIndexChanged += (_, _) => UpdateMonitorDetails();
        var refresh = MakeButton("刷新", false);
        refresh.SetBounds(276, 49, 58, 34);
        refresh.Click += (_, _) => RefreshMonitors();

        _monitorDetails.SetBounds(18, 91, 316, 50);
        _monitorDetails.ForeColor = Muted;
        _monitorDetails.Font = new Font(Font.FontFamily, 8.5f);

        _checksList.SetBounds(18, 145, 316, 157);
        _checksList.View = View.Details;
        _checksList.FullRowSelect = true;
        _checksList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        _checksList.BorderStyle = BorderStyle.FixedSingle;
        _checksList.Columns.Add("检查项", 168);
        _checksList.Columns.Add("检测值", 82);
        _checksList.Columns.Add("结果", 55);
        panel.Controls.AddRange([title, _monitorCombo, refresh, _monitorDetails, _checksList]);
        return panel;
    }

    private Control BuildSettingsCard()
    {
        var panel = MakeCard(348, 245);
        panel.Controls.Add(MakeSectionTitle("测试设置", 18, 16));

        var assetLabel = MakeFieldLabel("资产 / 序列号", 18, 53);
        _assetId.SetBounds(18, 75, 148, 30);
        _assetId.PlaceholderText = "可选";
        var operatorLabel = MakeFieldLabel("操作员", 184, 53);
        _operatorName.SetBounds(184, 75, 150, 30);
        _operatorName.PlaceholderText = "可选";

        _autoAdvance.Text = "自动轮播，每项";
        _autoAdvance.Checked = true;
        _autoAdvance.SetBounds(18, 121, 126, 28);
        _autoAdvance.CheckedChanged += (_, _) => _seconds.Enabled = _autoAdvance.Checked;
        _seconds.Minimum = 2;
        _seconds.Maximum = 120;
        _seconds.Value = 8;
        _seconds.SetBounds(145, 120, 62, 30);
        var secondLabel = new Label { Text = "秒", AutoSize = true, Location = new Point(213, 127), ForeColor = Muted };

        _loop.Text = "完成后循环（烧机模式，按 Esc 结束）";
        _loop.SetBounds(18, 157, 310, 27);

        var note = new Label
        {
            Text = "自动轮播会把未按键的项目标记为“已查看”；只有按空格/P 才计为通过。",
            ForeColor = Color.FromArgb(130, 91, 14),
            BackColor = Color.FromArgb(255, 247, 223),
            Padding = new Padding(8, 7, 8, 5)
        };
        note.SetBounds(18, 190, 316, 40);

        panel.Controls.AddRange([assetLabel, _assetId, operatorLabel, _operatorName, _autoAdvance, _seconds, secondLabel, _loop, note]);
        return panel;
    }

    private Control BuildActionsCard()
    {
        var panel = MakeCard(348, 125);
        _startButton.Text = "开始全屏测试";
        StyleButton(_startButton, true);
        _startButton.SetBounds(18, 17, 316, 48);
        _startButton.Font = new Font(Font.FontFamily, 11f, FontStyle.Bold);
        _startButton.Click += (_, _) => StartTest();

        var reports = MakeButton("打开报告文件夹", false);
        reports.SetBounds(18, 76, 151, 34);
        reports.Click += (_, _) => ReportService.OpenFolder();
        _exportButton.Text = "重新导出当前报告";
        StyleButton(_exportButton, false);
        _exportButton.SetBounds(183, 76, 151, 34);
        _exportButton.Enabled = false;
        _exportButton.Click += (_, _) => ExportCurrentSession(true);
        panel.Controls.AddRange([_startButton, reports, _exportButton]);
        return panel;
    }

    private Control BuildResultsPanel()
    {
        var panel = MakeCard(100, 100);
        panel.Dock = DockStyle.Fill;
        panel.Margin = new Padding(10, 0, 0, 0);

        var top = new Panel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(20, 14, 18, 8) };
        var title = new Label
        {
            Text = "自适应分辨率验收套件",
            ForeColor = Navy,
            Font = new Font(Font.FontFamily, 14f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(18, 13)
        };
        _summaryLabel.Text = "17 个测试项目 · 尚未开始";
        _summaryLabel.ForeColor = Muted;
        _summaryLabel.AutoSize = true;
        _summaryLabel.Location = new Point(20, 44);
        top.Controls.AddRange([title, _summaryLabel]);

        ConfigureGrid();
        var preview = new BindingList<TestResult>(PatternCatalog.CreateStandardSuite()
            .Select(x => new TestResult { Definition = x }).ToList());
        _grid.DataSource = preview;

        var footer = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 44,
            Padding = new Padding(18, 12, 10, 0),
            Text = "提示：测试结束后可直接在“备注”列补充缺陷位置，再重新导出报告。",
            ForeColor = Muted,
            BackColor = Color.FromArgb(249, 251, 254)
        };
        panel.Controls.Add(_grid);
        panel.Controls.Add(footer);
        panel.Controls.Add(top);
        return panel;
    }

    private void ConfigureGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.RowHeadersVisible = false;
        _grid.AutoGenerateColumns = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowTemplate.Height = 42;
        _grid.ColumnHeadersHeight = 40;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(244, 247, 251);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        _grid.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        _grid.EnableHeadersVisualStyles = false;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(230, 241, 251);
        _grid.DefaultCellStyle.SelectionForeColor = Navy;
        _grid.DefaultCellStyle.Padding = new Padding(5, 2, 5, 2);
        _grid.CellFormatting += GridCellFormatting;
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Number", HeaderText = "#", Width = 42, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Name", HeaderText = "测试项目", Width = 130, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Purpose", HeaderText = "检查目的", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "StatusText", HeaderText = "状态", Width = 78, ReadOnly = true });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Note", HeaderText = "备注（可编辑）", Width = 145, ReadOnly = false });
    }

    private void RefreshMonitors()
    {
        try
        {
            var previousDevice = (_monitorCombo.SelectedItem as MonitorInfo)?.DeviceName;
            _monitors = MonitorService.GetMonitors();
            _monitorCombo.DataSource = null;
            _monitorCombo.DisplayMember = nameof(MonitorInfo.DisplayLabel);
            _monitorCombo.DataSource = _monitors;
            var previousIndex = _monitors.FindIndex(x => x.DeviceName == previousDevice);
            var primaryIndex = _monitors.FindIndex(x => x.IsPrimary);
            _monitorCombo.SelectedIndex = previousIndex >= 0 ? previousIndex : primaryIndex >= 0 ? primaryIndex : _monitors.Count > 0 ? 0 : -1;
            _statusLabel.Text = $"已发现 {_monitors.Count} 台显示器 · 测试图按当前物理分辨率自适应绘制 · 软件版本 2.0.0";
            _startButton.Enabled = _monitors.Count > 0 && _testWindow is null;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "读取显示器信息失败：" + ex.Message;
            _startButton.Enabled = false;
        }
    }

    private void UpdateMonitorDetails()
    {
        if (_monitorCombo.SelectedItem is not MonitorInfo monitor) return;
        _monitorDetails.Text = $"{monitor.ResolutionClass} · {monitor.AspectRatio} · {monitor.Megapixels:0.00} MP\n{monitor.DeviceName} · {monitor.BitsPerPixel} bit · {monitor.ScalingPercent}% 缩放 · {monitor.Orientation}";
        var checks = MonitorService.RunAutomatedChecks(monitor);
        _checksList.Items.Clear();
        foreach (var check in checks)
        {
            var item = new ListViewItem(check.Item);
            item.SubItems.Add(check.Value);
            item.SubItems.Add(check.ResultText);
            item.ForeColor = check.Passed ? Color.FromArgb(22, 116, 71) : check.IsWarningOnly ? Color.FromArgb(151, 103, 15) : Color.FromArgb(180, 39, 52);
            _checksList.Items.Add(item);
        }
    }

    private void StartTest()
    {
        if (_testWindow is not null || _monitorCombo.SelectedItem is not MonitorInfo monitor) return;
        if (!monitor.IsTestable)
        {
            var answer = MessageBox.Show(
                $"当前模式为 {monitor.Width} × {monitor.Height}，低于建议测试范围 1024 × 600。\n\n测试图仍会自适应当前分辨率，但部分文字和细节图可能较拥挤。是否继续？",
                "分辨率较低", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes) return;
        }

        _grid.EndEdit();
        var patterns = PatternCatalog.CreateStandardSuite();
        _currentSession = new TestSession
        {
            OperatorName = _operatorName.Text.Trim(),
            AssetId = _assetId.Text.Trim(),
            Monitor = monitor,
            AutoAdvanceSeconds = _autoAdvance.Checked ? (int)_seconds.Value : 0,
            LoopEnabled = _loop.Checked,
            AutomatedChecks = MonitorService.RunAutomatedChecks(monitor),
            Results = patterns.Select(x => new TestResult { Definition = x }).ToList()
        };

        _grid.DataSource = new BindingList<TestResult>(_currentSession.Results);
        _summaryLabel.Text = "测试进行中 · 全屏窗口内按空格/P 通过，F 失败，Esc 结束";
        _statusLabel.Text = $"正在测试 {monitor.FriendlyName}（{monitor.ResolutionClass} · {monitor.Width} × {monitor.Height} · {monitor.AspectRatio}）";
        _startButton.Enabled = false;
        _exportButton.Enabled = false;

        _testWindow = new TestWindow(_currentSession);
        _testWindow.ResultsChanged += () => BeginInvoke(() =>
        {
            _grid.Refresh();
            UpdateSummary();
        });
        _testWindow.SessionEnded += session => BeginInvoke(() => HandleSessionEnded(session));
        _testWindow.Show(this);
    }

    private void HandleSessionEnded(TestSession session)
    {
        _testWindow = null;
        _startButton.Enabled = _monitors.Count > 0;
        _exportButton.Enabled = true;
        _grid.Refresh();
        UpdateSummary();

        try
        {
            var path = ReportService.Export(session);
            _statusLabel.Text = $"测试已结束，报告已保存：{path}";
            MessageBox.Show(
                $"测试已结束。\n\n综合结果：{session.OverallResult}\n通过：{session.PassedCount}　失败：{session.FailedCount}　已查看：{session.ViewedCount}\n\n报告已保存到：\n{path}",
                "测试完成", MessageBoxButtons.OK,
                session.FailedCount > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "测试已结束，但报告保存失败：" + ex.Message;
            MessageBox.Show("测试已结束，但报告保存失败：\n\n" + ex.Message, "报告错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportCurrentSession(bool notify)
    {
        if (_currentSession is null) return;
        _grid.EndEdit();
        try
        {
            var path = ReportService.Export(_currentSession);
            _statusLabel.Text = "报告已更新：" + path;
            if (notify)
                MessageBox.Show("报告已重新导出：\n\n" + path, "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("导出失败：\n\n" + ex.Message, "报告错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdateSummary()
    {
        if (_currentSession is null) return;
        _summaryLabel.Text = $"通过 {_currentSession.PassedCount} · 失败 {_currentSession.FailedCount} · 已查看 {_currentSession.ViewedCount} · 待测试 {_currentSession.Results.Count(x => x.Status == TestStatus.Pending)}";
    }

    private void GridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (_grid.Columns[e.ColumnIndex].DataPropertyName != "StatusText" || e.RowIndex < 0) return;
        var result = _grid.Rows[e.RowIndex].DataBoundItem as TestResult;
        if (result is null) return;
        var style = e.CellStyle ?? _grid.DefaultCellStyle;
        style.Font = new Font(Font, FontStyle.Bold);
        style.ForeColor = result.Status switch
        {
            TestStatus.Passed => Color.FromArgb(17, 126, 73),
            TestStatus.Failed => Color.FromArgb(183, 37, 52),
            TestStatus.Viewed => Color.FromArgb(156, 105, 14),
            _ => Muted
        };
    }

    private void ShowHelp()
    {
        MessageBox.Show(
            "使用步骤\n\n" +
            "1. 选择目标显示器，软件会自动识别当前分辨率、宽高比、刷新率、色深和缩放。\n" +
            "2. 可填写资产编号和操作员，设置每项停留时间。\n" +
            "3. 点击“开始全屏测试”，按画面提示目视检查。\n" +
            "4. 空格/P = 通过，F = 失败，右方向键 = 仅查看并跳过，左方向键 = 上一项。\n" +
            "5. A = 暂停/继续自动轮播，F12 = 固定/隐藏提示层，Esc = 结束。\n\n" +
            "测试图会按目标屏幕的实际物理像素生成，支持 HD、FHD、QHD、4K、5K、8K、16:10、超宽屏、双宽屏和竖屏。\n\n" +
            "纯色图显示后，顶部提示层会自动隐藏，以免影响坏点和均匀性观察。报告默认保存在“文档\\显示器测试报告”。",
            "使用说明", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void HandleFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_testWindow is null) return;
        var answer = MessageBox.Show("全屏测试仍在进行，确定结束测试并退出吗？", "确认退出", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            e.Cancel = true;
            return;
        }
        _testWindow.Close();
    }

    private Panel MakeCard(int width, int height) => new()
    {
        Width = width,
        Height = height,
        BackColor = Color.White,
        Margin = new Padding(0, 0, 0, 12),
        BorderStyle = BorderStyle.FixedSingle
    };

    private Label MakeSectionTitle(string text, int x, int y) => new()
    {
        Text = text,
        ForeColor = Navy,
        Font = new Font(Font.FontFamily, 11f, FontStyle.Bold),
        AutoSize = true,
        Location = new Point(x, y)
    };

    private Label MakeFieldLabel(string text, int x, int y) => new()
    {
        Text = text,
        ForeColor = Muted,
        Font = new Font(Font.FontFamily, 8.5f),
        AutoSize = true,
        Location = new Point(x, y)
    };

    private Button MakeButton(string text, bool primary)
    {
        var button = new Button { Text = text };
        StyleButton(button, primary);
        return button;
    }

    private void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Blue : Border;
        button.BackColor = primary ? Blue : Color.White;
        button.ForeColor = primary ? Color.White : Navy;
        button.Cursor = Cursors.Hand;
    }
}
