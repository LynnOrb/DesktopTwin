using System.Text.Json;
using DesktopTwin.Models;

namespace DesktopTwin.Tests;

public sealed class WindowPositionTests
{
    [Fact]
    public void OldSettingsWithoutSizeFieldsStillLoad()
    {
        var position = JsonSerializer.Deserialize<WindowPosition>(
            """{"Left":120,"Top":80}""");

        Assert.NotNull(position);
        Assert.Equal(120, position.Left);
        Assert.Equal(80, position.Top);
        Assert.Null(position.Width);
        Assert.Null(position.Height);
        Assert.Null(position.Monitor);
    }

    [Fact]
    public void SizeAndMonitorRoundTrip()
    {
        var original = new WindowPosition(120, 80)
        {
            Width = 1280,
            Height = 720,
            Monitor = @"\\.\DISPLAY2"
        };

        var json = JsonSerializer.Serialize(original);
        var restored = JsonSerializer.Deserialize<WindowPosition>(json);

        Assert.NotNull(restored);
        Assert.Equal(original.Left, restored.Left);
        Assert.Equal(original.Top, restored.Top);
        Assert.Equal(original.Width, restored.Width);
        Assert.Equal(original.Height, restored.Height);
        Assert.Equal(original.Monitor, restored.Monitor);
    }
}
