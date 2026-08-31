namespace DisplayTesterSuite;

internal static class PatternCatalog
{
    public static IReadOnlyList<TestPatternDefinition> CreateStandardSuite()
    {
        var items = new (PatternKind Kind, string Name, string Purpose, string Hint)[]
        {
            (PatternKind.Geometry, "几何与边界", "检查画面完整性、比例、过扫描和几何变形", "确认四周白色边框完整可见，网格方正且圆形不变形。"),
            (PatternKind.SolidBlack, "纯黑场", "检查亮点、漏光和黑色均匀性", "在较暗环境观察亮点、边缘漏光和异常发亮区域。"),
            (PatternKind.SolidWhite, "纯白场", "检查暗点、污点和白色均匀性", "观察暗点、色斑、脏屏和亮度不均。"),
            (PatternKind.SolidRed, "纯红场", "检查红色子像素、坏点和色彩均匀性", "观察黑点、异色点和局部色偏。"),
            (PatternKind.SolidGreen, "纯绿场", "检查绿色子像素、坏点和色彩均匀性", "观察黑点、异色点和局部色偏。"),
            (PatternKind.SolidBlue, "纯蓝场", "检查蓝色子像素、坏点和色彩均匀性", "观察黑点、异色点和局部色偏。"),
            (PatternKind.Gray25, "25% 灰场", "检查暗部均匀性、脏屏和色偏", "从正面观察是否有条带、云斑或局部偏色。"),
            (PatternKind.Gray50, "50% 灰场", "检查中灰均匀性和脏屏效应", "观察大面积明暗不均、竖带和色温差异。"),
            (PatternKind.Gray75, "75% 灰场", "检查亮部均匀性和色温一致性", "观察边角变暗、色斑和不均匀区域。"),
            (PatternKind.GrayGradient, "灰阶渐变", "检查灰阶层次、色阶断层和黑白剪裁", "渐变应连续平滑，0–255 两端仍能分辨相邻阶。"),
            (PatternKind.ColorGradient, "RGB 渐变", "检查色彩过渡、色阶和通道异常", "三条彩色渐变应连续，无明显断层或异常色带。"),
            (PatternKind.ColorBars, "色条与饱和度", "检查基本色、互补色和通道映射", "颜色顺序应正确，各色块边界清晰、无串色。"),
            (PatternKind.Checkerboard, "1 像素棋盘格", "检查当前分辨率的点对点映射和像素级锐度", "近距离观察黑白像素应清晰交替；若成灰或闪烁，检查系统缩放、显示器缩放与锐化设置。"),
            (PatternKind.FineLines, "精细线条", "检查单像素横竖线、RGB 分离和缩放模糊", "单像素线条应等宽清晰，无吞线、重影或彩边。"),
            (PatternKind.TextSharpness, "文字清晰度", "检查不同字号文字、边缘和亚像素表现", "从小字号到大字号均应可辨，边缘无明显重影。"),
            (PatternKind.Gamma, "伽马与暗阶", "辅助检查暗部/亮部层次与近黑、近白区分", "应能逐步分辨各阶方块，避免大片合并为纯黑或纯白。"),
            (PatternKind.Motion, "动态响应", "观察拖影、残影、撕裂和响应一致性", "跟随移动方块观察边缘拖尾；本项为目视辅助，并非仪器响应时间测量。")
        };

        return items.Select((x, i) => new TestPatternDefinition(i + 1, x.Kind, x.Name, x.Purpose, x.Hint)).ToList();
    }
}
