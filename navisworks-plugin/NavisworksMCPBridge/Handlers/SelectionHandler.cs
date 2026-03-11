using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class SelectionHandler
    {
        public static JObject GetCurrentSelection(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var selection = doc.CurrentSelection.SelectedItems;
            if (selection == null || selection.Count == 0)
            {
                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject
                    {
                        ["count"] = 0,
                        ["items"] = new JArray()
                    }
                };
            }

            var items = new JArray();
            int maxItems = 100;
            int count = 0;
            foreach (ModelItem item in selection)
            {
                items.Add(new JObject
                {
                    ["displayName"] = item.DisplayName ?? "",
                    ["classDisplayName"] = item.ClassDisplayName ?? "",
                    ["path"] = ModelInfoHandler.GetModelItemPath(item),
                    ["isHidden"] = item.IsHidden
                });
                count++;
                if (count >= maxItems) break;
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["count"] = selection.Count,
                    ["items"] = items,
                    ["truncated"] = selection.Count > maxItems
                }
            };
        }

        public static JObject SelectItemsBySearch(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string category = parameters["category"]?.ToString() ?? "";
            string propertyName = parameters["property_name"]?.ToString() ?? "";
            string value = parameters["value"]?.ToString() ?? "";
            string condition = parameters["condition"]?.ToString() ?? "equals";

            if (string.IsNullOrEmpty(value))
                return new JObject { ["success"] = false, ["error"] = "Search value is required" };

            var search = new Search();
            search.Selection.SelectAll();
            search.SearchConditions.Clear();

            var searchCondition = SearchCondition.HasPropertyByDisplayName(category, propertyName);

            switch (condition.ToLower())
            {
                case "contains":
                    searchCondition = searchCondition.DisplayStringContains(value);
                    break;
                case "starts_with":
                    searchCondition = searchCondition.DisplayStringWildcard(value + "*");
                    break;
                case "ends_with":
                    searchCondition = searchCondition.DisplayStringWildcard("*" + value);
                    break;
                case "wildcard":
                    searchCondition = searchCondition.DisplayStringWildcard(value);
                    break;
                default: // equals
                    searchCondition = searchCondition.EqualValue(VariantData.FromDisplayString(value));
                    break;
            }

            search.SearchConditions.Add(searchCondition);
            var foundItems = search.FindAll(doc, false);

            if (foundItems != null && foundItems.Count > 0)
            {
                doc.CurrentSelection.CopyFrom(foundItems);
            }

            int foundCount = foundItems?.Count ?? 0;
            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["foundCount"] = foundCount,
                    ["message"] = foundCount > 0
                        ? $"Found and selected {foundCount} items"
                        : "No items found matching criteria"
                }
            };
        }

        public static JObject ClearSelection(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            doc.CurrentSelection.Clear();
            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject { ["message"] = "Selection cleared" }
            };
        }

        internal static ModelItemCollection ResolveItems(Document doc, JObject parameters)
        {
            string itemPath = parameters["item_path"]?.ToString() ?? "";
            string searchCategory = parameters["search_category"]?.ToString() ?? "";
            string searchProperty = parameters["search_property"]?.ToString() ?? "";
            string searchValue = parameters["search_value"]?.ToString() ?? "";

            if (!string.IsNullOrEmpty(itemPath))
            {
                return ModelInfoHandler.FindItemsByPath(doc, itemPath);
            }

            if (!string.IsNullOrEmpty(searchValue))
            {
                var search = new Search();
                search.Selection.SelectAll();
                search.SearchConditions.Clear();
                var searchCondition = SearchCondition
                    .HasPropertyByDisplayName(searchCategory, searchProperty)
                    .DisplayStringContains(searchValue);
                search.SearchConditions.Add(searchCondition);
                return search.FindAll(doc, false);
            }

            // Fall back to current selection
            return doc.CurrentSelection.SelectedItems;
        }
    }
}
