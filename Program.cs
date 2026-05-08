using System;
using System.Net;
using System.Threading;

class Program
{
    static void Main()
    {
        try
        {
            HttpListener listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5050/");
            listener.Start();

            Console.WriteLine("Server started...");

            RequestQueue queue = new RequestQueue();
            FileCache cache = new FileCache();

            Thread cleaner = new Thread(cache.StartCleanupLoop);
            cleaner.IsBackground = true;
            cleaner.Start();

            int workerCount = 10;

            for (int i = 0; i < workerCount; i++)
            {
                Thread t = new Thread(() => Worker.Run(queue, cache));
                t.IsBackground = true;
                t.Start();
            }

            while (true)
            {
                try
                {
                    var context = listener.GetContext();

                    queue.Enqueue(new RequestItem
                    {
                        Context = context,
                        Path = context.Request.Url.AbsolutePath
                    });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[MAIN ERROR] {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[FATAL ERROR] {ex.Message}");
        }
    }
}