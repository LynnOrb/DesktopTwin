using DesktopTwin.View;

namespace DesktopTwin.Tests;

public sealed class GameMouseCaptureStateTests
{
    [Fact]
    public void ClickInsideClientEngages()
    {
        var state = new GameMouseCaptureState();

        state.Engage();

        Assert.True(state.Engaged);
        Assert.False(state.AltHeld);
    }

    [Fact]
    public void AltRestoresOnlyWhenCursorIsStillInside()
    {
        var state = new GameMouseCaptureState();
        state.Engage();

        state.BeginAlt();
        Assert.True(state.AltHeld);

        state.EndAlt(cursorInsideClient: true);

        Assert.True(state.Engaged);
        Assert.False(state.AltHeld);
    }

    [Fact]
    public void AltOutsideClearsEngagement()
    {
        var state = new GameMouseCaptureState();
        state.Engage();
        state.BeginAlt();

        state.EndAlt(cursorInsideClient: false);

        Assert.False(state.Engaged);
        Assert.False(state.AltHeld);
    }

    [Fact]
    public void AltWithoutEngagementDoesNotEngage()
    {
        var state = new GameMouseCaptureState();
        state.BeginAlt();

        state.EndAlt(cursorInsideClient: true);

        Assert.False(state.Engaged);
        Assert.False(state.AltHeld);
    }

    [Fact]
    public void ResetClearsBothStates()
    {
        var state = new GameMouseCaptureState();
        state.Engage();
        state.BeginAlt();

        state.Reset();

        Assert.False(state.Engaged);
        Assert.False(state.AltHeld);
    }
}
