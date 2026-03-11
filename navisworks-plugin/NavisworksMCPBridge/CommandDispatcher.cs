using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NavisworksMCPBridge.Handlers;

namespace NavisworksMCPBridge
{
    public static class CommandDispatcher
    {
        private static readonly Dictionary<string, Func<JObject, JObject>> _handlers =
            new Dictionary<string, Func<JObject, JObject>>(StringComparer.OrdinalIgnoreCase)
        {
            // Model Info
            ["get_model_summary"] = ModelInfoHandler.GetModelSummary,
            ["get_model_tree"] = ModelInfoHandler.GetModelTree,
            ["get_item_properties"] = ModelInfoHandler.GetItemProperties,

            // Selection
            ["get_current_selection"] = SelectionHandler.GetCurrentSelection,
            ["select_items_by_search"] = SelectionHandler.SelectItemsBySearch,
            ["clear_selection"] = SelectionHandler.ClearSelection,

            // Clash
            ["get_clash_tests"] = ClashHandler.GetClashTests,
            ["get_clash_results"] = ClashHandler.GetClashResults,
            ["run_clash_test"] = ClashHandler.RunClashTest,

            // Viewpoints
            ["get_current_viewpoint"] = ViewpointHandler.GetCurrentViewpoint,
            ["get_saved_viewpoints"] = ViewpointHandler.GetSavedViewpoints,
            ["set_viewpoint"] = ViewpointHandler.SetViewpoint,
            ["capture_viewpoint"] = ViewpointHandler.CaptureViewpoint,

            // Visibility
            ["hide_items"] = VisibilityHandler.HideItems,
            ["show_items"] = VisibilityHandler.ShowItems,
            ["isolate_items"] = VisibilityHandler.IsolateItems,
            ["show_all"] = VisibilityHandler.ShowAll,

            // Appearance
            ["override_color"] = AppearanceHandler.OverrideColor,
            ["clear_overrides"] = AppearanceHandler.ClearOverrides,

            // Measure
            ["measure_between"] = MeasureHandler.MeasureBetween,

            // Sections
            ["create_section_plane"] = SectionHandler.CreateSectionPlane,
            ["clear_section_planes"] = SectionHandler.ClearSectionPlanes,

            // Export
            ["export_viewpoint_image"] = ExportHandler.ExportViewpointImage,

            // Batch
            ["batch"] = ExecuteBatch,
        };

        public static JObject Dispatch(string commandName, JObject parameters)
        {
            if (_handlers.TryGetValue(commandName, out var handler))
            {
                return handler(parameters);
            }

            return new JObject
            {
                ["success"] = false,
                ["error"] = $"Unknown command: {commandName}"
            };
        }

        private static JObject ExecuteBatch(JObject parameters)
        {
            var commands = parameters["commands"] as JArray;
            if (commands == null)
                return new JObject { ["success"] = false, ["error"] = "No commands array in batch" };

            var results = new JArray();
            foreach (var cmd in commands)
            {
                string name = cmd["name"]?.ToString() ?? "";
                var parms = cmd["params"] as JObject ?? new JObject();
                try
                {
                    results.Add(Dispatch(name, parms));
                }
                catch (Exception ex)
                {
                    results.Add(new JObject
                    {
                        ["success"] = false,
                        ["error"] = $"Batch sub-command '{name}' failed: {ex.Message}"
                    });
                }
            }

            return new JObject
            {
                ["success"] = true,
                ["results"] = results
            };
        }
    }
}
