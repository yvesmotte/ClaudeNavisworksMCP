"""
Navisworks Manage 2026 MCP Server
Communicates with Navisworks via file-based IPC (JSON command/response files).
"""

import json
import os
import time
import glob
from mcp.server.fastmcp import FastMCP

mcp = FastMCP("Navisworks Manage 2026 MCP")

COMM_DIR = os.path.join(os.path.expanduser("~"), "navisworks_mcp_comm")
POLL_INTERVAL = 0.05  # 50ms
MAX_POLLS = 1200  # 60 second timeout


def ensure_comm_dir():
    os.makedirs(COMM_DIR, exist_ok=True)


def send_navisworks_command(command_name: str, params: dict = None) -> dict:
    """Send a command to Navisworks via file IPC and wait for response."""
    ensure_comm_dir()
    cmd_id = int(time.time() * 1000)
    command = {
        "type": "tool",
        "name": command_name,
        "params": params or {},
        "id": cmd_id,
    }

    cmd_file = os.path.join(COMM_DIR, f"command_{cmd_id}.json")
    with open(cmd_file, "w", encoding="utf-8") as f:
        json.dump(command, f)

    resp_file = os.path.join(COMM_DIR, f"response_{cmd_id}.json")
    for _ in range(MAX_POLLS):
        if os.path.exists(resp_file):
            try:
                with open(resp_file, "r", encoding="utf-8") as f:
                    response = json.load(f)
                os.remove(resp_file)
                if os.path.exists(cmd_file):
                    os.remove(cmd_file)
                return response
            except (json.JSONDecodeError, IOError):
                time.sleep(POLL_INTERVAL)
                continue
        time.sleep(POLL_INTERVAL)

    # Cleanup on timeout
    if os.path.exists(cmd_file):
        os.remove(cmd_file)
    return {"success": False, "error": "Timeout waiting for Navisworks response. Is the MCPBridge plugin running?"}


# ── Model Info ──────────────────────────────────────────────────────────────

@mcp.tool()
def get_model_summary() -> str:
    """Get a summary of the loaded Navisworks model including file names, item counts, and bounding box."""
    result = send_navisworks_command("get_model_summary")
    return json.dumps(result, indent=2)


@mcp.tool()
def get_model_tree(max_depth: int = 3) -> str:
    """Get the hierarchical model tree structure.

    Args:
        max_depth: Maximum depth to traverse (default 3). Use lower values for large models.
    """
    result = send_navisworks_command("get_model_tree", {"max_depth": max_depth})
    return json.dumps(result, indent=2)


@mcp.tool()
def get_item_properties(item_path: str = "") -> str:
    """Get all properties for model item(s). If item_path is empty, uses current selection.

    Args:
        item_path: Hierarchical path to the item (e.g. "Model/Level 1/Wall-001"). Empty = use selection.
    """
    result = send_navisworks_command("get_item_properties", {"item_path": item_path})
    return json.dumps(result, indent=2)


# ── Selection ───────────────────────────────────────────────────────────────

@mcp.tool()
def get_current_selection() -> str:
    """Get information about the currently selected items in Navisworks."""
    result = send_navisworks_command("get_current_selection")
    return json.dumps(result, indent=2)


@mcp.tool()
def select_items_by_search(
    category: str = "",
    property_name: str = "",
    value: str = "",
    condition: str = "equals",
) -> str:
    """Search for and select model items by property criteria.

    Args:
        category: Property category name (e.g. "Element", "Item", "LcOaNode").
        property_name: Property name within the category (e.g. "Name", "Type", "Layer").
        value: Value to search for.
        condition: Search condition - "equals", "contains", "starts_with", "ends_with", "wildcard".
    """
    result = send_navisworks_command(
        "select_items_by_search",
        {"category": category, "property_name": property_name, "value": value, "condition": condition},
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def clear_selection() -> str:
    """Clear the current selection in Navisworks."""
    result = send_navisworks_command("clear_selection")
    return json.dumps(result, indent=2)


# ── Clash Detection ────────────────────────────────────────────────────────

@mcp.tool()
def get_clash_tests() -> str:
    """List all clash tests in the model with their status and summary."""
    result = send_navisworks_command("get_clash_tests")
    return json.dumps(result, indent=2)


@mcp.tool()
def get_clash_results(test_name: str, max_results: int = 50) -> str:
    """Get detailed clash results for a specific clash test.

    Args:
        test_name: Name of the clash test to retrieve results for.
        max_results: Maximum number of clash results to return (default 50).
    """
    result = send_navisworks_command(
        "get_clash_results", {"test_name": test_name, "max_results": max_results}
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def run_clash_test(test_name: str) -> str:
    """Execute/re-run a specific clash test.

    Args:
        test_name: Name of the clash test to run.
    """
    result = send_navisworks_command("run_clash_test", {"test_name": test_name})
    return json.dumps(result, indent=2)


# ── Viewpoints ──────────────────────────────────────────────────────────────

@mcp.tool()
def get_current_viewpoint() -> str:
    """Get the current camera viewpoint including position, direction, up vector, and field of view."""
    result = send_navisworks_command("get_current_viewpoint")
    return json.dumps(result, indent=2)


@mcp.tool()
def get_saved_viewpoints() -> str:
    """List all saved viewpoints and viewpoint folders in the model."""
    result = send_navisworks_command("get_saved_viewpoints")
    return json.dumps(result, indent=2)


@mcp.tool()
def set_viewpoint(
    name: str = "",
    position_x: float = 0,
    position_y: float = 0,
    position_z: float = 0,
    direction_x: float = 0,
    direction_y: float = -1,
    direction_z: float = 0,
    use_saved: bool = True,
) -> str:
    """Navigate to a saved viewpoint by name, or set a custom camera position.

    Args:
        name: Name of saved viewpoint to navigate to (when use_saved=True).
        position_x: Camera X position (when use_saved=False).
        position_y: Camera Y position (when use_saved=False).
        position_z: Camera Z position (when use_saved=False).
        direction_x: Camera look direction X (when use_saved=False).
        direction_y: Camera look direction Y (when use_saved=False).
        direction_z: Camera look direction Z (when use_saved=False).
        use_saved: If True, navigate to saved viewpoint by name. If False, use custom position.
    """
    result = send_navisworks_command(
        "set_viewpoint",
        {
            "name": name,
            "position_x": position_x,
            "position_y": position_y,
            "position_z": position_z,
            "direction_x": direction_x,
            "direction_y": direction_y,
            "direction_z": direction_z,
            "use_saved": use_saved,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def capture_viewpoint(name: str) -> str:
    """Save the current view as a named viewpoint.

    Args:
        name: Name for the saved viewpoint.
    """
    result = send_navisworks_command("capture_viewpoint", {"name": name})
    return json.dumps(result, indent=2)


# ── Visibility ──────────────────────────────────────────────────────────────

@mcp.tool()
def hide_items(
    item_path: str = "",
    search_category: str = "",
    search_property: str = "",
    search_value: str = "",
) -> str:
    """Hide items by path or search criteria. Uses selection if no criteria provided.

    Args:
        item_path: Hierarchical path to hide (e.g. "Model/Level 1").
        search_category: Property category for search-based hiding.
        search_property: Property name for search-based hiding.
        search_value: Value to match for search-based hiding.
    """
    result = send_navisworks_command(
        "hide_items",
        {
            "item_path": item_path,
            "search_category": search_category,
            "search_property": search_property,
            "search_value": search_value,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def show_items(
    item_path: str = "",
    search_category: str = "",
    search_property: str = "",
    search_value: str = "",
) -> str:
    """Unhide items by path or search criteria. Uses selection if no criteria provided.

    Args:
        item_path: Hierarchical path to show.
        search_category: Property category for search-based showing.
        search_property: Property name for search-based showing.
        search_value: Value to match for search-based showing.
    """
    result = send_navisworks_command(
        "show_items",
        {
            "item_path": item_path,
            "search_category": search_category,
            "search_property": search_property,
            "search_value": search_value,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def isolate_items(
    item_path: str = "",
    search_category: str = "",
    search_property: str = "",
    search_value: str = "",
) -> str:
    """Isolate items (hide everything else). Uses selection if no criteria provided.

    Args:
        item_path: Hierarchical path to isolate.
        search_category: Property category for search-based isolation.
        search_property: Property name for search-based isolation.
        search_value: Value to match for search-based isolation.
    """
    result = send_navisworks_command(
        "isolate_items",
        {
            "item_path": item_path,
            "search_category": search_category,
            "search_property": search_property,
            "search_value": search_value,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def show_all() -> str:
    """Reset all visibility - show all items in the model."""
    result = send_navisworks_command("show_all")
    return json.dumps(result, indent=2)


# ── Appearance ──────────────────────────────────────────────────────────────

@mcp.tool()
def override_color(
    color: str = "#FF0000",
    item_path: str = "",
    search_category: str = "",
    search_property: str = "",
    search_value: str = "",
    transparency: float = 0.0,
) -> str:
    """Set a color override on items. Uses selection if no criteria provided.

    Args:
        color: Hex color string (e.g. "#FF0000" for red, "#00FF00" for green).
        item_path: Hierarchical path to colorize.
        search_category: Property category for search-based coloring.
        search_property: Property name for search-based coloring.
        search_value: Value to match for search-based coloring.
        transparency: Transparency level 0.0 (opaque) to 1.0 (fully transparent).
    """
    result = send_navisworks_command(
        "override_color",
        {
            "color": color,
            "item_path": item_path,
            "search_category": search_category,
            "search_property": search_property,
            "search_value": search_value,
            "transparency": transparency,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def clear_overrides() -> str:
    """Clear all appearance overrides (color and transparency) in the model."""
    result = send_navisworks_command("clear_overrides")
    return json.dumps(result, indent=2)


# ── Measure ─────────────────────────────────────────────────────────────────

@mcp.tool()
def measure_between(
    point1_x: float = 0,
    point1_y: float = 0,
    point1_z: float = 0,
    point2_x: float = 0,
    point2_y: float = 0,
    point2_z: float = 0,
    use_selection: bool = True,
) -> str:
    """Measure the distance between two points or between selected items.

    Args:
        point1_x: First point X (when use_selection=False).
        point1_y: First point Y (when use_selection=False).
        point1_z: First point Z (when use_selection=False).
        point2_x: Second point X (when use_selection=False).
        point2_y: Second point Y (when use_selection=False).
        point2_z: Second point Z (when use_selection=False).
        use_selection: If True, measure between bounding box centers of first two selected items.
    """
    result = send_navisworks_command(
        "measure_between",
        {
            "point1_x": point1_x,
            "point1_y": point1_y,
            "point1_z": point1_z,
            "point2_x": point2_x,
            "point2_y": point2_y,
            "point2_z": point2_z,
            "use_selection": use_selection,
        },
    )
    return json.dumps(result, indent=2)


# ── Section Planes ──────────────────────────────────────────────────────────

@mcp.tool()
def create_section_plane(
    normal_x: float = 0,
    normal_y: float = 0,
    normal_z: float = 1,
    distance: float = 0,
    alignment: str = "",
) -> str:
    """Create a section/clipping plane in the model.

    Args:
        normal_x: Plane normal X component.
        normal_y: Plane normal Y component.
        normal_z: Plane normal Z component (default 1 = horizontal cut).
        distance: Distance from origin along the normal.
        alignment: Preset alignment - "top", "bottom", "front", "back", "left", "right", or empty for custom.
    """
    result = send_navisworks_command(
        "create_section_plane",
        {
            "normal_x": normal_x,
            "normal_y": normal_y,
            "normal_z": normal_z,
            "distance": distance,
            "alignment": alignment,
        },
    )
    return json.dumps(result, indent=2)


@mcp.tool()
def clear_section_planes() -> str:
    """Remove all section/clipping planes from the model."""
    result = send_navisworks_command("clear_section_planes")
    return json.dumps(result, indent=2)


# ── Export ──────────────────────────────────────────────────────────────────

@mcp.tool()
def export_viewpoint_image(
    file_path: str,
    width: int = 1920,
    height: int = 1080,
) -> str:
    """Export the current viewpoint as an image file.

    Args:
        file_path: Full path for the output image (e.g. "C:/temp/view.png"). Supports PNG, JPG, BMP.
        width: Image width in pixels (default 1920).
        height: Image height in pixels (default 1080).
    """
    result = send_navisworks_command(
        "export_viewpoint_image",
        {"file_path": file_path, "width": width, "height": height},
    )
    return json.dumps(result, indent=2)


# ── Batch ───────────────────────────────────────────────────────────────────

@mcp.tool()
def batch(commands: str) -> str:
    """Execute multiple commands in a single round-trip for better performance.

    Args:
        commands: JSON array of command objects, each with "name" and "params" fields.
                  Example: [{"name": "hide_items", "params": {"item_path": "Mechanical"}},
                            {"name": "override_color", "params": {"item_path": "Structural", "color": "#FF0000"}}]
    """
    try:
        cmd_list = json.loads(commands)
    except json.JSONDecodeError as e:
        return json.dumps({"success": False, "error": f"Invalid JSON for commands: {e}"})

    result = send_navisworks_command("batch", {"commands": cmd_list})
    return json.dumps(result, indent=2)


if __name__ == "__main__":
    mcp.run()
