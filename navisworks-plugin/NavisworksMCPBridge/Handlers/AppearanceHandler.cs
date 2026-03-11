using System;
using System.Globalization;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class AppearanceHandler
    {
        public static JObject OverrideColor(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string colorHex = parameters["color"]?.ToString() ?? "#FF0000";
            double transparency = parameters["transparency"]?.Value<double>() ?? 0.0;

            var items = SelectionHandler.ResolveItems(doc, parameters);
            if (items == null || items.Count == 0)
                return new JObject { ["success"] = false, ["error"] = "No items found to color" };

            // Parse hex color
            if (!TryParseHexColor(colorHex, out double r, out double g, out double b))
                return new JObject { ["success"] = false, ["error"] = $"Invalid color format: {colorHex}. Use #RRGGBB." };

            var color = new Color(r, g, b);
            doc.Models.OverridePermanentColor(items, color);

            if (transparency > 0)
            {
                doc.Models.OverridePermanentTransparency(items, transparency);
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["message"] = $"Applied color {colorHex} to {items.Count} items",
                    ["transparency"] = transparency
                }
            };
        }

        public static JObject ClearOverrides(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            doc.Models.ResetAllPermanentMaterials();

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = "All appearance overrides cleared" }
            };
        }

        private static bool TryParseHexColor(string hex, out double r, out double g, out double b)
        {
            r = g = b = 0;
            hex = hex.TrimStart('#');
            if (hex.Length != 6) return false;

            if (int.TryParse(hex.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int ri) &&
                int.TryParse(hex.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int gi) &&
                int.TryParse(hex.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int bi))
            {
                r = ri / 255.0;
                g = gi / 255.0;
                b = bi / 255.0;
                return true;
            }
            return false;
        }
    }
}
