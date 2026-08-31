# 多分辨率显示器自动化测试工具

这是一个面向 Windows 10/11 的 WinForms 显示器验收工具。程序读取目标显示器当前物理模式，按实际像素尺寸生成测试图，不依赖固定的 4K 或 16:9 假设。

## 主要能力

- 自动枚举多显示器，并读取分辨率、刷新率、色深、缩放和方向。
- 识别 HD、FHD、QHD、WUXGA、WQXGA、UWQHD、4K、5K2K、5K、6K、8K、21:9、24:10、32:9 及竖屏模式。
- 未收录的自定义分辨率仍可测试，网格会依据实际宽高比自动生成。
- 17 组测试图：几何边界、六组纯色/灰场、灰阶、RGB 渐变、色条、1 像素棋盘格、精细线条、文字、伽马和动态响应。
- 自动轮播、循环烧机、人工通过/失败判定。
- 自动导出 HTML、CSV、JSON 报告。
- Per-Monitor V2 DPI 感知，确保测试窗口按目标屏幕物理像素绘制。

## 工程结构

```text
DisplayTesterSuite.sln
├─ src/DisplayTesterSuite/
│  ├─ MainForm.cs             控制台界面与测试流程
│  ├─ TestWindow.cs           目标屏全屏窗口、计时和快捷键
│  ├─ PatternRenderer.cs      像素级测试图渲染器
│  ├─ PatternCatalog.cs       17 项标准测试套件
│  ├─ ResolutionCatalog.cs    分辨率、宽高比与网格模型
│  ├─ MonitorService.cs       Windows 显示模式和 DPI 读取
│  ├─ ReportService.cs        HTML/CSV/JSON 报告
│  ├─ SelfTest.cs             跨分辨率无界面自测
│  └─ Models.cs               会话和结果数据模型
├─ scripts/publish-win-x64.ps1
└─ docs/
```

## 开发与构建

要求：Windows 10/11、.NET 8 SDK。工程没有第三方 NuGet 依赖。

```powershell
dotnet build .\DisplayTesterSuite.sln -c Release
```

生成无需预装 .NET 的 x64 单文件 EXE：

```powershell
.\scripts\publish-win-x64.ps1
```

输出位于 `artifacts/win-x64/DisplayTesterSuite.exe`。

## 无界面自测

```powershell
.\artifacts\win-x64\DisplayTesterSuite.exe --self-test --self-test-log .\artifacts\self-test.log
```

自测会运行完整 17 项 QHD 渲染，并在 HD、FHD、16:10、超宽、双宽、4K、5K、8K 和竖屏矩阵上验证关键响应式测试图，同时验证报告导出。

## 设计边界

软件可以自动验证显示模式、生成测试图、轮播和记录结果，但坏点、漏光、色彩均匀性和拖影属于面板物理表现，需要操作员目视确认。客观的亮度、色准、响应时间或闪烁测量仍需校色仪、亮度计或高速相机。
