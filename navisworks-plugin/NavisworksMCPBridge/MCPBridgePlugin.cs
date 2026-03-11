using System;
using System.Windows.Forms;
using Autodesk.Navisworks.Api.Plugins;

namespace NavisworksMCPBridge
{
    [Plugin("MCPBridgePane", "NavisworksMCPBridge",
        DisplayName = "MCP Bridge",
        ToolTip = "Starts the MCP Bridge for Claude AI integration")]
    [DockPanePlugin(300, 100, FixedSize = false)]
    public class MCPBridgePlugin : DockPanePlugin
    {
        private MCPBridgeControl _control;

        public override Control CreateControlPane()
        {
            _control = new MCPBridgeControl();
            CommandMonitor.Instance.Start();
            return _control;
        }

        public override void DestroyControlPane(Control pane)
        {
            CommandMonitor.Instance.Stop();
            _control?.Dispose();
            _control = null;
        }
    }

    public class MCPBridgeControl : UserControl
    {
        private Label _statusLabel;
        private Label _commandCountLabel;
        private Button _toggleButton;
        private Timer _refreshTimer;

        public MCPBridgeControl()
        {
            BackColor = System.Drawing.Color.FromArgb(30, 30, 46);
            Dock = DockStyle.Fill;

            _statusLabel = new Label
            {
                Text = "MCP Bridge: Running",
                ForeColor = System.Drawing.Color.FromArgb(166, 227, 161),
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 30,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };

            _commandCountLabel = new Label
            {
                Text = "Commands processed: 0",
                ForeColor = System.Drawing.Color.FromArgb(205, 214, 244),
                Font = new System.Drawing.Font("Segoe UI", 9),
                Dock = DockStyle.Top,
                Height = 25,
                TextAlign = System.Drawing.ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };

            _toggleButton = new Button
            {
                Text = "Stop Bridge",
                FlatStyle = FlatStyle.Flat,
                BackColor = System.Drawing.Color.FromArgb(69, 71, 90),
                ForeColor = System.Drawing.Color.FromArgb(205, 214, 244),
                Dock = DockStyle.Top,
                Height = 35,
                Margin = new Padding(8)
            };
            _toggleButton.Click += ToggleButton_Click;

            Controls.Add(_toggleButton);
            Controls.Add(_commandCountLabel);
            Controls.Add(_statusLabel);

            _refreshTimer = new Timer { Interval = 1000 };
            _refreshTimer.Tick += (s, e) => UpdateStatus();
            _refreshTimer.Start();
        }

        private void ToggleButton_Click(object sender, EventArgs e)
        {
            if (CommandMonitor.Instance.IsRunning)
            {
                CommandMonitor.Instance.Stop();
                _toggleButton.Text = "Start Bridge";
            }
            else
            {
                CommandMonitor.Instance.Start();
                _toggleButton.Text = "Stop Bridge";
            }
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            bool running = CommandMonitor.Instance.IsRunning;
            _statusLabel.Text = running ? "MCP Bridge: Running" : "MCP Bridge: Stopped";
            _statusLabel.ForeColor = running
                ? System.Drawing.Color.FromArgb(166, 227, 161)
                : System.Drawing.Color.FromArgb(243, 139, 168);
            _commandCountLabel.Text = $"Commands processed: {CommandMonitor.Instance.CommandsProcessed}";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refreshTimer?.Stop();
                _refreshTimer?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
