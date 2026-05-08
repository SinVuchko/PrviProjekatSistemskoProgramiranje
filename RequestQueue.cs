using System;
using System.Collections.Generic;
using System.Threading;

class RequestQueue
{
    private Queue<RequestItem> queue = new Queue<RequestItem>();
    private object lockObj = new object();

    public void Enqueue(RequestItem item)
    {
        try
        {
            lock (lockObj)
            {
                queue.Enqueue(item);
                Monitor.Pulse(lockObj);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[QUEUE ENQUEUE ERROR] {ex.Message}");
        }
    }

    public RequestItem Dequeue()
    {
        try
        {
            lock (lockObj)
            {
                while (queue.Count == 0)
                {
                    Monitor.Wait(lockObj);
                }

                return queue.Dequeue();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[QUEUE DEQUEUE ERROR] {ex.Message}");
            return null;
        }
    }
}