using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class ModelInfoHandler
    {
        public static JObject GetModelSummary(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var models = new JArray();
            foreach (Model model in doc.Models)
            {
                var rootItem = model.RootItem;
                int itemCount = CountDescendants(rootItem);

                var modelInfo = new JObject
                {
                    ["fileName"] = model.FileName ?? "",
                    ["sourceFileName"] = model.SourceFileName ?? "",
                    ["itemCount"] = itemCount,
                    ["rootDisplayName"] = rootItem?.DisplayName ?? "",
                    ["rootClass"] = rootItem?.ClassDisplayName ?? ""
                };

                // Bounding box
                if (rootItem?.BoundingBox() != null)
                {
                    var bb = rootItem.BoundingBox();
                    modelInfo["boundingBox"] = new JObject
                    {
                        ["minX"] = bb.Min.X,
                        ["minY"] = bb.Min.Y,
                        ["minZ"] = bb.Min.Z,
                        ["maxX"] = bb.Max.X,
                        ["maxY"] = bb.Max.Y,
                        ["maxZ"] = bb.Max.Z
                    };
                }

                models.Add(modelInfo);
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["totalModels"] = models.Count,
                    ["units"] = doc.Units.ToString(),
                    ["models"] = models
                }
            };
        }

        public static JObject GetModelTree(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            int maxDepth = parameters["max_depth"]?.Value<int>() ?? 3;
            var tree = new JArray();

            foreach (Model model in doc.Models)
            {
                tree.Add(BuildTreeNode(model.RootItem, 0, maxDepth));
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["tree"] = tree,
                    ["maxDepth"] = maxDepth
                }
            };
        }

        public static JObject GetItemProperties(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string itemPath = parameters["item_path"]?.ToString() ?? "";

            ModelItemCollection items;
            if (string.IsNullOrEmpty(itemPath))
            {
                items = doc.CurrentSelection.SelectedItems;
                if (items == null || items.Count == 0)
                    return new JObject { ["success"] = false, ["error"] = "No items selected and no item_path provided" };
            }
            else
            {
                items = FindItemsByPath(doc, itemPath);
                if (items.Count == 0)
                    return new JObject { ["success"] = false, ["error"] = $"No items found matching path: {itemPath}" };
            }

            var result = new JArray();
            foreach (ModelItem item in items)
            {
                result.Add(ExtractItemProperties(item));
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["itemCount"] = result.Count,
                    ["items"] = result
                }
            };
        }

        // ── Helpers ────────────────────────────────────────────────────────

        internal static JObject ExtractItemProperties(ModelItem item)
        {
            var categories = new JObject();
            foreach (PropertyCategory category in item.PropertyCategories)
            {
                var props = new JObject();
                foreach (DataProperty prop in category.Properties)
                {
                    props[prop.DisplayName] = SafeGetValue(prop);
                }
                categories[category.DisplayName] = props;
            }

            var result = new JObject
            {
                ["displayName"] = item.DisplayName ?? "",
                ["classDisplayName"] = item.ClassDisplayName ?? "",
                ["path"] = GetModelItemPath(item),
                ["isHidden"] = item.IsHidden
            };

            if (item.BoundingBox() != null)
            {
                var bb = item.BoundingBox();
                result["boundingBox"] = new JObject
                {
                    ["minX"] = bb.Min.X, ["minY"] = bb.Min.Y, ["minZ"] = bb.Min.Z,
                    ["maxX"] = bb.Max.X, ["maxY"] = bb.Max.Y, ["maxZ"] = bb.Max.Z
                };
            }

            result["categories"] = categories;
            return result;
        }

        internal static string GetModelItemPath(ModelItem item)
        {
            var parts = new List<string>();
            var current = item;
            while (current != null)
            {
                if (!string.IsNullOrEmpty(current.DisplayName))
                    parts.Insert(0, current.DisplayName);
                current = current.Parent;
            }
            return string.Join(" > ", parts);
        }

        internal static string SafeGetValue(DataProperty prop)
        {
            try
            {
                if (prop.Value == null) return "(null)";
                if (prop.Value.IsDisplayString) return prop.Value.ToDisplayString();
                if (prop.Value.IsDouble) return prop.Value.ToDouble().ToString();
                if (prop.Value.IsInt32) return prop.Value.ToInt32().ToString();
                if (prop.Value.IsBoolean) return prop.Value.ToBoolean().ToString();
                if (prop.Value.IsDateTime) return prop.Value.ToDateTime().ToString();
                if (prop.Value.IsNamedConstant) return prop.Value.ToNamedConstant().DisplayName;
                if (prop.Value.IsIdentifierString) return prop.Value.ToIdentifierString();
                return prop.Value.ToString();
            }
            catch
            {
                return "(unavailable)";
            }
        }

        internal static ModelItemCollection FindItemsByPath(Document doc, string path)
        {
            var result = new ModelItemCollection();
            var pathParts = path.Split(new[] { " > ", "/", "\\" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (Model model in doc.Models)
            {
                SearchByPath(model.RootItem, pathParts, 0, result);
            }

            return result;
        }

        private static void SearchByPath(ModelItem item, string[] pathParts, int depth, ModelItemCollection results)
        {
            if (depth >= pathParts.Length)
            {
                results.Add(item);
                return;
            }

            string target = pathParts[depth];
            // Check if current item matches
            if (string.Equals(item.DisplayName, target, StringComparison.OrdinalIgnoreCase))
            {
                if (depth == pathParts.Length - 1)
                {
                    results.Add(item);
                    return;
                }
                // Continue matching children
                if (item.Children != null)
                {
                    foreach (var child in item.Children)
                    {
                        SearchByPath(child, pathParts, depth + 1, results);
                    }
                }
            }
            else if (depth == 0 && item.Children != null)
            {
                // At root level, also search children
                foreach (var child in item.Children)
                {
                    SearchByPath(child, pathParts, depth, results);
                }
            }
        }

        private static JObject BuildTreeNode(ModelItem item, int currentDepth, int maxDepth)
        {
            var node = new JObject
            {
                ["name"] = item.DisplayName ?? "(unnamed)",
                ["class"] = item.ClassDisplayName ?? "",
                ["isHidden"] = item.IsHidden
            };

            if (currentDepth < maxDepth && item.Children != null && item.Children.Any())
            {
                var children = new JArray();
                int count = 0;
                foreach (var child in item.Children)
                {
                    children.Add(BuildTreeNode(child, currentDepth + 1, maxDepth));
                    count++;
                    if (count > 100)
                    {
                        children.Add(new JObject { ["name"] = $"... and {item.Children.Count() - 100} more", ["truncated"] = true });
                        break;
                    }
                }
                node["children"] = children;
            }
            else if (item.Children != null && item.Children.Any())
            {
                node["childCount"] = item.Children.Count();
            }

            return node;
        }

        internal static int CountDescendants(ModelItem item)
        {
            if (item == null) return 0;
            int count = 1;
            if (item.Children != null)
            {
                foreach (var child in item.Children)
                {
                    count += CountDescendants(child);
                }
            }
            return count;
        }
    }
}
