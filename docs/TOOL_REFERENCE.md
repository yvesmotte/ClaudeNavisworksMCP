# Navisworks MCP Tool Reference

## Model Info

### get_model_summary
Returns model file names, item counts, bounding boxes, and document units.
No parameters required.

### get_model_tree
Returns hierarchical tree structure of loaded models.
- `max_depth` (int, default 3): Maximum tree depth to traverse.

### get_item_properties
Returns all property categories and values for model items.
- `item_path` (string): Path like "Model > Level 1 > Wall". Empty = use current selection.

## Selection

### get_current_selection
Returns info about currently selected items. No parameters.

### select_items_by_search
Finds and selects items matching property criteria.
- `category` (string): Property category (e.g., "Element", "Item")
- `property_name` (string): Property name (e.g., "Name", "Type")
- `value` (string): Value to match
- `condition` (string): "equals" | "contains" | "starts_with" | "ends_with" | "wildcard"

### clear_selection
Clears the current selection. No parameters.

## Clash Detection

### get_clash_tests
Lists all clash tests with status and clash counts. No parameters.

### get_clash_results
Gets detailed results for a specific clash test.
- `test_name` (string, required): Name of the clash test
- `max_results` (int, default 50): Maximum results to return

### run_clash_test
Executes a clash test.
- `test_name` (string, required): Name of the clash test to run

## Viewpoints

### get_current_viewpoint
Returns current camera position, projection, and field of view. No parameters.

### get_saved_viewpoints
Lists all saved viewpoints and folders. No parameters.

### set_viewpoint
Navigates to a saved viewpoint or custom camera position.
- `name` (string): Saved viewpoint name (when use_saved=true)
- `position_x/y/z` (float): Camera position (when use_saved=false)
- `direction_x/y/z` (float): Look direction (when use_saved=false)
- `use_saved` (bool, default true): Use saved viewpoint vs custom position

### capture_viewpoint
Saves current view as a named viewpoint.
- `name` (string, required): Name for the viewpoint

## Visibility

All visibility tools accept items by path, search criteria, or current selection:
- `item_path` (string): Hierarchical path
- `search_category/search_property/search_value` (string): Search criteria

### hide_items / show_items / isolate_items
Hide, show, or isolate matched items.

### show_all
Resets all visibility. No parameters.

## Appearance

### override_color
Sets color override on matched items.
- `color` (string): Hex color "#RRGGBB" (default "#FF0000")
- `transparency` (float): 0.0 to 1.0 (default 0.0)
- Plus item resolution parameters (path/search/selection)

### clear_overrides
Resets all appearance overrides. No parameters.

## Measure

### measure_between
Measures distance between two points or selected items.
- `use_selection` (bool, default true): Measure between first two selected items
- `point1_x/y/z`, `point2_x/y/z` (float): Custom points (when use_selection=false)

## Section Planes

### create_section_plane
Adds a clipping plane.
- `alignment` (string): Preset — "top", "bottom", "front", "back", "left", "right"
- `normal_x/y/z` (float): Custom plane normal (when alignment is empty)
- `distance` (float): Distance from origin along normal

### clear_section_planes
Removes all clipping planes. No parameters.

## Export

### export_viewpoint_image
Exports current view as an image.
- `file_path` (string, required): Output path (supports .png, .jpg, .bmp)
- `width` (int, default 1920): Image width
- `height` (int, default 1080): Image height

## Batch

### batch
Executes multiple commands in one round-trip.
- `commands` (JSON string): Array of `{"name": "...", "params": {...}}` objects
