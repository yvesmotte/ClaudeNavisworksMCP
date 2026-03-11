using System;
using System.Linq;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class VisibilityHandler
    {
        public static JObject HideItems(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var items = SelectionHandler.ResolveItems(doc, parameters);
            if (items == null || items.Count == 0)
                return new JObject { ["success"] = false, ["error"] = "No items found to hide" };

            doc.Models.SetHidden(items, true);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = $"Hidden {items.Count} items" }
            };
        }

        public static JObject ShowItems(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var items = SelectionHandler.ResolveItems(doc, parameters);
            if (items == null || items.Count == 0)
                return new JObject { ["success"] = false, ["error"] = "No items found to show" };

            doc.Models.SetHidden(items, false);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = $"Shown {items.Count} items" }
            };
        }

        public static JObject IsolateItems(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var items = SelectionHandler.ResolveItems(doc, parameters);
            if (items == null || items.Count == 0)
                return new JObject { ["success"] = false, ["error"] = "No items found to isolate" };

            // Hide all items first
            var allItems = new ModelItemCollection();
            foreach (Model model in doc.Models)
            {
                allItems.Add(model.RootItem);
                foreach (var desc in model.RootItem.Descendants)
                    allItems.Add(desc);
            }
            doc.Models.SetHidden(allItems, true);

            // Show only the target items and their ancestors
            var showItems = new ModelItemCollection();
            foreach (ModelItem item in items)
            {
                showItems.Add(item);
                // Also show descendants
                if (item.Descendants != null)
                {
                    foreach (var desc in item.Descendants)
                        showItems.Add(desc);
                }
                // Show ancestors so the path is visible
                var parent = item.Parent;
                while (parent != null)
                {
                    showItems.Add(parent);
                    parent = parent.Parent;
                }
            }
            doc.Models.SetHidden(showItems, false);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = $"Isolated {items.Count} items" }
            };
        }

        public static JObject ShowAll(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            doc.Models.ResetAllHidden();

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = "All items are now visible" }
            };
        }
    }
}
