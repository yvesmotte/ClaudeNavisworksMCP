using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class ViewpointHandler
    {
        public static JObject GetCurrentViewpoint(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var vp = doc.CurrentViewpoint.Value;
            var pos = vp.Position;
            var fwd = vp.WorldUpVector;

            var data = new JObject
            {
                ["position"] = new JObject { ["x"] = pos.X, ["y"] = pos.Y, ["z"] = pos.Z },
                ["projection"] = vp.Projection.ToString(),
                ["fieldOfView"] = vp.FocalDistance,
                ["nearDistance"] = vp.NearDistance,
                ["farDistance"] = vp.FarDistance
            };

            return new JObject
            {
                ["success"] = true,
                ["data"] = data
            };
        }

        public static JObject GetSavedViewpoints(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var viewpoints = new JArray();
            CollectViewpoints(doc.SavedViewpoints.Value, viewpoints, "");

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["count"] = viewpoints.Count,
                    ["viewpoints"] = viewpoints
                }
            };
        }

        public static JObject SetViewpoint(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            bool useSaved = parameters["use_saved"]?.Value<bool>() ?? true;

            if (useSaved)
            {
                string name = parameters["name"]?.ToString() ?? "";
                if (string.IsNullOrEmpty(name))
                    return new JObject { ["success"] = false, ["error"] = "Viewpoint name is required" };

                var savedVp = FindSavedViewpoint(doc.SavedViewpoints.Value, name);
                if (savedVp == null)
                    return new JObject { ["success"] = false, ["error"] = $"Saved viewpoint '{name}' not found" };

                doc.SavedViewpoints.CurrentSavedViewpoint = savedVp;
                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject { ["message"] = $"Navigated to viewpoint '{name}'" }
                };
            }
            else
            {
                double px = parameters["position_x"]?.Value<double>() ?? 0;
                double py = parameters["position_y"]?.Value<double>() ?? 0;
                double pz = parameters["position_z"]?.Value<double>() ?? 0;

                var vp = doc.CurrentViewpoint.Value.CreateCopy();
                vp.Position = new Point3D(px, py, pz);
                doc.CurrentViewpoint.CopyFrom(vp);

                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject { ["message"] = $"Viewpoint set to ({px}, {py}, {pz})" }
                };
            }
        }

        public static JObject CaptureViewpoint(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string name = parameters["name"]?.ToString() ?? "MCP Viewpoint";

            var savedVp = new SavedViewpoint(doc.CurrentViewpoint.Value.CreateCopy());
            savedVp.DisplayName = name;
            doc.SavedViewpoints.AddCopy(savedVp);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = $"Viewpoint '{name}' saved" }
            };
        }

        private static void CollectViewpoints(SavedItemCollection items, JArray result, string folderPath)
        {
            foreach (SavedItem item in items)
            {
                string currentPath = string.IsNullOrEmpty(folderPath) ? item.DisplayName : $"{folderPath}/{item.DisplayName}";

                if (item is FolderItem folder)
                {
                    result.Add(new JObject
                    {
                        ["name"] = item.DisplayName,
                        ["path"] = currentPath,
                        ["type"] = "folder"
                    });
                    CollectViewpoints(folder.Children, result, currentPath);
                }
                else if (item is SavedViewpoint vp)
                {
                    result.Add(new JObject
                    {
                        ["name"] = item.DisplayName,
                        ["path"] = currentPath,
                        ["type"] = "viewpoint"
                    });
                }
            }
        }

        private static SavedViewpoint FindSavedViewpoint(SavedItemCollection items, string name)
        {
            foreach (SavedItem item in items)
            {
                if (item is SavedViewpoint vp &&
                    string.Equals(vp.DisplayName, name, StringComparison.OrdinalIgnoreCase))
                {
                    return vp;
                }

                if (item is FolderItem folder)
                {
                    var found = FindSavedViewpoint(folder.Children, name);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}
