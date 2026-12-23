using System;
using System.Windows;
using WindowSize = System.Drawing.Size;

namespace DesktopTwin.View;

/// <summary>
/// “去除黑边”一次调整的计算结果。
/// </summary>
internal readonly record struct WindowFitResult(
    double Width,
    double Height,
    WindowFitAxis ChangedAxis)
{
    internal bool Changed => ChangedAxis != WindowFitAxis.None;
}

internal enum WindowFitAxis
{
    None = 0,
    Width = 1,
    Height = 2,
    Both = 3
}

/// <summary>
/// 为“去除黑边”菜单计算一次性的窗口外框尺寸。
/// 只负责纯数值计算，不持有窗口状态，也不会循环校正。
/// </summary>
internal static class WindowFitCalculator
{
    /// <summary>
    /// 亚像素级差异不调整，避免画面已经铺满时因标题栏/边框取整来回抖动。
    /// </summary>
    private const double DimensionTolerance = 0.5d;

    private const double Epsilon = 0.01d;

    /// <summary>
    /// 关闭自适应缩放（1:1 模式）：
    /// 让 RDP 视口在物理像素上等于当前分身桌面分辨率。
    /// 1:1 模式不按屏幕工作区截断；分辨率大于屏幕时允许窗口超出屏幕。
    /// </summary>
    internal static WindowFitResult CalculateOneToOne(
        WindowSize desktopPixels,
        DpiScale dpi,
        double windowWidth,
        double windowHeight,
        double viewportWidth,
        double viewportHeight,
        double minWidth,
        double minHeight,
        double maxWidth,
        double maxHeight)
    {
        if (desktopPixels.Width <= 0 || desktopPixels.Height <= 0
            || !double.IsFinite(dpi.DpiScaleX) || dpi.DpiScaleX <= 0
            || !double.IsFinite(dpi.DpiScaleY) || dpi.DpiScaleY <= 0
            || !double.IsFinite(windowWidth) || windowWidth <= 0
            || !double.IsFinite(windowHeight) || windowHeight <= 0
            || !double.IsFinite(viewportWidth) || viewportWidth <= 0
            || !double.IsFinite(viewportHeight) || viewportHeight <= 0)
        {
            return new WindowFitResult(windowWidth, windowHeight, WindowFitAxis.None);
        }

        // 当前外框减去可视区域，得到标题栏、系统边框和 DesktopArea 边距的总占用。
        var chromeWidth = Math.Max(0d, windowWidth - viewportWidth);
        var chromeHeight = Math.Max(0d, windowHeight - viewportHeight);
        var targetViewportWidth = desktopPixels.Width / dpi.DpiScaleX;
        var targetViewportHeight = desktopPixels.Height / dpi.DpiScaleY;
        var targetWidth = Clamp(targetViewportWidth + chromeWidth, minWidth, maxWidth);
        var targetHeight = Clamp(targetViewportHeight + chromeHeight, minHeight, maxHeight);

        var widthChanged = Math.Abs(targetWidth - windowWidth) > Epsilon;
        var heightChanged = Math.Abs(targetHeight - windowHeight) > Epsilon;
        var axis = widthChanged && heightChanged
            ? WindowFitAxis.Both
            : widthChanged
                ? WindowFitAxis.Width
                : heightChanged
                    ? WindowFitAxis.Height
                    : WindowFitAxis.None;
        return new WindowFitResult(targetWidth, targetHeight, axis);
    }

    /// <summary>
    /// 开启自适应缩放：
    /// 画面按比例缩放，黑边只在视口宽高比与画面宽高比不一致时出现。
    /// 只缩小带黑边的那一维，另一维保持不变，且不扩大到屏幕外。
    /// </summary>
    internal static WindowFitResult CalculateAdaptive(
        double desktopAspectRatio,
        double windowWidth,
        double windowHeight,
        double viewportWidth,
        double viewportHeight,
        double minWidth,
        double minHeight,
        double maxWidth,
        double maxHeight)
    {
        if (!double.IsFinite(desktopAspectRatio) || desktopAspectRatio <= 0
            || !double.IsFinite(windowWidth) || windowWidth <= 0
            || !double.IsFinite(windowHeight) || windowHeight <= 0
            || !double.IsFinite(viewportWidth) || viewportWidth <= 0
            || !double.IsFinite(viewportHeight) || viewportHeight <= 0)
        {
            return new WindowFitResult(windowWidth, windowHeight, WindowFitAxis.None);
        }

        var viewportAspectRatio = viewportWidth / viewportHeight;
        var targetViewportWidth = viewportWidth;
        var targetViewportHeight = viewportHeight;
        var axis = WindowFitAxis.None;

        if (viewportAspectRatio > desktopAspectRatio)
        {
            // 窗口过宽：画面上下撑满、左右留黑边，只缩小宽度。
            targetViewportWidth = viewportHeight * desktopAspectRatio;
            if (Math.Abs(viewportWidth - targetViewportWidth) > DimensionTolerance)
            {
                axis = WindowFitAxis.Width;
            }
        }
        else if (viewportAspectRatio < desktopAspectRatio)
        {
            // 窗口过高：画面左右撑满、上下留黑边，只缩小高度。
            targetViewportHeight = viewportWidth / desktopAspectRatio;
            if (Math.Abs(viewportHeight - targetViewportHeight) > DimensionTolerance)
            {
                axis = WindowFitAxis.Height;
            }
        }

        if (axis == WindowFitAxis.None)
        {
            return new WindowFitResult(windowWidth, windowHeight, WindowFitAxis.None);
        }

        var targetWidth = windowWidth;
        var targetHeight = windowHeight;
        if (axis == WindowFitAxis.Width)
        {
            targetWidth = Clamp(
                windowWidth + (targetViewportWidth - viewportWidth),
                minWidth,
                maxWidth);
        }
        else
        {
            targetHeight = Clamp(
                windowHeight + (targetViewportHeight - viewportHeight),
                minHeight,
                maxHeight);
        }

        var widthChanged = Math.Abs(targetWidth - windowWidth) > Epsilon;
        var heightChanged = Math.Abs(targetHeight - windowHeight) > Epsilon;
        var changedAxis = widthChanged && heightChanged
            ? WindowFitAxis.Both
            : widthChanged
                ? WindowFitAxis.Width
                : heightChanged
                    ? WindowFitAxis.Height
                    : WindowFitAxis.None;
        return new WindowFitResult(targetWidth, targetHeight, changedAxis);
    }

    private static double Clamp(double value, double min, double max)
    {
        if (double.IsFinite(min) && min > 0)
        {
            value = Math.Max(value, min);
        }

        if (double.IsFinite(max) && max > 0)
        {
            value = Math.Min(value, max);
        }

        return value;
    }
}
