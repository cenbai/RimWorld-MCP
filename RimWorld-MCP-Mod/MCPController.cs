using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Verse;

namespace RimWorldMCP
{
    public class MCPController
    {
        private HttpListener _listener;
        private Thread _serverThread;
        private bool _running;
        private readonly int _port = 5199;

        public void Start()
        {
            if (_running) return;
            _running = true;

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add(string.Format("http://localhost:{0}/", _port));
                _listener.Start();
            }
            catch (Exception ex)
            {
                Log.Error(string.Format("[RimWorldMCP] Failed to start: {0}", ex.Message));
                _running = false;
                return;
            }

            _serverThread = new Thread(ListenLoop);
            _serverThread.IsBackground = true;
            _serverThread.Start();

            Log.Message(string.Format("[RimWorldMCP] HTTP server on port {0}", _port));
        }

        public void Stop()
        {
            _running = false;
            if (_listener != null)
            {
                try { _listener.Stop(); _listener.Close(); } catch { }
            }
        }

        private void ListenLoop()
        {
            while (_running)
            {
                try
                {
                    var context = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(_ => HandleRequest(context));
                }
                catch (HttpListenerException) { break; }
                catch (Exception ex)
                {
                    if (_running)
                        Log.Error(string.Format("[RimWorldMCP] Listen error: {0}", ex.Message));
                }
            }
        }

        private void HandleRequest(HttpListenerContext ctx)
        {
            string jsonResult;
            try
            {
                var request = ctx.Request;
                var path = request.Url.AbsolutePath.Trim('/');
                var method = request.HttpMethod;

                if (method == "GET" && path == "api/health")
                {
                    jsonResult = "{\"status\":\"ok\"}";
                }
                else if (method == "GET" && path == "api/pawns")
                {
                    jsonResult = PawnCommands.ListPawns();
                }
                else if (method == "GET" && path.StartsWith("api/pawns/") && path.EndsWith("/state"))
                {
                    var parts = path.Split('/');
                    jsonResult = PawnCommands.GetPawnState(parts[2]);
                }
                else if (method == "POST" && path.StartsWith("api/pawns/") && path.EndsWith("/jobs"))
                {
                    var parts = path.Split('/');
                    var body = new StreamReader(request.InputStream).ReadToEnd();
                    jsonResult = PawnCommands.AssignJob(parts[2], body);
                }
                else if (method == "GET" && path == "api/map")
                {
                    jsonResult = MapScanner.ScanMap();
                }
                else if (method == "GET" && path.StartsWith("api/jobs"))
                {
                    var q = request.Url.Query;
                    if (!string.IsNullOrEmpty(q) && q.StartsWith("?q="))
                        q = Uri.UnescapeDataString(q.Substring(3));
                    else
                        q = "";
                    jsonResult = JobSearch.ListJobs(q);
                }
                else if (method == "POST" && path == "api/debug/load-save")
                {
                    var body = new StreamReader(request.InputStream).ReadToEnd();
                    jsonResult = DebugHelper.LoadSave(body);
                }
                else if (method == "POST" && path == "api/debug/restart")
                {
                    jsonResult = DebugHelper.RestartServer();
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    jsonResult = "{\"error\":\"not_found\"}";
                }
            }
            catch (Exception ex)
            {
                Log.Error(string.Format("[RimWorldMCP] Error: {0}", ex.Message));
                jsonResult = string.Format("{{\"error\":\"{0}\"}}", ex.Message);
            }

            try
            {
                var buffer = Encoding.UTF8.GetBytes(jsonResult);
                ctx.Response.ContentType = "application/json; charset=utf-8";
                ctx.Response.ContentLength64 = buffer.Length;
                ctx.Response.OutputStream.Write(buffer, 0, buffer.Length);
                ctx.Response.OutputStream.Close();
            }
            catch { }
        }
    }
}
