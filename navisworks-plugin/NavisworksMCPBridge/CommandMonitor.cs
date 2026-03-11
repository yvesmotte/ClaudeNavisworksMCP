using System;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge
{
    public class CommandMonitor
    {
        private static readonly Lazy<CommandMonitor> _instance = new Lazy<CommandMonitor>(() => new CommandMonitor());
        public static CommandMonitor Instance => _instance.Value;

        private readonly string _commDir;
        private Thread _monitorThread;
        private volatile bool _running;
        private int _commandsProcessed;

        public bool IsRunning => _running;
        public int CommandsProcessed => _commandsProcessed;

        private CommandMonitor()
        {
            _commDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "navisworks_mcp_comm");
        }

        public void Start()
        {
            if (_running) return;
            Directory.CreateDirectory(_commDir);
            _running = true;
            _monitorThread = new Thread(MonitorLoop)
            {
                IsBackground = true,
                Name = "MCP Command Monitor"
            };
            _monitorThread.Start();
        }

        public void Stop()
        {
            _running = false;
            _monitorThread?.Join(2000);
            _monitorThread = null;
        }

        private void MonitorLoop()
        {
            while (_running)
            {
                try
                {
                    string[] commandFiles = Directory.GetFiles(_commDir, "command_*.json");
                    foreach (string cmdFile in commandFiles)
                    {
                        if (!_running) break;
                        ProcessCommandFile(cmdFile);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[MCPBridge] Monitor error: {ex.Message}");
                }
                Thread.Sleep(100);
            }
        }

        private void ProcessCommandFile(string cmdFile)
        {
            try
            {
                string json = File.ReadAllText(cmdFile);
                var command = JObject.Parse(json);
                string name = command["name"]?.ToString() ?? "";
                var parameters = command["params"] as JObject ?? new JObject();
                long id = command["id"]?.Value<long>() ?? 0;

                JObject response;
                try
                {
                    // Dispatch on UI thread since Navisworks API is STA
                    response = InvokeOnUIThread(() => CommandDispatcher.Dispatch(name, parameters));
                }
                catch (Exception ex)
                {
                    response = new JObject
                    {
                        ["success"] = false,
                        ["error"] = $"Command '{name}' failed: {ex.Message}"
                    };
                }

                // Write response
                string respFile = Path.Combine(_commDir, $"response_{id}.json");
                File.WriteAllText(respFile, response.ToString(Formatting.Indented));
                Interlocked.Increment(ref _commandsProcessed);
            }
            catch (IOException)
            {
                // File may still be written by MCP server, skip and retry next cycle
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[MCPBridge] ProcessCommand error: {ex.Message}");
            }
        }

        private JObject InvokeOnUIThread(Func<JObject> action)
        {
            JObject result = null;
            Exception capturedException = null;

            // Use Navisworks Application.Dispatcher (WinForms STA)
            if (System.Windows.Forms.Application.OpenForms.Count > 0)
            {
                var form = System.Windows.Forms.Application.OpenForms[0];
                if (form.InvokeRequired)
                {
                    form.Invoke(new Action(() =>
                    {
                        try { result = action(); }
                        catch (Exception ex) { capturedException = ex; }
                    }));
                }
                else
                {
                    try { result = action(); }
                    catch (Exception ex) { capturedException = ex; }
                }
            }
            else
            {
                // Fallback: execute directly (might fail for some API calls)
                try { result = action(); }
                catch (Exception ex) { capturedException = ex; }
            }

            if (capturedException != null)
                throw capturedException;

            return result ?? new JObject { ["success"] = false, ["error"] = "No result returned" };
        }
    }
}
