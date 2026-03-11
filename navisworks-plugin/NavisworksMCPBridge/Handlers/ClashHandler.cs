using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Clash;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class ClashHandler
    {
        public static JObject GetClashTests(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            var clashPlugin = doc.GetClash();
            if (clashPlugin == null)
                return new JObject { ["success"] = false, ["error"] = "Clash detection not available" };

            var tests = new JArray();
            foreach (ClashTest test in clashPlugin.TestsData.Tests)
            {
                int clashCount = 0;
                int activeCount = 0;
                int resolvedCount = 0;

                if (test.Children != null)
                {
                    foreach (var child in test.Children)
                    {
                        if (child is ClashResult result)
                        {
                            clashCount++;
                            if (result.Status == ClashResultStatus.Active || result.Status == ClashResultStatus.New)
                                activeCount++;
                            else if (result.Status == ClashResultStatus.Resolved)
                                resolvedCount++;
                        }
                        else if (child is ClashResultGroup group)
                        {
                            foreach (var gc in group.Children)
                            {
                                if (gc is ClashResult)
                                {
                                    clashCount++;
                                    var gr = (ClashResult)gc;
                                    if (gr.Status == ClashResultStatus.Active || gr.Status == ClashResultStatus.New)
                                        activeCount++;
                                    else if (gr.Status == ClashResultStatus.Resolved)
                                        resolvedCount++;
                                }
                            }
                        }
                    }
                }

                tests.Add(new JObject
                {
                    ["name"] = test.DisplayName,
                    ["status"] = test.Status.ToString(),
                    ["totalClashes"] = clashCount,
                    ["activeClashes"] = activeCount,
                    ["resolvedClashes"] = resolvedCount
                });
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["testCount"] = tests.Count,
                    ["tests"] = tests
                }
            };
        }

        public static JObject GetClashResults(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string testName = parameters["test_name"]?.ToString() ?? "";
            int maxResults = parameters["max_results"]?.Value<int>() ?? 50;

            var clashPlugin = doc.GetClash();
            if (clashPlugin == null)
                return new JObject { ["success"] = false, ["error"] = "Clash detection not available" };

            ClashTest targetTest = null;
            foreach (ClashTest test in clashPlugin.TestsData.Tests)
            {
                if (string.Equals(test.DisplayName, testName, StringComparison.OrdinalIgnoreCase))
                {
                    targetTest = test;
                    break;
                }
            }

            if (targetTest == null)
                return new JObject { ["success"] = false, ["error"] = $"Clash test '{testName}' not found" };

            var clashes = new JArray();
            int count = 0;

            if (targetTest.Children != null)
            {
                foreach (var child in targetTest.Children)
                {
                    if (count >= maxResults) break;

                    if (child is ClashResult result)
                    {
                        clashes.Add(BuildClashResultObject(result, null));
                        count++;
                    }
                    else if (child is ClashResultGroup group)
                    {
                        foreach (var gc in group.Children)
                        {
                            if (count >= maxResults) break;
                            if (gc is ClashResult groupResult)
                            {
                                clashes.Add(BuildClashResultObject(groupResult, group.DisplayName));
                                count++;
                            }
                        }
                    }
                }
            }

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["testName"] = targetTest.DisplayName,
                    ["testStatus"] = targetTest.Status.ToString(),
                    ["clashCount"] = clashes.Count,
                    ["clashes"] = clashes,
                    ["truncated"] = count >= maxResults
                }
            };
        }

        public static JObject RunClashTest(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string testName = parameters["test_name"]?.ToString() ?? "";

            var clashPlugin = doc.GetClash();
            if (clashPlugin == null)
                return new JObject { ["success"] = false, ["error"] = "Clash detection not available" };

            ClashTest targetTest = null;
            foreach (ClashTest test in clashPlugin.TestsData.Tests)
            {
                if (string.Equals(test.DisplayName, testName, StringComparison.OrdinalIgnoreCase))
                {
                    targetTest = test;
                    break;
                }
            }

            if (targetTest == null)
                return new JObject { ["success"] = false, ["error"] = $"Clash test '{testName}' not found" };

            // Re-run the test
            clashPlugin.TestsData.TestsRunTest(targetTest);

            return new JObject
            {
                ["success"] = true,
                ["data"] = new JObject
                {
                    ["message"] = $"Clash test '{testName}' executed",
                    ["status"] = targetTest.Status.ToString()
                }
            };
        }

        private static JObject BuildClashResultObject(ClashResult result, string groupName)
        {
            var obj = new JObject
            {
                ["name"] = result.DisplayName,
                ["status"] = result.Status.ToString(),
                ["distance"] = result.Distance
            };

            if (groupName != null)
                obj["group"] = groupName;

            if (result.Item1 != null)
            {
                obj["item1Path"] = ModelInfoHandler.GetModelItemPath(result.Item1);
                obj["item1Name"] = result.Item1.DisplayName ?? "";
                obj["item1Class"] = result.Item1.ClassDisplayName ?? "";
            }

            if (result.Item2 != null)
            {
                obj["item2Path"] = ModelInfoHandler.GetModelItemPath(result.Item2);
                obj["item2Name"] = result.Item2.DisplayName ?? "";
                obj["item2Class"] = result.Item2.ClassDisplayName ?? "";
            }

            // Use bounding box center of item1 as approximate clash location
            try
            {
                if (result.Item1 != null && result.Item1.BoundingBox() != null)
                {
                    var bb = result.Item1.BoundingBox();
                    obj["approximateLocation"] = new JObject
                    {
                        ["x"] = (bb.Min.X + bb.Max.X) / 2,
                        ["y"] = (bb.Min.Y + bb.Max.Y) / 2,
                        ["z"] = (bb.Min.Z + bb.Max.Z) / 2
                    };
                }
            }
            catch { /* bounding box not available */ }

            return obj;
        }
    }
}
