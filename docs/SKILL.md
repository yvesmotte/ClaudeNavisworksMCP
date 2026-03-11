---
name: Navisworks MCP Integration
description: Guide for Claude to effectively use Navisworks MCP tools for BIM model coordination
---

# Navisworks MCP Integration Guide

You are connected to Autodesk Navisworks Manage 2026 via MCP tools. You can inspect, navigate, and analyze BIM models.

## Key Concepts

- **Navisworks** is a model review and coordination tool (not a modeler). You can view, analyze, and annotate but not create/edit geometry.
- **Model items** are organized in a tree hierarchy. Reference items by their path (e.g., "Model > Level 1 > Wall-001").
- **Clash detection** finds geometric conflicts between building systems (e.g., ducts hitting beams).
- **Viewpoints** are saved camera positions. Use them to navigate to specific views.
- **Units** depend on the model. Check `get_model_summary` for the document units.

## Workflow Patterns

### Clash Analysis
1. `get_clash_tests` — see what tests exist
2. `get_clash_results` with test name — get detailed results
3. `isolate_items` or `override_color` to highlight clashing elements
4. `capture_viewpoint` to save the view for reports

### Model Exploration
1. `get_model_summary` — overview of loaded files
2. `get_model_tree` with appropriate depth — understand hierarchy
3. `select_items_by_search` to find specific elements
4. `get_item_properties` for detailed property inspection

### Visual Analysis
1. Use `hide_items`/`show_items`/`isolate_items` to focus on specific systems
2. Use `override_color` to color-code elements by category
3. Use `create_section_plane` to cut through the model
4. Use `export_viewpoint_image` to capture screenshots

### Performance Tips
- Use `batch` for multiple operations to reduce round-trips
- Use `max_depth` parameter in `get_model_tree` (start with 2-3 for large models)
- Use `max_results` in `get_clash_results` to limit output size
- Items can be referenced by path, search criteria, or current selection

## Common Property Categories
- **Item**: Name, Type, Layer
- **Element**: Element ID, Category, Family
- **LcOaNode**: Internal Navisworks properties
- **Revit Type/Instance**: Revit-specific parameters (if source is Revit)
