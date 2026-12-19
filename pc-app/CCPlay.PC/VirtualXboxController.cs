using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace CCPlay.PC;

public sealed class VirtualXboxController : IDisposable
{
    private ViGEmClient? _client;
    private IXbox360Controller? _ctl;
    public bool Connected { get; private set; }
    public string Status { get; private set; } = "ViGEm: not connected";

    public void Connect()
    {
        try
        {
            _client = new ViGEmClient();
            _ctl = _client.CreateXbox360Controller();
            _ctl.Connect();
            Connected = true;
            Status = "ViGEm: virtual Xbox 360 connected";
        }
        catch (Exception ex)
        {
            Connected = false;
            Status = "ViGEm error: " + ex.Message;
            Cleanup();
            throw;
        }
    }

    public void Apply(ControllerState s)
    {
        if (_ctl == null || !Connected) return;

        SetBtn(Xbox360Button.A, s.Buttons.GetValueOrDefault("A"));
        SetBtn(Xbox360Button.B, s.Buttons.GetValueOrDefault("B"));
        SetBtn(Xbox360Button.X, s.Buttons.GetValueOrDefault("X"));
        SetBtn(Xbox360Button.Y, s.Buttons.GetValueOrDefault("Y"));
        SetBtn(Xbox360Button.Up, s.Buttons.GetValueOrDefault("UP"));
        SetBtn(Xbox360Button.Down, s.Buttons.GetValueOrDefault("DOWN"));
        SetBtn(Xbox360Button.Left, s.Buttons.GetValueOrDefault("LEFT"));
        SetBtn(Xbox360Button.Right, s.Buttons.GetValueOrDefault("RIGHT"));
        SetBtn(Xbox360Button.LeftShoulder, s.Buttons.GetValueOrDefault("LB"));
        SetBtn(Xbox360Button.RightShoulder, s.Buttons.GetValueOrDefault("RB"));
        SetBtn(Xbox360Button.LeftThumb, s.Buttons.GetValueOrDefault("LS"));
        SetBtn(Xbox360Button.RightThumb, s.Buttons.GetValueOrDefault("RS"));
        SetBtn(Xbox360Button.Start, s.Buttons.GetValueOrDefault("START"));
        SetBtn(Xbox360Button.Back, s.Buttons.GetValueOrDefault("BACK"));
        SetBtn(Xbox360Button.Guide, s.Buttons.GetValueOrDefault("GUIDE"));

        _ctl.SetAxisValue(Xbox360Axis.LeftThumbX, ToAxis(s.LX));
        _ctl.SetAxisValue(Xbox360Axis.LeftThumbY, ToAxis(-s.LY)); // invert: up negative in our protocol
        _ctl.SetAxisValue(Xbox360Axis.RightThumbX, ToAxis(s.RX));
        _ctl.SetAxisValue(Xbox360Axis.RightThumbY, ToAxis(-s.RY));

        _ctl.SetSliderValue(Xbox360Slider.LeftTrigger, ToTrigger(s.LT));
        _ctl.SetSliderValue(Xbox360Slider.RightTrigger, ToTrigger(s.RT));

        _ctl.SubmitReport();
    }

    public void Reset()
    {
        Apply(new ControllerState());
    }

    private void SetBtn(Xbox360Button btn, bool pressed)
    {
        _ctl!.SetButtonState(btn, pressed);
    }

    private static short ToAxis(double v)
    {
        v = ControllerState.Clamp(v, -1, 1);
        if (v >= 0) return (short)(v * short.MaxValue);
        return (short)(v * -short.MinValue);
    }

    private static byte ToTrigger(double v)
    {
        v = ControllerState.Clamp(v, 0, 1);
        return (byte)(v * byte.MaxValue);
    }

    private void Cleanup()
    {
        try { _ctl?.Disconnect(); } catch { }
        try { _client?.Dispose(); } catch { }
        _ctl = null;
        _client = null;
    }

    public void Dispose()
    {
        Connected = false;
        Status = "ViGEm: disconnected";
        ResetSafe();
        Cleanup();
    }

    private void ResetSafe()
    {
        try { Reset(); } catch { }
    }
}
