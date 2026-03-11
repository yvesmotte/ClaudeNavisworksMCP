using System;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class MeasureHandler
    {
        public static JObject MeasureBetween(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            bool useSelection = parameters["use_selection"]?.Value<bool>() ?? true;

            Point3D point1, point2;

            if (useSelection)
            {
                var selection = doc.CurrentSelection.SelectedItems;
                if (selection == null || selection.Count < 2)
                    return new JObject { ["success"] = false, ["error"] = "Select at least 2 items to measure between" };

                var items = new ModelItem[2];
                int i = 0;
                foreach (ModelItem item in selection)
                {
                    items[i++] = item;
                    if (i >= 2) break;
                }

                var bb1 = items[0].BoundingBox();
                var bb2 = items[1].BoundingBox();

                if (bb1 == null || bb2 == null)
                    return new JObject { ["success"] = false, ["error"] = "Cannot get bounding box for selected items" };

                // Use bounding box centers
                point1 = new Point3D(
                    (bb1.Min.X + bb1.Max.X) / 2,
                    (bb1.Min.Y + bb1.Max.Y) / 2,
                    (bb1.Min.Z + bb1.Max.Z) / 2);
                point2 = new Point3D(
                    (bb2.Min.X + bb2.Max.X) / 2,
                    (bb2.Min.Y + bb2.Max.Y) / 2,
                    (bb2.Min.Z + bb2.Max.Z) / 2);
            }
            else
            {
                point1 = new Point3D(
                    parameters["point1_x"]?.Value<double>() ?? 0,
                    parameters["point1_y"]?.Value<double>() ?? 0,
                    parameters["point1_z"]?.Value<double>() ?? 0);
                point2 = new Point3D(
                    parameters["point2_x"]?.Value<double>() ?? 0,
                    parameters["point2_y"]?.Value<double>() ?? 0,
                    parameters["point2_z"]?.Value<double>() ?? 0);
            }

            double dx = point2.X - point1.X;
            double dy = point2.Y - point1.Y;
            double dz = point2.Z - point1.Z;
            double distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            double horizontalDistance = Math.Sqrt(dx * dx + dy * dy);
            double verticalDistance = Math.Abs(dz);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["distance"] = distance,
                    ["horizontalDistance"] = horizontalDistance,
                    ["verticalDistance"] = verticalDistance,
                    ["deltaX"] = dx,
                    ["deltaY"] = dy,
                    ["deltaZ"] = dz,
                    ["point1"] = new JObject { ["x"] = point1.X, ["y"] = point1.Y, ["z"] = point1.Z },
                    ["point2"] = new JObject { ["x"] = point2.X, ["y"] = point2.Y, ["z"] = point2.Z },
                    ["units"] = doc.Units.ToString()
                }
            };
        }
    }
}
