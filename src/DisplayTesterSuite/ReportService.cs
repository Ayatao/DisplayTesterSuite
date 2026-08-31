using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

namespace DisplayTesterSuite;

internal static class ReportService
{
    public static string ReportRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "显示器测试报告");

    public static string Export(TestSession session)
        => Export(session, ReportRoot);

    internal static string Export(TestSession session, string reportRoot)
    {
        Directory.CreateDirectory(reportRoot);
        var asset = Sanitize(string.IsNullOrWhiteSpace(session.AssetId) ? "未编号" : session.AssetId);
        var resolution = Sanitize(session.Monitor.ResolutionClass);
        var baseName = $"显示器测试报告_{resolution}_{session.SessionId}_{asset}";
        var htmlPath = Path.Combine(reportRoot, baseName + ".html");
        var jsonPath = Path.Combine(reportRoot, baseName + ".json");
        var csvPath = Path.Combine(reportRoot, baseName + ".csv");

        File.WriteAllText(jsonPath, JsonSerializer.Serialize(session, new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }), new UTF8Encoding(false));
        File.WriteAllText(csvPath, BuildCsv(session), new UTF8Encoding(true));
        File.WriteAllText(htmlPath, BuildHtml(session), new UTF8Encoding(false));
        return htmlPath;
    }

    public static void OpenFolder()
    {
        Directory.CreateDirectory(ReportRoot);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{ReportRoot}\"") { UseShellExecute = true });
    }

    private static string BuildHtml(TestSession s)
    {
        static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
        var rows = string.Join(Environment.NewLine, s.Results.Select(x =>
            $"<tr><td>{x.Number}</td><td>{E(x.Name)}</td><td>{E(x.Purpose)}</td><td><span class='tag {StatusClass(x.Status)}'>{E(x.StatusText)}</span></td><td>{E(x.CheckedAt?.ToLocalTime().ToString("HH:mm:ss") ?? "—")}</td><td>{E(x.Note)}</td></tr>"));
        var checkRows = string.Join(Environment.NewLine, s.AutomatedChecks.Select(x =>
            $"<tr><td>{E(x.Item)}</td><td>{E(x.Value)}</td><td><span class='tag {(x.Passed ? "pass" : x.IsWarningOnly ? "view" : "fail")}'>{E(x.ResultText)}</span></td></tr>"));
        var overallClass = s.OverallResult == "通过" ? "pass" : s.OverallResult == "不通过" ? "fail" : "view";

        return $$$"""
        <!doctype html>
        <html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
        <title>显示器测试报告 {{{E(s.SessionId)}}}</title>
        <style>
        :root{font-family:"Segoe UI","Microsoft YaHei",sans-serif;color:#172033;background:#f3f6fb}*{box-sizing:border-box}
        body{margin:0;padding:36px}.page{max-width:1180px;margin:auto;background:#fff;border-radius:18px;box-shadow:0 10px 35px #1a33551a;overflow:hidden}
        header{padding:32px 38px;background:linear-gradient(135deg,#10223f,#174f73);color:white}h1{margin:0 0 9px;font-size:29px}.sub{opacity:.78}
        main{padding:30px 38px 42px}.summary{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin:-10px 0 26px}.card{padding:17px;border:1px solid #e6ebf2;border-radius:12px;background:#fafcff}.card b{display:block;font-size:21px;margin-top:7px}.muted{color:#6f7b8f;font-size:13px}
        h2{font-size:18px;margin:29px 0 12px}table{width:100%;border-collapse:collapse;font-size:13px}th{background:#f3f6fa;text-align:left;color:#556176}th,td{border-bottom:1px solid #e8edf3;padding:11px 10px;vertical-align:top}.tag{display:inline-block;padding:3px 9px;border-radius:99px;font-weight:600}.pass{background:#daf7e7;color:#08753c}.fail{background:#ffe2e2;color:#b11e2f}.view{background:#fff1c7;color:#846000}.pending{background:#edf0f5;color:#647084}
        .notice{padding:14px 16px;border-left:4px solid #3b82f6;background:#eff6ff;color:#365377;margin-top:28px;font-size:13px;line-height:1.7}@media(max-width:800px){body{padding:0}.page{border-radius:0}.summary{grid-template-columns:1fr 1fr}main,header{padding-left:20px;padding-right:20px}table{font-size:12px}}
        </style></head><body><div class="page">
        <header><h1>多分辨率显示器测试报告</h1><div class="sub">会话 {{{E(s.SessionId)}}} · {{{E(s.Monitor.FriendlyName)}}}</div></header>
        <main><div class="summary">
          <div class="card"><span class="muted">综合结果</span><b><span class="tag {{{overallClass}}}">{{{E(s.OverallResult)}}}</span></b></div>
          <div class="card"><span class="muted">通过 / 失败</span><b>{{{s.PassedCount}}} / {{{s.FailedCount}}}</b></div>
          <div class="card"><span class="muted">资产编号</span><b>{{{E(string.IsNullOrWhiteSpace(s.AssetId) ? "未填写" : s.AssetId)}}}</b></div>
          <div class="card"><span class="muted">操作员</span><b>{{{E(string.IsNullOrWhiteSpace(s.OperatorName) ? "未填写" : s.OperatorName)}}}</b></div>
        </div>
        <h2>设备与会话</h2>
        <table><tbody>
          <tr><th>显示器</th><td>{{{E(s.Monitor.FriendlyName)}}}（{{{E(s.Monitor.DeviceName)}}}）</td><th>当前模式</th><td>{{{s.Monitor.Width}}} × {{{s.Monitor.Height}}} @ {{{s.Monitor.RefreshRate}}} Hz</td></tr>
          <tr><th>分辨率档位</th><td>{{{E(s.Monitor.ResolutionClass)}}} · {{{E(s.Monitor.AspectRatio)}}}</td><th>像素数量</th><td>{{{s.Monitor.Megapixels.ToString("0.00")}}} MP</td></tr>
          <tr><th>色深 / 缩放</th><td>{{{s.Monitor.BitsPerPixel}}} bit / {{{s.Monitor.ScalingPercent}}}%</td><th>方向</th><td>{{{E(s.Monitor.Orientation)}}}</td></tr>
          <tr><th>开始时间</th><td>{{{E(s.StartedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"))}}}</td><th>结束时间</th><td>{{{E(s.FinishedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "未正常完成")}}}</td></tr>
        </tbody></table>
        <h2>自动检查</h2><table><thead><tr><th>项目</th><th>检测值</th><th>结果</th></tr></thead><tbody>{{{checkRows}}}</tbody></table>
        <h2>测试图检查</h2><table><thead><tr><th>#</th><th>测试项目</th><th>用途</th><th>结果</th><th>时间</th><th>备注</th></tr></thead><tbody>{{{rows}}}</tbody></table>
        <div class="notice">说明：所有测试图均按目标显示器当前实际物理分辨率自适应生成，支持标准、16:10、超宽、双宽和竖屏模式。本工具自动完成显示模式检测、测试图生成、轮播与记录。坏点、漏光、均匀性、拖影等物理缺陷需要操作员目视确认；若需客观量化亮度、色准、响应时间或闪烁，请配合校色仪、亮度计、高速相机等测量设备。</div>
        </main></div></body></html>
        """;
    }

    private static string BuildCsv(TestSession s)
    {
        static string C(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
        var sb = new StringBuilder();
        sb.AppendLine("序号,测试项目,用途,状态,检查时间,备注");
        foreach (var x in s.Results)
            sb.AppendLine(string.Join(",", x.Number, C(x.Name), C(x.Purpose), C(x.StatusText), C(x.CheckedAt?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")), C(x.Note)));
        return sb.ToString();
    }

    private static string StatusClass(TestStatus status) => status switch
    {
        TestStatus.Passed => "pass",
        TestStatus.Failed => "fail",
        TestStatus.Viewed => "view",
        _ => "pending"
    };

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(c => invalid.Contains(c) ? '_' : c)).Trim();
    }
}
