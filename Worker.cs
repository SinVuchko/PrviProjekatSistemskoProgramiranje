using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

class Worker
{

    public static void Run(RequestQueue queue, FileCache cache)
    {

        while (true)
        {
            RequestItem req = null;

            try
            {
                req = queue.Dequeue();

                if (req == null)
                    continue;

                string path = req.Path.Trim('/');

                if (!string.IsNullOrEmpty(path) && Path.HasExtension(path))
                {
                    HandleFileDownload(req.Context, path,cache);
                }
                else
                {
                    string response = cache.Get(path, () => BuildHtml(path));

                    byte[] buffer = Encoding.UTF8.GetBytes(response);

                    req.Context.Response.ContentType = "text/html; charset=utf-8";
                    req.Context.Response.ContentLength64 = buffer.Length;

                    req.Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WORKER ERROR] {ex.Message}");

                    if (req != null)
                        req.Context.Response.StatusCode = 500;
            }
            finally
            {
                    if (req != null)
                        req.Context.Response.Close();
            }
        }
    }

    private static void HandleFileDownload(HttpListenerContext context, string fileName, FileCache cache)
    {
        try
        {
            if (fileName.Contains(".."))
            {
                context.Response.StatusCode = 400;
                return;
            }

            string base64 = cache.Get(
                fileName,
                () => LoadFileAsBase64(fileName)
            );

            if (string.IsNullOrEmpty(base64))
            {
                context.Response.StatusCode = 404;
                return;
            }

            byte[] fileBytes = Convert.FromBase64String(base64);

            context.Response.ContentType = "application/octet-stream";
            context.Response.ContentLength64 = fileBytes.Length;

            context.Response.AddHeader(
                "Content-Disposition",
                $"attachment; filename=\"{fileName}\""
            );

            context.Response.OutputStream.Write(fileBytes, 0, fileBytes.Length);

            Console.WriteLine($"[DOWNLOAD CACHE] {fileName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DOWNLOAD ERROR] {ex.Message}");
            context.Response.StatusCode = 500;
        }
    }

    private static string LoadFileAsBase64(string fileName)
    {
        try
        {
            string root = Directory.GetCurrentDirectory();
            string fullPath = Path.Combine(root, fileName);

            if (!File.Exists(fullPath))
                return null;

            byte[] data = File.ReadAllBytes(fullPath);
            return Convert.ToBase64String(data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[LOAD FILE ERROR] {ex.Message}");
            return null;
        }
    }

    private static string BuildHtml(string search)
    {
        try
        {
            string root = Directory.GetCurrentDirectory();

            var files = Directory.GetFiles(root)
                .Where(f => Path.GetFileName(f)
                .Contains(search ?? "", StringComparison.OrdinalIgnoreCase));

            StringBuilder html = new StringBuilder();

            html.Append("<html><body><ul>");

            foreach (var f in files)
            {
                string name = Path.GetFileName(f);
                html.Append($"<li><a href=\"/{name}\">{name}</a></li>");
            }

            html.Append("</ul></body></html>");

            return html.ToString();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[HTML BUILD ERROR] {ex.Message}");
            return "<html><body>Error</body></html>";
        }
    }
}