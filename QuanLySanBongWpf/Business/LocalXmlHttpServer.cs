using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using QuanLySanBongWpf.Utilities;

namespace QuanLySanBongWpf.Business
{
    /// <summary>
    /// Máy chủ HTTP cục bộ siêu nhẹ (loopback 127.0.0.1 dùng TcpListener — không cần quyền Administrator)
    /// phục vụ Demo Chương 5.3 (XML + CSS) và Chương 6 (JavaScript XML DOM + XMLHttpRequest AJAX) tránh lỗi CORS file:///.
    /// </summary>
    public sealed class LocalXmlHttpServer
    {
        private static readonly Lazy<LocalXmlHttpServer> _lazy = new Lazy<LocalXmlHttpServer>(() => new LocalXmlHttpServer());
        public static LocalXmlHttpServer Instance => _lazy.Value;

        private readonly object _sync = new object();
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private int _port;

        public bool IsRunning => _listener != null;
        public string BaseUrl => _port > 0 ? $"http://127.0.0.1:{_port}" : "";

        private LocalXmlHttpServer() { }

        public string EnsureStarted()
        {
            lock (_sync)
            {
                if (_listener != null) return BaseUrl;

                // Ưu tiên cổng 5088; nếu đã bận thì để hệ điều hành tự cấp cổng trống.
                try
                {
                    _listener = new TcpListener(IPAddress.Loopback, 5088);
                    _listener.Start();
                }
                catch
                {
                    _listener = new TcpListener(IPAddress.Loopback, 0);
                    _listener.Start();
                }

                _port = ((IPEndPoint)_listener.LocalEndpoint).Port;
                _cts = new CancellationTokenSource();
                Task.Run(() => AcceptLoopAsync(_cts.Token));
                return BaseUrl;
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                try { _cts?.Cancel(); } catch { }
                try { _listener?.Stop(); } catch { }
                _listener = null;
                _cts = null;
                _port = 0;
            }
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                TcpClient client = null;
                try
                {
                    client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    _ = Task.Run(() => HandleClientAsync(client));
                }
                catch
                {
                    client?.Dispose();
                    if (token.IsCancellationRequested) break;
                }
            }
        }

        private static async Task HandleClientAsync(TcpClient client)
        {
            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    client.ReceiveTimeout = 4000;
                    client.SendTimeout = 4000;

                    string requestLine;
                    using (var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true))
                    {
                        requestLine = await reader.ReadLineAsync().ConfigureAwait(false);
                        if (string.IsNullOrWhiteSpace(requestLine)) return;
                        while (!string.IsNullOrEmpty(await reader.ReadLineAsync().ConfigureAwait(false))) { }
                    }

                    string[] parts = requestLine.Split(' ');
                    if (parts.Length < 2)
                    {
                        await WriteTextAsync(stream, 400, "Bad Request", "text/plain; charset=utf-8", "Bad Request").ConfigureAwait(false);
                        return;
                    }

                    string rawTarget = parts[1];
                    int qIdx = rawTarget.IndexOf('?');
                    string path = Uri.UnescapeDataString(qIdx >= 0 ? rawTarget.Substring(0, qIdx) : rawTarget);

                    if (path == "/" || path.Equals("/demo-js", StringComparison.OrdinalIgnoreCase))
                    {
                        string htmlPath = AppPaths.GetHtmlPath("Demo_JS_DOM_Ajax.html");
                        await ServeFileAsync(stream, htmlPath, "text/html; charset=utf-8").ConfigureAwait(false);
                        return;
                    }

                    if (path.StartsWith("/xml/", StringComparison.OrdinalIgnoreCase))
                    {
                        string fileName = Path.GetFileName(path.Substring(5));
                        string ext = Path.GetExtension(fileName ?? "");
                        if (string.IsNullOrWhiteSpace(fileName) ||
                            (!ext.Equals(".xml", StringComparison.OrdinalIgnoreCase) &&
                             !ext.Equals(".css", StringComparison.OrdinalIgnoreCase)))
                        {
                            await WriteTextAsync(stream, 403, "Forbidden", "text/plain; charset=utf-8", "Chỉ cho phép truy cập tập tin .xml hoặc .css.").ConfigureAwait(false);
                            return;
                        }

                        // Tuân thủ phân quyền 3 cấp: chặn TaiKhoan.xml nếu không phải Admin
                        string tableName = Path.GetFileNameWithoutExtension(fileName);
                        if (!XmlSyncService.CanAccessTable(tableName))
                        {
                            await WriteTextAsync(stream, 403, "Forbidden", "text/plain; charset=utf-8", "Chỉ tài khoản Admin mới được phép truy cập TaiKhoan.xml.").ConfigureAwait(false);
                            return;
                        }

                        string fullPath = Path.Combine(AppPaths.XmlFolder, fileName);
                        string mime = ext.Equals(".css", StringComparison.OrdinalIgnoreCase)
                            ? "text/css; charset=utf-8"
                            : "application/xml; charset=utf-8";
                        await ServeFileAsync(stream, fullPath, mime).ConfigureAwait(false);
                        return;
                    }

                    await WriteTextAsync(stream, 404, "Not Found", "text/plain; charset=utf-8", "Không tìm thấy tài nguyên yêu cầu.").ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    try { await WriteTextAsync(stream, 500, "Internal Server Error", "text/plain; charset=utf-8", ex.Message).ConfigureAwait(false); } catch { }
                }
            }
        }

        private static async Task ServeFileAsync(NetworkStream stream, string filePath, string contentType)
        {
            if (!File.Exists(filePath))
            {
                await WriteTextAsync(stream, 404, "Not Found", "text/plain; charset=utf-8", "Không tìm thấy tập tin: " + Path.GetFileName(filePath)).ConfigureAwait(false);
                return;
            }

            byte[] body = File.ReadAllBytes(filePath);
            string header =
                $"HTTP/1.1 200 OK\r\n" +
                $"Content-Type: {contentType}\r\n" +
                $"Content-Length: {body.Length}\r\n" +
                $"Cache-Control: no-store\r\n" +
                $"Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length).ConfigureAwait(false);
            await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
        }

        private static async Task WriteTextAsync(NetworkStream stream, int code, string reason, string contentType, string text)
        {
            byte[] body = Encoding.UTF8.GetBytes(text ?? "");
            string header =
                $"HTTP/1.1 {code} {reason}\r\n" +
                $"Content-Type: {contentType}\r\n" +
                $"Content-Length: {body.Length}\r\n" +
                $"Connection: close\r\n\r\n";
            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            await stream.WriteAsync(headerBytes, 0, headerBytes.Length).ConfigureAwait(false);
            await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
        }
    }
}
