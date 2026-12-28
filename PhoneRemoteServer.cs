using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CleanYourTVDesktop
{
    public class PhoneRemoteServer
    {
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, int dx, int dy, uint cButtons, int dwExtraInfo);

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;

        private const byte VK_VOLUME_MUTE = 0xAD;
        private const byte VK_VOLUME_DOWN = 0xAE;
        private const byte VK_VOLUME_UP = 0xAF;
        private const byte VK_MEDIA_PLAY_PAUSE = 0xB3;
        private const byte VK_MEDIA_NEXT_TRACK = 0xB0;
        private const byte VK_MEDIA_PREV_TRACK = 0xB1;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private const int DISCOVERY_PORT = 8764;
        private TcpListener _listener;
        private UdpClient _udpDiscovery;
        private CancellationTokenSource _cts;
        private readonly Action<string, string> _onCommand;
        private readonly Func<string> _getStateJson;
        private readonly Func<string> _getAppsJson;

        public int Port { get; private set; }
        public bool IsRunning { get; private set; }
        public string LastCommand { get; private set; }
        public DateTime LastClientSeen { get; private set; }
        public string LastClientIp { get; private set; }

        public event Action<string> StatusChanged;

        public PhoneRemoteServer(Action<string, string> onCommand, Func<string> getStateJson, Func<string> getAppsJson = null)
        {
            _onCommand = onCommand;
            _getStateJson = getStateJson;
            _getAppsJson = getAppsJson;
            Port = 8765;
            LastCommand = "-";
            LastClientIp = "-";
        }

        public static void HandleMouseCommand(string action, string value)
        {
            try
            {
                if (action == "mouse_move" && !string.IsNullOrEmpty(value))
                {
                    string[] xy = value.Split(',');
                    if (xy.Length == 2)
                    {
                        int dx, dy;
                        if (int.TryParse(xy[0], out dx) && int.TryParse(xy[1], out dy))
                        {
                            POINT pt;
                            if (GetCursorPos(out pt)) SetCursorPos(pt.X + dx, pt.Y + dy);
                        }
                    }
                }
                else if (action == "mouse_click")
                {
                    mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
                    Thread.Sleep(20);
                    mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
                }
                else if (action == "mouse_rclick")
                {
                    mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
                    Thread.Sleep(20);
                    mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
                }
            }
            catch { }
        }

        public static void PressVirtualKey(byte vk)
        {
            try
            {
                keybd_event(vk, 0, 0, UIntPtr.Zero);
                Thread.Sleep(25);
                keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch { }
        }

        public static void HandleSystemMediaKey(string action)
        {
            switch (action)
            {
                case "vol_up": PressVirtualKey(VK_VOLUME_UP); break;
                case "vol_down": PressVirtualKey(VK_VOLUME_DOWN); break;
                case "mute": PressVirtualKey(VK_VOLUME_MUTE); break;
                case "play_pause": PressVirtualKey(VK_MEDIA_PLAY_PAUSE); break;
                case "next": PressVirtualKey(VK_MEDIA_NEXT_TRACK); break;
                case "prev": PressVirtualKey(VK_MEDIA_PREV_TRACK); break;
            }
        }

        public static List<string> GetLocalIpv4Addresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    foreach (var addr in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                            !IPAddress.IsLoopback(addr.Address))
                        {
                            string ip = addr.Address.ToString();
                            if (!list.Contains(ip))
                            {
                                if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                                    list.Insert(0, ip);
                                else
                                    list.Add(ip);
                            }
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public string GetPrimaryUrl()
        {
            var ips = GetLocalIpv4Addresses();
            string ip = ips.Count > 0 ? ips[0] : "localhost";
            return "http://" + ip + ":" + Port + "/";
        }

        public void Start(int preferredPort = 8765)
        {
            if (IsRunning) return;
            int[] tryPorts = { preferredPort, 8766, 8767, 8877, 9876 };
            foreach (int p in tryPorts)
            {
                try
                {
                    _listener = new TcpListener(IPAddress.Any, p);
                    _listener.Start();
                    Port = p;
                    IsRunning = true;
                    _cts = new CancellationTokenSource();
                    Task.Run(() => AcceptLoop(_cts.Token));
                    StartUdpDiscovery(_cts.Token);
                    NotifyStatus("Aktif di " + GetPrimaryUrl());
                    return;
                }
                catch
                {
                    try { if (_listener != null) _listener.Stop(); } catch { }
                    _listener = null;
                }
            }
            IsRunning = false;
            NotifyStatus("Gagal membuka port remote.");
        }

        private void StartUdpDiscovery(CancellationToken token)
        {
            try
            {
                _udpDiscovery = new UdpClient(DISCOVERY_PORT);
                _udpDiscovery.EnableBroadcast = true;
                Task.Run(async () =>
                {
                    while (!token.IsCancellationRequested && _udpDiscovery != null)
                    {
                        try
                        {
                            var res = await _udpDiscovery.ReceiveAsync();
                            string msg = Encoding.UTF8.GetString(res.Buffer).Trim();
                            if (msg == "CYT_DISCOVER")
                            {
                                byte[] reply = Encoding.UTF8.GetBytes("CYT_HERE:" + Port + "|CleanYourTV");
                                await _udpDiscovery.SendAsync(reply, reply.Length, res.RemoteEndPoint);
                            }
                        }
                        catch
                        {
                            if (token.IsCancellationRequested) break;
                        }
                    }
                });
            }
            catch { }
        }

        public void Stop()
        {
            IsRunning = false;
            try { if (_cts != null) _cts.Cancel(); } catch { }
            try { if (_listener != null) _listener.Stop(); } catch { }
            try { if (_udpDiscovery != null) _udpDiscovery.Close(); } catch { }
            _listener = null;
            _udpDiscovery = null;
            NotifyStatus("Nonaktif");
        }

        private void NotifyStatus(string msg)
        {
            var handler = StatusChanged;
            if (handler != null) handler(msg);
        }

        private async Task AcceptLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _listener != null)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    var _ = Task.Run(() => HandleClient(client));
                }
                catch
                {
                    if (token.IsCancellationRequested) break;
                }
            }
        }

        private void HandleClient(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 5000;
                    client.SendTimeout = 5000;
                    var remoteEp = client.Client.RemoteEndPoint as IPEndPoint;
                    string clientIp = remoteEp != null ? remoteEp.Address.ToString() : "unknown";

                    var stream = client.GetStream();
                    using (var reader = new StreamReader(stream, Encoding.UTF8, false, 4096, true))
                    {
                        string reqLine = reader.ReadLine();
                        if (string.IsNullOrEmpty(reqLine)) return;

                        // Drain headers
                        string hLine;
                        while (!string.IsNullOrEmpty(hLine = reader.ReadLine())) { }

                        string[] parts = reqLine.Split(' ');
                        string rawTarget = parts.Length >= 2 ? parts[1] : "/";
                        string path = rawTarget;
                        string query = "";
                        int qIdx = rawTarget.IndexOf('?');
                        if (qIdx >= 0)
                        {
                            path = rawTarget.Substring(0, qIdx);
                            query = rawTarget.Substring(qIdx + 1);
                        }

                        var qp = ParseQuery(query);
                        LastClientIp = clientIp;
                        LastClientSeen = DateTime.Now;

                        if (path == "/" || path == "/index.html" || path == "/remote")
                        {
                            SendResponse(stream, "200 OK", "text/html; charset=utf-8", BuildRemoteHtml());
                        }
                        else if (path == "/api/state")
                        {
                            string json = _getStateJson != null ? _getStateJson() : "{}";
                            SendResponse(stream, "200 OK", "application/json; charset=utf-8", json);
                        }
                        else if (path == "/api/apps")
                        {
                            string json = _getAppsJson != null ? _getAppsJson() : "[]";
                            SendResponse(stream, "200 OK", "application/json; charset=utf-8", json);
                        }
                        else if (path == "/CleanYourTVRemote.apk" || path == "/apk")
                        {
                            string apkPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CleanYourTVRemote.apk");
                            if (File.Exists(apkPath))
                            {
                                SendFileResponse(stream, "application/vnd.android.package-archive", "CleanYourTVRemote.apk", apkPath);
                            }
                            else
                            {
                                SendResponse(stream, "404 Not Found", "text/plain; charset=utf-8", "APK belum tersedia");
                            }
                        }
                        else if (path == "/hls.min.js")
                        {
                            string hlsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hls.min.js");
                            if (File.Exists(hlsPath))
                            {
                                SendFileResponse(stream, "application/javascript; charset=utf-8", "hls.min.js", hlsPath);
                            }
                            else
                            {
                                SendResponse(stream, "404 Not Found", "text/plain; charset=utf-8", "hls.min.js missing");
                            }
                        }
                        else if (path == "/tvplayer")
                        {
                            string streamUrl = GetParam(qp, "url");
                            string title = GetParam(qp, "title");
                            SendResponse(stream, "200 OK", "text/html; charset=utf-8", BuildTvPlayerHtml(streamUrl, title));
                        }
                        else if (path == "/api/hls-proxy")
                        {
                            string targetUrl = GetParam(qp, "url");
                            HandleHlsProxy(stream, targetUrl);
                        }
                        else if (path == "/api/cmd")
                        {
                            string action = GetParam(qp, "action");
                            string value = GetParam(qp, "value");
                            LastCommand = string.IsNullOrEmpty(value) ? action : (action + ": " + value);
                            if (_onCommand != null && !string.IsNullOrEmpty(action))
                            {
                                _onCommand(action, value);
                            }
                            NotifyStatus("Terhubung · " + clientIp + " (" + action + ")");
                            SendResponse(stream, "200 OK", "application/json; charset=utf-8", "{\"ok\":true,\"action\":\"" + EscapeJson(action) + "\"}");
                        }
                        else if (path == "/manifest.json")
                        {
                            string manifest = "{\"name\":\"CleanYourTV Remote\",\"short_name\":\"TV Remote\",\"start_url\":\"/\",\"display\":\"standalone\",\"background_color\":\"#060912\",\"theme_color\":\"#060912\"}";
                            SendResponse(stream, "200 OK", "application/manifest+json; charset=utf-8", manifest);
                        }
                        else
                        {
                            SendResponse(stream, "404 Not Found", "text/plain; charset=utf-8", "Not Found");
                        }
                    }
                }
                catch { }
            }
        }

        private static Dictionary<string, string> ParseQuery(string q)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(q)) return dict;
            foreach (string pair in q.Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;
                int eq = pair.IndexOf('=');
                if (eq >= 0)
                {
                    string k = Uri.UnescapeDataString(pair.Substring(0, eq).Replace("+", " "));
                    string v = Uri.UnescapeDataString(pair.Substring(eq + 1).Replace("+", " "));
                    dict[k] = v;
                }
                else
                {
                    dict[Uri.UnescapeDataString(pair)] = "";
                }
            }
            return dict;
        }

        private static string GetParam(Dictionary<string, string> qp, string key)
        {
            string val;
            return qp.TryGetValue(key, out val) ? val : "";
        }

        private static string EscapeJson(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static void HandleHlsProxy(NetworkStream stream, string targetUrl)
        {
            if (string.IsNullOrWhiteSpace(targetUrl) ||
                (!targetUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                 !targetUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            {
                SendResponse(stream, "400 Bad Request", "text/plain; charset=utf-8", "Invalid URL");
                return;
            }
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                var req = (HttpWebRequest)WebRequest.Create(targetUrl);
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;
                req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36";
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    string ct = resp.ContentType ?? "application/octet-stream";
                    bool isM3u = targetUrl.IndexOf(".m3u8", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 ct.IndexOf("mpegurl", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isM3u)
                    {
                        string text;
                        using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            text = sr.ReadToEnd();
                        Uri baseUri = new Uri(targetUrl);
                        var sb = new StringBuilder();
                        foreach (string rawLine in text.Split(new[] { '\r', '\n' }, StringSplitOptions.None))
                        {
                            string t = rawLine.Trim();
                            if (t.Length > 0 && !t.StartsWith("#"))
                            {
                                Uri resolved = new Uri(baseUri, t);
                                sb.Append("/api/hls-proxy?url=").Append(Uri.EscapeDataString(resolved.AbsoluteUri)).Append('\n');
                            }
                            else
                            {
                                sb.Append(rawLine).Append('\n');
                            }
                        }
                        SendResponse(stream, "200 OK", "application/vnd.apple.mpegurl; charset=utf-8", sb.ToString());
                    }
                    else
                    {
                        using (var ms = new MemoryStream())
                        {
                            resp.GetResponseStream().CopyTo(ms);
                            byte[] data = ms.ToArray();
                            string header =
                                "HTTP/1.1 200 OK\r\n" +
                                "Content-Type: " + ct + "\r\n" +
                                "Content-Length: " + data.Length + "\r\n" +
                                "Access-Control-Allow-Origin: *\r\n" +
                                "Cache-Control: no-store\r\n" +
                                "Connection: close\r\n\r\n";
                            byte[] hb = Encoding.ASCII.GetBytes(header);
                            stream.Write(hb, 0, hb.Length);
                            stream.Write(data, 0, data.Length);
                            stream.Flush();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SendResponse(stream, "502 Bad Gateway", "text/plain; charset=utf-8", ex.Message);
            }
        }

        private static string BuildTvPlayerHtml(string streamUrl, string title)
        {
            string safeTitle = (title ?? "TV Digital").Replace("<", "&lt;").Replace(">", "&gt;");
            string safeUrl = (streamUrl ?? "").Replace("\\", "\\\\").Replace("'", "\\'");
            string proxiedUrl = "/api/hls-proxy?url=" + Uri.EscapeDataString(streamUrl ?? "");
            string safeProxy = proxiedUrl.Replace("\\", "\\\\").Replace("'", "\\'");

            return "<!doctype html><html><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>" +
                   "<style>" +
                   "html,body{margin:0;padding:0;width:100%;height:100%;background:#000;overflow:hidden;font-family:'Segoe UI',sans-serif;color:#fff;}" +
                   "video{width:100%;height:100%;object-fit:contain;background:#000;}" +
                   "#status{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);text-align:center;font-size:15px;color:rgba(255,255,255,0.88);background:rgba(8,12,20,0.82);padding:16px 26px;border-radius:16px;border:1px solid rgba(255,255,255,0.16);}" +
                   "#chtag{position:absolute;top:16px;left:18px;background:rgba(8,12,20,0.74);padding:6px 14px;border-radius:999px;font-size:12px;font-weight:600;border:1px solid rgba(255,255,255,0.16);display:flex;align-items:center;gap:8px;}" +
                   ".dot{width:8px;height:8px;border-radius:50%;background:#ef4444;display:inline-block;}" +
                   "</style>" +
                   "<script src='/hls.min.js'></script>" +
                   "</head><body>" +
                   "<video id='v' controls autoplay playsinline></video>" +
                   "<div id='chtag'><span class='dot'></span>LIVE · " + safeTitle + "</div>" +
                   "<div id='status'>Menghubungkan siaran " + safeTitle + "...</div>" +
                   "<script>" +
                   "const v=document.getElementById('v');const st=document.getElementById('status');" +
                   "const directSrc='" + safeUrl + "';const proxySrc='" + safeProxy + "';" +
                   "let usedProxy=false;let hls=null;" +
                   "function hide(){st.style.display='none';}" +
                   "v.addEventListener('playing',hide);v.addEventListener('canplay',hide);" +
                   "function start(src){" +
                   "  if(hls){try{hls.destroy();}catch(e){}}" +
                   "  if(window.Hls && Hls.isSupported()){" +
                   "    hls=new Hls({enableWorker:false,lowLatencyMode:false,manifestLoadingTimeOut:12000,fragLoadingTimeOut:12000,manifestLoadingMaxRetry:3,fragLoadingMaxRetry:4});" +
                   "    hls.loadSource(src);hls.attachMedia(v);" +
                   "    hls.on(Hls.Events.MANIFEST_PARSED,()=>{v.play().catch(()=>{});});" +
                   "    hls.on(Hls.Events.ERROR,(e,d)=>{" +
                   "      if(d.fatal){" +
                   "        if(!usedProxy){usedProxy=true;st.style.display='block';st.innerText='Mencoba jalur cadangan " + safeTitle + "...';start(proxySrc);}" +
                   "        else{st.style.display='block';st.innerText='Siaran sedang offline atau gangguan server ('+d.details+'). Pilih channel lain di panel kanan.';}" +
                   "      }" +
                   "    });" +
                   "  }else if(v.canPlayType('application/vnd.apple.mpegurl')){" +
                   "    v.src=src;v.play().catch(()=>{});" +
                   "  }else{st.innerText='Pemutar HLS belum tersedia.';}" +
                   "}" +
                   "start(directSrc);" +
                   "</script></body></html>";
        }

        private static void SendFileResponse(NetworkStream stream, string contentType, string fileName, string fullPath)
        {
            byte[] data = File.ReadAllBytes(fullPath);
            string header =
                "HTTP/1.1 200 OK\r\n" +
                "Content-Type: " + contentType + "\r\n" +
                "Content-Disposition: attachment; filename=\"" + fileName + "\"\r\n" +
                "Content-Length: " + data.Length + "\r\n" +
                "Cache-Control: no-store\r\n" +
                "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        private static void SendResponse(NetworkStream stream, string status, string contentType, string body)
        {
            byte[] data = Encoding.UTF8.GetBytes(body ?? "");
            string header =
                "HTTP/1.1 " + status + "\r\n" +
                "Content-Type: " + contentType + "\r\n" +
                "Content-Length: " + data.Length + "\r\n" +
                "Cache-Control: no-store\r\n" +
                "Access-Control-Allow-Origin: *\r\n" +
                "Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            stream.Write(headerBytes, 0, headerBytes.Length);
            stream.Write(data, 0, data.Length);
            stream.Flush();
        }

        private static string BuildRemoteHtml()
        {
            return @"<!doctype html>
<html lang=""id"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no,viewport-fit=cover"">
<meta name=""theme-color"" content=""#060912"">
<meta name=""mobile-web-app-capable"" content=""yes"">
<link rel=""manifest"" href=""/manifest.json"">
<title>CleanYourTV Remote</title>
<style>
  *{box-sizing:border-box;-webkit-tap-highlight-color:transparent;user-select:none;}
  html,body{margin:0;padding:0;min-height:100%;background:radial-gradient(circle at 50% 0%,#12203f 0%,#060912 60%,#030408 100%);color:#fff;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,sans-serif;}
  body{display:flex;flex-direction:column;align-items:center;padding:16px 16px 28px;max-width:460px;margin:0 auto;}
  .top{width:100%;display:flex;align-items:center;justify-content:space-between;margin-bottom:14px;}
  .brand{display:flex;align-items:center;gap:9px;font-weight:700;font-size:17px;letter-spacing:-0.3px;}
  .dot{width:9px;height:9px;border-radius:50%;background:#34d399;box-shadow:0 0 10px #34d399;}
  .status{font-size:12px;color:rgba(255,255,255,0.68);background:rgba(255,255,255,0.08);border:1px solid rgba(255,255,255,0.14);padding:5px 12px;border-radius:999px;max-width:170px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;}
  .row{width:100%;display:grid;gap:10px;margin-bottom:12px;}
  .r3{grid-template-columns:repeat(3,1fr);}
  .r4{grid-template-columns:repeat(4,1fr);}
  .r2{grid-template-columns:repeat(2,1fr);}
  .btn{background:rgba(255,255,255,0.08);border:1px solid rgba(255,255,255,0.14);color:#fff;border-radius:16px;padding:13px 8px;font-size:13px;font-weight:600;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:4px;cursor:pointer;transition:transform .08s,background .12s;}
  .btn:active{transform:scale(0.93);background:rgba(255,255,255,0.22);}
  .btn.accent{background:rgba(16,185,129,0.22);border-color:rgba(52,211,153,0.55);}
  .btn.red{background:rgba(239,68,68,0.22);border-color:rgba(248,113,113,0.5);}
  .btn.blue{background:rgba(56,189,248,0.20);border-color:rgba(56,189,248,0.5);}
  .ic{font-size:18px;line-height:1;}
  .dpad-wrap{margin:10px 0 18px;position:relative;width:258px;height:258px;border-radius:50%;background:radial-gradient(circle,#162035 0%,#0b101d 100%);border:1.5px solid rgba(255,255,255,0.16);box-shadow:0 18px 45px rgba(0,0,0,0.6),inset 0 1px 0 rgba(255,255,255,0.15);touch-action:none;}
  .d-btn{position:absolute;background:transparent;border:none;color:rgba(255,255,255,0.92);font-size:24px;display:flex;align-items:center;justify-content:center;cursor:pointer;}
  .d-btn:active{color:#34d399;transform:scale(0.9);}
  .d-up{top:10px;left:50%;transform:translateX(-50%);width:96px;height:68px;}
  .d-down{bottom:10px;left:50%;transform:translateX(-50%);width:96px;height:68px;}
  .d-left{left:10px;top:50%;transform:translateY(-50%);width:68px;height:96px;}
  .d-right{right:10px;top:50%;transform:translateY(-50%);width:68px;height:96px;}
  .d-ok{top:50%;left:50%;transform:translate(-50%,-50%);width:98px;height:98px;border-radius:50%;background:linear-gradient(145deg,#10b981,#047857);border:2px solid rgba(255,255,255,0.35);color:#fff;font-size:19px;font-weight:800;letter-spacing:0.6px;box-shadow:0 8px 24px rgba(16,185,129,0.45);}
  .d-ok:active{transform:translate(-50%,-50%) scale(0.92);}
  .section-label{width:100%;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:1.1px;color:rgba(255,255,255,0.42);margin:6px 0 8px 2px;}
  .quick-app{border-radius:14px;padding:10px 6px;font-size:11.5px;font-weight:700;border:1px solid rgba(255,255,255,0.16);color:#fff;text-align:center;cursor:pointer;}
  .quick-app:active{transform:scale(0.93);}
  .nf{background:linear-gradient(135deg,#e50914,#7f1d1d);}
  .yt{background:linear-gradient(135deg,#ff2d55,#991b1b);}
  .tv{background:linear-gradient(135deg,#0ea5e9,#1e3a8a);}
  .sp{background:linear-gradient(135deg,#1db954,#14532d);}
  .pv{background:linear-gradient(135deg,#00a8e1,#0369a1);}
  .dp{background:linear-gradient(135deg,#1e6bff,#1e3a8a);}
  .type-box{width:100%;display:flex;gap:8px;margin-top:4px;}
  .type-box input{flex:1;background:rgba(255,255,255,0.08);border:1px solid rgba(255,255,255,0.18);border-radius:12px;color:#fff;padding:11px 13px;font-size:14px;outline:none;}
  .type-box button{background:#0ea5e9;border:none;color:#fff;border-radius:12px;padding:0 16px;font-weight:700;font-size:13px;}
  .hint{font-size:11px;color:rgba(255,255,255,0.34);margin-top:12px;text-align:center;}
</style>
</head>
<body>
  <div class=""top"">
    <div class=""brand""><span class=""dot"" id=""dot""></span>CleanYourTV</div>
    <div class=""status"" id=""state"">Beranda</div>
  </div>

  <div class=""row r3"">
    <button class=""btn red"" onclick=""cmd('screensaver')""><span class=""ic"">🌙</span>Screensaver</button>
    <button class=""btn blue"" onclick=""cmd('fullscreen')""><span class=""ic"">⛶</span>Full Screen</button>
    <button class=""btn"" onclick=""cmd('settings')""><span class=""ic"">⚙</span>Pengaturan</button>
  </div>

  <div class=""dpad-wrap"" id=""pad"">
    <button class=""d-btn d-up"" onclick=""cmd('up')"">▲</button>
    <button class=""d-btn d-left"" onclick=""cmd('left')"">◀</button>
    <button class=""d-btn d-ok"" onclick=""cmd('ok')"">OK</button>
    <button class=""d-btn d-right"" onclick=""cmd('right')"">▶</button>
    <button class=""d-btn d-down"" onclick=""cmd('down')"">▼</button>
  </div>

  <div class=""row r3"">
    <button class=""btn"" onclick=""cmd('back')""><span class=""ic"">↩</span>Kembali</button>
    <button class=""btn accent"" onclick=""cmd('home')""><span class=""ic"">⌂</span>Beranda</button>
    <button class=""btn"" onclick=""cmd('menu')""><span class=""ic"">☰</span>Menu</button>
  </div>

  <div class=""row r4"">
    <button class=""btn"" onclick=""cmd('vol_down')""><span class=""ic"">🔉</span>Vol −</button>
    <button class=""btn"" onclick=""cmd('mute')""><span class=""ic"">🔇</span>Mute</button>
    <button class=""btn"" onclick=""cmd('play_pause')""><span class=""ic"">⏯</span>Play</button>
    <button class=""btn"" onclick=""cmd('vol_up')""><span class=""ic"">🔊</span>Vol +</button>
  </div>

  <div class=""section-label"">Buka Cepat</div>
  <div class=""row r3"">
    <button class=""quick-app nf"" onclick=""launch('netflix')"">Netflix</button>
    <button class=""quick-app yt"" onclick=""launch('youtube')"">YouTube TV</button>
    <button class=""quick-app tv"" onclick=""launch('digital-tv')"">TV Digital</button>
    <button class=""quick-app sp"" onclick=""launch('spotify')"">Spotify</button>
    <button class=""quick-app pv"" onclick=""launch('prime')"">Prime Video</button>
    <button class=""quick-app dp"" onclick=""launch('disney')"">Disney+</button>
  </div>

  <div class=""section-label"">Ketik di PC (Pencarian)</div>
  <div class=""type-box"">
    <input id=""txt"" type=""text"" placeholder=""Ketik judul film / lagu..."">
    <button onclick=""sendText()"">Kirim</button>
  </div>

  <div class=""hint"">Tip: Ketuk ikon titik tiga Chrome → Tambahkan ke Layar Utama</div>
  <a href=""/CleanYourTVRemote.apk"" style=""margin-top:10px;display:inline-block;padding:10px 18px;border-radius:999px;background:rgba(16,185,129,0.22);border:1px solid rgba(52,211,153,0.6);color:#a7f3d0;text-decoration:none;font-size:12.5px;font-weight:700;"">⬇ Unduh Aplikasi Android (.APK)</a>

<script>
  function buzz(){ try{ if(navigator.vibrate) navigator.vibrate(14); }catch(e){} }
  function cmd(a){
    buzz();
    fetch('/api/cmd?action='+encodeURIComponent(a),{method:'POST'}).then(()=>setTimeout(refreshState,160)).catch(()=>{
      document.getElementById('dot').style.background='#f87171';
    });
  }
  function launch(app){
    buzz();
    fetch('/api/cmd?action=launch&value='+encodeURIComponent(app),{method:'POST'}).then(()=>setTimeout(refreshState,220)).catch(()=>{});
  }
  function sendText(){
    const el=document.getElementById('txt');
    const v=el.value.trim();
    if(!v) return;
    buzz();
    fetch('/api/cmd?action=text&value='+encodeURIComponent(v),{method:'POST'}).then(()=>{ el.value=''; }).catch(()=>{});
  }
  document.getElementById('txt').addEventListener('keydown',e=>{ if(e.key==='Enter') sendText(); });
  function refreshState(){
    fetch('/api/state').then(r=>r.json()).then(d=>{
      document.getElementById('dot').style.background='#34d399';
      document.getElementById('state').innerText = d.label || 'Beranda';
    }).catch(()=>{
      document.getElementById('dot').style.background='#f87171';
    });
  }
  // Touch swipe on D-Pad
  let sx=0, sy=0;
  const pad=document.getElementById('pad');
  pad.addEventListener('touchstart',e=>{ const t=e.touches[0]; sx=t.clientX; sy=t.clientY; },{passive:true});
  pad.addEventListener('touchend',e=>{
    const t=e.changedTouches[0]; const dx=t.clientX-sx; const dy=t.clientY-sy;
    if(Math.abs(dx)<36 && Math.abs(dy)<36) return;
    if(Math.abs(dx)>Math.abs(dy)) cmd(dx>0?'right':'left');
    else cmd(dy>0?'down':'up');
  },{passive:true});
  refreshState(); setInterval(refreshState, 4000);
</script>
</body>
</html>";
        }
    }
}
