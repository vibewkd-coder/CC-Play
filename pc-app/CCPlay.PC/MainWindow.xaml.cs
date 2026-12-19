using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace CCPlay.PC;

public partial class MainWindow : Window
{
    private NetworkListener? _listener;
    private VirtualXboxController? _vigem;
    private readonly ControllerState _state = new();
    private DateTime _lastInputAt = DateTime.MinValue;
    private readonly DispatcherTimer _watchdog;
    private IPEndPoint? _lastClient;

    public MainWindow()
    {
        InitializeComponent();
        IpBox.Text = GetLocalIp();
        _watchdog = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _watchdog.Tick += (_, _) => WatchdogTick();
        _watchdog.Start();
        Log("Ready. Install ViGEmBus driver before starting virtual controller.");
    }

    private void StartBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_listener != null) { Log("Already running."); return; }
            int port = int.TryParse(PortBox.Text.Trim(), out var p) ? p : 50505;
            var mode = (ModeCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "WiFi (UDP)";

            EnsureVigem();

            _listener = new NetworkListener(mode, port, OnMessage, msg => Dispatcher.Invoke(() => Log(msg)));
            StatusText.Text = $"Listening ({mode}) on port {port}";
            Log($"Started {mode} on port {port}");
        }
        catch (Exception ex)
        {
            Log("Start error: " + ex.Message);
            MessageBox.Show(ex.Message, "CC-Play start error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void StopBtn_Click(object sender, RoutedEventArgs e)
    {
        StopAll("Stopped by user.");
    }

    private void EnsureVigem()
    {
        if (_vigem != null && _vigem.Connected) return;
        _vigem = new VirtualXboxController();
        _vigem.Connect();
        VigemText.Text = _vigem.Status;
        Log(_vigem.Status);
    }

    private void OnMessage(InputMessage msg, IPEndPoint? remote)
    {
        Dispatcher.Invoke(() =>
        {
            if (remote != null) _lastClient = remote;
            switch (msg.Type?.ToLowerInvariant())
            {
                case "hello":
                    ClientText.Text = $"Device: {msg.Device ?? remote?.ToString() ?? "unknown"}";
                    Log($"Hello from {msg.Device ?? "device"} ({remote})");
                    break;
                case "ping":
                    Log($"Ping from {remote}");
                    break;
                case "bye":
                    Log("Device disconnected (bye).");
                    ClientText.Text = "No device";
                    _state.Buttons.Clear(); _state.LX = _state.LY = _state.RX = _state.RY = _state.LT = _state.RT = 0;
                    _vigem?.Apply(_state);
                    break;
                case "input":
                    ApplyInput(msg);
                    _lastInputAt = DateTime.UtcNow;
                    if (remote != null) ClientText.Text = $"Device: {msg.Device ?? remote.ToString()}";
                    break;
                default:
                    // allow input-like packets without explicit type
                    if (msg.Buttons != null || msg.Axes != null || msg.Triggers != null)
                    {
                        ApplyInput(msg);
                        _lastInputAt = DateTime.UtcNow;
                    }
                    break;
            }
        });
    }

    private void ApplyInput(InputMessage msg)
    {
        if (!string.IsNullOrWhiteSpace(msg.Profile)) { _state.Profile = msg.Profile; ProfileBox.Text = msg.Profile; }
        if (msg.Buttons != null)
        {
            foreach (var kv in msg.Buttons)
                _state.Buttons[kv.Key.ToUpperInvariant()] = kv.Value != 0;
        }
        if (msg.Axes != null)
        {
            if (msg.Axes.TryGetValue("LX", out var lx)) _state.LX = ControllerState.Deadzone(ControllerState.Clamp(lx, -1, 1));
            if (msg.Axes.TryGetValue("LY", out var ly)) _state.LY = ControllerState.Deadzone(ControllerState.Clamp(ly, -1, 1));
            if (msg.Axes.TryGetValue("RX", out var rx)) _state.RX = ControllerState.Deadzone(ControllerState.Clamp(rx, -1, 1));
            if (msg.Axes.TryGetValue("RY", out var ry)) _state.RY = ControllerState.Deadzone(ControllerState.Clamp(ry, -1, 1));
        }
        if (msg.Triggers != null)
        {
            if (msg.Triggers.TryGetValue("LT", out var lt)) _state.LT = ControllerState.Clamp(lt, 0, 1);
            if (msg.Triggers.TryGetValue("RT", out var rt)) _state.RT = ControllerState.Clamp(rt, 0, 1);
        }

        try
        {
            _vigem?.Apply(_state);
            InputBox.Text = $"Profile: {_state.Profile ?? "Default"}\n" +
                            $"Buttons: {string.Join(" ", _state.Buttons.Where(x => x.Value).Select(x => x.Key))}\n" +
                            $"LX={_state.LX:F2} LY={_state.LY:F2} RX={_state.RX:F2} RY={_state.RY:F2}\n" +
                            $"LT={_state.LT:F2} RT={_state.RT:F2}\n" +
                            $"From: {_lastClient}";
        }
        catch (Exception ex)
        {
            Log("Apply error: " + ex.Message);
        }
    }

    private void WatchdogTick()
    {
        // Safety: if no input for 3 seconds, clear buttons/axes
        if (_lastInputAt != DateTime.MinValue && (DateTime.UtcNow - _lastInputAt).TotalSeconds > 3)
        {
            var had = _state.Buttons.Values.Any(v => v) || Math.Abs(_state.LX) + Math.Abs(_state.LY) + Math.Abs(_state.RX) + Math.Abs(_state.RY) + _state.LT + _state.RT > 0.01;
            if (had)
            {
                _state.Buttons.Clear(); _state.LX = _state.LY = _state.RX = _state.RY = _state.LT = _state.RT = 0;
                try { _vigem?.Apply(_state); } catch { }
                Log("Input timeout: cleared controller state (safety).");
            }
            _lastInputAt = DateTime.MinValue;
        }
    }

    private void StopAll(string reason)
    {
        try { _listener?.Dispose(); } catch { }
        _listener = null;
        try { _vigem?.Dispose(); } catch { }
        _vigem = null;
        StatusText.Text = "Stopped";
        VigemText.Text = "ViGEm: not connected";
        ClientText.Text = "No device";
        Log(reason);
    }

    private void Log(string msg)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
        LogBox.AppendText(line + Environment.NewLine);
        LogBox.ScrollToEnd();
    }

    private static string GetLocalIp()
    {
        try
        {
            foreach (var ip in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    return ip.ToString();
            }
        }
        catch { }
        return "127.0.0.1";
    }

    protected override void OnClosed(EventArgs e)
    {
        _watchdog.Stop();
        StopAll("App closed.");
        base.OnClosed(e);
    }
}
