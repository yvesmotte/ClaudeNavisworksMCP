using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Autodesk.Navisworks.Api;
using Newtonsoft.Json.Linq;

namespace NavisworksMCPBridge.Handlers
{
    public static class ExportHandler
    {
        public static JObject ExportViewpointImage(JObject parameters)
        {
            var doc = Autodesk.Navisworks.Api.Application.ActiveDocument;
            if (doc == null)
                return new JObject { ["success"] = false, ["error"] = "No active document" };

            string filePath = parameters["file_path"]?.ToString() ?? "";
            int width = parameters["width"]?.Value<int>() ?? 1920;
            int height = parameters["height"]?.Value<int>() ?? 1080;

            if (string.IsNullOrEmpty(filePath))
                return new JObject { ["success"] = false, ["error"] = "file_path is required" };

            // Ensure directory exists
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            try
            {
                // Use Navisworks GenerateImage API
                var image = doc.GenerateImage(ImageGenerationStyle.Scene, width, height, false);
                if (image == null)
                    return new JObject { ["success"] = false, ["error"] = "Failed to generate image" };

                // Determine format from extension
                string ext = Path.GetExtension(filePath).ToLower();
                ImageFormat format;
                switch (ext)
                {
                    case ".jpg":
                    case ".jpeg":
                        format = ImageFormat.Jpeg;
                        break;
                    case ".bmp":
                        format = ImageFormat.Bmp;
                        break;
                    default:
                        format = ImageFormat.Png;
                        break;
                }

                image.Save(filePath, format);
                image.Dispose();

                return new JObject
                {
                    ["success"] = true,
                    ["data"] = new JObject
                    {
                        ["message"] = $"Image exported to {filePath}",
                        ["width"] = width,
                        ["height"] = height,
                        ["filePath"] = filePath
                    }
                };
            }
            catch (Exception ex)
            {
                return new JObject
                {
                    ["success"] = false,
                    ["error"] = $"Export failed: {ex.Message}"
                };
            }
        }
    }
}
