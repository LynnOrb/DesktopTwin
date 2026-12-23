using System.Windows;
using DesktopTwin.View;
using DrawingSize = System.Drawing.Size;

namespace DesktopTwin.Tests;

public sealed class WindowFitTests
{
    [Fact]
    public void 自适应缩放窗口过宽时只缩小宽度()
    {
        var result = WindowFitCalculator.CalculateAdaptive(
            desktopAspectRatio: 16d / 9d,
            windowWidth: 1620,
            windowHeight: 840,
            viewportWidth: 1600,
            viewportHeight: 800,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Width, result.ChangedAxis);
        Assert.Equal(840, result.Height);
        Assert.Equal(
            1620d - (1600d - 800d * 16d / 9d),
            result.Width,
            3);
        Assert.True(result.Width < 1620);
    }

    [Fact]
    public void 自适应缩放窗口过高时只缩小高度()
    {
        var result = WindowFitCalculator.CalculateAdaptive(
            desktopAspectRatio: 16d / 9d,
            windowWidth: 820,
            windowHeight: 640,
            viewportWidth: 800,
            viewportHeight: 600,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Height, result.ChangedAxis);
        Assert.Equal(820, result.Width);
        Assert.Equal(640d - (600d - 800d * 9d / 16d), result.Height, 3);
        Assert.True(result.Height < 640);
    }

    [Fact]
    public void 自适应比例已匹配时不修改尺寸()
    {
        var result = WindowFitCalculator.CalculateAdaptive(
            desktopAspectRatio: 16d / 9d,
            windowWidth: 1620,
            windowHeight: 940,
            viewportWidth: 1600,
            viewportHeight: 900,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.False(result.Changed);
        Assert.Equal(1620, result.Width);
        Assert.Equal(940, result.Height);
    }

    [Fact]
    public void 自适应比例只有亚像素取整差异时不修改尺寸()
    {
        var result = WindowFitCalculator.CalculateAdaptive(
            desktopAspectRatio: 16d / 9d,
            windowWidth: 1620,
            windowHeight: 940,
            viewportWidth: 1600,
            viewportHeight: 899.8,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.False(result.Changed);
        Assert.Equal(1620, result.Width);
        Assert.Equal(940, result.Height);
    }

    [Fact]
    public void 自适应缩小时尊重窗口最小尺寸且不二次调整()
    {
        var result = WindowFitCalculator.CalculateAdaptive(
            desktopAspectRatio: 16d / 9d,
            windowWidth: 820,
            windowHeight: 800,
            viewportWidth: 800,
            viewportHeight: 760,
            minWidth: 415,
            minHeight: 560,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Height, result.ChangedAxis);
        Assert.Equal(820, result.Width);
        Assert.Equal(560, result.Height);
    }

    [Theory]
    [InlineData(1920, 1080, 1.0, 1000, 600, 990, 560, 1930, 1120)]
    [InlineData(1920, 1080, 1.5, 1000, 600, 990, 560, 1290, 760)]
    [InlineData(1920, 1080, 2.25, 1000, 650, 994, 610, 859.333, 520)]
    public void 关闭自适应时按物理像素和DPI计算窗口外框(
        int desktopWidth,
        int desktopHeight,
        double dpi,
        double windowWidth,
        double windowHeight,
        double viewportWidth,
        double viewportHeight,
        double expectedWindowWidth,
        double expectedWindowHeight)
    {
        var result = WindowFitCalculator.CalculateOneToOne(
            new DrawingSize(desktopWidth, desktopHeight),
            new DpiScale(dpi, dpi),
            windowWidth,
            windowHeight,
            viewportWidth,
            viewportHeight,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Both, result.ChangedAxis);
        Assert.Equal(expectedWindowWidth, result.Width, 3);
        Assert.Equal(expectedWindowHeight, result.Height, 3);
    }

    [Fact]
    public void 关闭自适应时分辨率大于屏幕也不按工作区截断()
    {
        var result = WindowFitCalculator.CalculateOneToOne(
            new DrawingSize(2560, 1440),
            new DpiScale(1, 1),
            windowWidth: 1000,
            windowHeight: 600,
            viewportWidth: 990,
            viewportHeight: 560,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Both, result.ChangedAxis);
        Assert.Equal(2570, result.Width, 3);
        Assert.Equal(1480, result.Height, 3);
    }

    [Fact]
    public void 关闭自适应时达到最小窗口尺寸后停止在一次结果()
    {
        var result = WindowFitCalculator.CalculateOneToOne(
            new DrawingSize(640, 480),
            new DpiScale(2, 2),
            windowWidth: 800,
            windowHeight: 500,
            viewportWidth: 790,
            viewportHeight: 460,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.Equal(WindowFitAxis.Both, result.ChangedAxis);
        Assert.Equal(415, result.Width);
        Assert.Equal(280, result.Height, 3);
    }

    [Fact]
    public void 关闭自适应且尺寸已一致时不修改窗口()
    {
        var result = WindowFitCalculator.CalculateOneToOne(
            new DrawingSize(1280, 720),
            new DpiScale(1, 1),
            windowWidth: 1290,
            windowHeight: 760,
            viewportWidth: 1280,
            viewportHeight: 720,
            minWidth: 415,
            minHeight: 120,
            maxWidth: double.PositiveInfinity,
            maxHeight: double.PositiveInfinity);

        Assert.False(result.Changed);
        Assert.Equal(1290, result.Width);
        Assert.Equal(760, result.Height);
    }
}
