using System;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class SectionHandler
    {
        public static JObject CreateSectionPlane(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string alignment = parameters["alignment"]?.ToString() ?? "";
            double nx, ny, nz, distance;

            if (!string.IsNullOrEmpty(alignment))
            {
                switch (alignment.ToLower())
                {
                    case "top":    nx = 0; ny = 0; nz = -1; break;
                    case "bottom": nx = 0; ny = 0; nz = 1; break;
                    case "front":  nx = 0; ny = 1; nz = 0; break;
                    case "back":   nx = 0; ny = -1; nz = 0; break;
                    case "left":   nx = 1; ny = 0; nz = 0; break;
                    case "right":  nx = -1; ny = 0; nz = 0; break;
                    default:
                        return new JObject { ["success"] = false, ["error"] = $"Unknown alignment: {alignment}. Use top/bottom/front/back/left/right." };
                }
                distance = parameters["distance"]?.Value<double>() ?? 0;
            }
            else
            {
                nx = parameters["normal_x"]?.Value<double>() ?? 0;
                ny = parameters["normal_y"]?.Value<double>() ?? 0;
                nz = parameters["normal_z"]?.Value<double>() ?? 1;
                distance = parameters["distance"]?.Value<double>() ?? 0;
            }

            try
            {
                // Modify the current viewpoint's clip planes
                var vp = doc.CurrentViewpoint.Value.CreateCopy();
                var clipPlanes = vp.ClipPlanes;
                clipPlanes.Enabled = true;
                clipPlanes.Mode = ClipPlaneSetMode.Planes;

                // Get the first available clip plane and configure it
                var plane = clipPlanes.Get(0);
                var planeCopy = new ClipPlane(plane);

                // Map alignment string to ClipPlaneAlignment enum
                ClipPlaneAlignment clipAlignment = ClipPlaneAlignment.None;
                if (!string.IsNullOrEmpty(alignment))
                {
                    switch (alignment.ToLower())
                    {
                        case "top": clipAlignment = ClipPlaneAlignment.Top; break;
                        case "bottom": clipAlignment = ClipPlaneAlignment.Bottom; break;
                        case "front": clipAlignment = ClipPlaneAlignment.Front; break;
                        case "back": clipAlignment = ClipPlaneAlignment.Back; break;
                        case "left": clipAlignment = ClipPlaneAlignment.Left; break;
                        case "right": clipAlignment = ClipPlaneAlignment.Right; break;
                    }
                }

                if (clipAlignment != ClipPlaneAlignment.None)
                {
                    planeCopy.Initialize(clipAlignment, new UnitVector3D(nx, ny, nz), distance);
                }
                else
                {
                    planeCopy.Initialize(ClipPlaneAlignment.None, new UnitVector3D(nx, ny, nz), distance);
                }
                planeCopy.Enabled = true;

                clipPlanes.CopyFrom(clipPlanes); // refresh
                doc.CurrentViewpoint.CopyFrom(vp);

                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject
                    {
                        ["message"] = $"Section plane created (normal: [{nx}, {ny}, {nz}], distance: {distance})",
                        ["alignment"] = alignment
                    }
                };
            }
            catch (Exception ex)
            {
                return new JObject
                {
                    ["success"] = false,
                    ["error"] = $"Failed to create section plane: {ex.Message}"
                };
            }
        }

        public static JObject ClearSectionPlanes(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            try
            {
                var vp = doc.CurrentViewpoint.Value.CreateCopy();
                var clipPlanes = vp.ClipPlanes;
                clipPlanes.Enabled = false;
                doc.CurrentViewpoint.CopyFrom(vp);

                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject { ["message"] = "All section planes cleared" }
                };
            }
            catch (Exception ex)
            {
                return new JObject
                {
                    ["success"] = false,
                    ["error"] = $"Failed to clear section planes: {ex.Message}"
                };
            }
        }
    }
}
