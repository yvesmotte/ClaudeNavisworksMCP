# Navisworks Manage 2026 MCP Server

An MCP (Model Context Protocol) server that lets Claude AI interact with Autodesk Navisworks Manage 2026. Inspired by [ClaudeFusion360MCP](https://github.com/rahayesj/ClaudeFusion360MCP).

## Architecture

```
Claude Desktop/Code  <--stdio-->  Python MCP Server  <--file IPC-->  C# Navisworks Plugin
                                  (FastMCP)                          (.NET 4.8 DockPane)
```

Communication uses JSON files in `%USERPROFILE%/navisworks_mcp_comm/`.

## Available Tools

| Category | Tool | Description |
|----------|------|-------------|
| Model Info | `get_model_summary` | Model files, item counts, bounding box |
| Model Info | `get_model_tree` | Hierarchical tree structure |
| Model Info | `get_item_properties` | All properties for items |
| Selection | `get_current_selection` | Currently selected items |
| Selection | `select_items_by_search` | Search & select by property |
| Selection | `clear_selection` | Clear selection |
| Clash | `get_clash_tests` | List clash tests |
| Clash | `get_clash_results` | Detailed clash results |
| Clash | `run_clash_test` | Execute a clash test |
| Viewpoint | `get_current_viewpoint` | Camera position & settings |
| Viewpoint | `get_saved_viewpoints` | List saved viewpoints |
| Viewpoint | `set_viewpoint` | Navigate to viewpoint |
| Viewpoint | `capture_viewpoint` | Save current view |
| Visibility | `hide_items` | Hide items |
| Visibility | `show_items` | Unhide items |
| Visibility | `isolate_items` | Isolate items |
| Visibility | `show_all` | Reset visibility |
| Appearance | `override_color` | Set color override |
| Appearance | `clear_overrides` | Clear overrides |
| Measure | `measure_between` | Distance measurement |
| Section | `create_section_plane` | Add section cut |
| Section | `clear_section_planes` | Remove section cuts |
| Export | `export_viewpoint_image` | Export view as image |
| Utility | `batch` | Multiple commands in one call |

## Setup

### Prerequisites

- Autodesk Navisworks Manage 2026
- Python 3.10+
- .NET Framework 4.8 SDK (included with Visual Studio)

### 1. Install the MCP Server

```bash
cd mcp-server
pip install -r requirements.txt
```

### 2. Build & Deploy the Navisworks Plugin

Run as Administrator:

```bash
cd navisworks-plugin/NavisworksMCPBridge
dotnet build -c Release /p:DeployToNavisworks=true
```

Or use `deploy.bat` (run as Administrator).

### 3. Configure Claude Desktop

Add to your `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "navisworks": {
      "command": "python",
      "args": ["C:/path/to/ClaudeNavisworksMCP/mcp-server/navisworks_mcp_server.py"]
    }
  }
}
```

### 4. Activate in Navisworks

1. Open Navisworks Manage 2026
2. Go to **Home** > **Windows** > **Dockable Windows** > **MCP Bridge**
3. The status panel shows "MCP Bridge: Running"

### 5. Use with Claude

Open Claude Desktop or Claude Code. The Navisworks tools will appear automatically.

Example prompts:
- "Show me a summary of the loaded model"
- "List all clash tests and their results"
- "Hide all mechanical items and color structural items red"
- "Navigate to the saved viewpoint called 'Level 2 Plan'"

## Development

### Project Structure

```
ClaudeNavisworksMCP/
├── mcp-server/
│   ├── navisworks_mcp_server.py    # MCP server (Python)
│   └── requirements.txt
├── navisworks-plugin/
│   └── NavisworksMCPBridge/
│       ├── MCPBridgePlugin.cs      # Plugin entry point
│       ├── CommandMonitor.cs       # File IPC monitor
│       ├── CommandDispatcher.cs    # Command routing
│       └── Handlers/              # One handler per category
├── docs/
│   └── SKILL.md
└── README.md
```

### IPC Protocol

Commands: `~/navisworks_mcp_comm/command_{timestamp}.json`
```json
{"type": "tool", "name": "get_model_summary", "params": {}, "id": 1710000000000}
```

Responses: `~/navisworks_mcp_comm/response_{id}.json`
```json
{"success": true, "data": {...}}
```

## License

MIT
