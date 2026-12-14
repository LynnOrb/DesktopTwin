namespace DesktopTwin.View;

/// <summary>
/// 游戏鼠标视口限制的纯状态：
/// 只有在 RDP 客户区内点击后才进入限制；按住 Alt 暂停；Alt 松开时
/// 根据光标是否仍在客户区决定恢复还是回到未限制状态。
/// </summary>
internal sealed class GameMouseCaptureState
{
    internal bool Engaged { get; private set; }
    internal bool AltHeld { get; private set; }

    internal void Engage() => Engaged = true;

    internal void BeginAlt() => AltHeld = true;

    internal void EndAlt(bool cursorInsideClient)
    {
        AltHeld = false;
        if (Engaged && !cursorInsideClient)
        {
            Engaged = false;
        }
    }

    internal void Reset()
    {
        Engaged = false;
        AltHeld = false;
    }
}
