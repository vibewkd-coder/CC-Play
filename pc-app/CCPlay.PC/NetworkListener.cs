using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace CCPlay.PC;

public sealed class NetworkListener : IDisposable
{
    private UdpClient? _udp;
    private TcpListener? _tcp;
    private CancellationTokenSource? _cts;
    private readonly Action<InputMessage, IPEndPoint?> _onMessage;
    private readonly Action<string> _log;

    public NetworkListener(string mode, int port, Action<InputMessage, IPEndPoint?> onMessage, Action<string> log)
    {
        _onMessage = onMessage;
        _log = log;
        _cts = new CancellationTokenSource();

        // UDP for WiFi/USB-network modes (and also useful generally)
        if (mode.StartsWith("WiFi", StringComparison.OrdinalIgnoreCase) || mode.StartsWith("USB", StringComparison.OrdinalIgnoreCase))
        {
            _udp = new UdpClient(port);
            _ = Task.Run(() => UdpLoop(_cts.Token));
            _log($"UDP listening on port {port}");
        }

        // TCP listener for USB/Bluetooth fallback/bridge scenarios
        if (mode.StartsWith("USB", StringComparison.OrdinalIgnoreCase) || mode.StartsWith("Bluetooth", StringComparison.OrdinalIgnoreCase))
        {
            _tcp = new TcpListener(IPAddress.Any, port);
            _tcp.Start();
            _ = Task.Run(() => TcpAcceptLoop(_cts.Token));
            _log($"TCP listening on port {port}");
        }

        if (mode.StartsWith("Bluetooth", StringComparison.OrdinalIgnoreCase))
        {
            _log("Bluetooth mode: use a BT serial/RFCOMM bridge to this TCP port, or use WiFi/USB for direct app-to-app connection.");
        }
    }

    private async Task UdpLoop(CancellationToken ct)
    {
        if (_udp == null) return;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var result = await _udp.ReceiveAsync(ct);
                HandlePacket(result.Buffer, result.RemoteEndPoint);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception ex) { _log("UDP error: " + ex.Message); }
        }
    }

    private async Task TcpAcceptLoop(CancellationToken ct)
    {
        if (_tcp == null) return;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var client = await _tcp.AcceptTcpClientAsync(ct);
                _log("TCP client connected");
                _ = Task.Run(() => TcpClientLoop(client, ct), ct);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception ex) { _log("TCP accept error: " + ex.Message); }
        }
    }

    private async Task TcpClientLoop(TcpClient client, CancellationToken ct)
    {
        try
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                while (!ct.IsCancellationRequested && client.Connected)
                {
                    string? line;
                    try { line = await reader.ReadLineAsync(ct); }
                    catch { break; }
                    if (line == null) break;
                    HandlePacket(Encoding.UTF8.GetBytes(line), client.Client.RemoteEndPoint as IPEndPoint);
                }
            }
        }
        catch { }
        _log("TCP client disconnected");
    }

    private void HandlePacket(byte[] data, IPEndPoint? remote)
    {
        try
        {
            var json = Encoding.UTF8.GetString(data).Trim();
            if (string.IsNullOrWhiteSpace(json)) return;
            var msg = JsonSerializer.Deserialize<InputMessage>(json);
            if (msg == null) return;
            _onMessage(msg, remote);
        }
        catch (Exception ex)
        {
            _log("Bad packet: " + ex.Message);
        }
    }

    public void Dispose()
    {
        try { _cts?.Cancel(); } catch { }
        try { _udp?.Close(); } catch { }
        try { _udp?.Dispose(); } catch { }
        try { _tcp?.Stop(); } catch { }
        _cts?.Dispose();
    }
}
