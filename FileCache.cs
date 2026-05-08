using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

class CacheEntry
{
    public string Value;
    public DateTime ExpireAt;
    public bool IsLoading;
}

class FileCache
{
    private Dictionary<string, CacheEntry> cache =
        new Dictionary<string, CacheEntry>();

    private object lockObj = new object();

    private TimeSpan ttl = TimeSpan.FromSeconds(30);

    public string Get(string key, Func<string> factory)
    {
        try
        {
            lock (lockObj)
            {
                if (cache.ContainsKey(key))
                {
                    CacheEntry entry = cache[key];

                    while (entry.IsLoading)
                    {
                        Monitor.Wait(lockObj);
                    }

                    if (entry.ExpireAt > DateTime.Now)
                    {
                        Console.WriteLine($"[CACHE HIT] {key}");
                        return entry.Value;
                    }
                }

                cache[key] = new CacheEntry
                {
                    IsLoading = true
                };
            }

            Console.WriteLine($"[CACHE MISS] {key}");

            string result = factory();

            lock (lockObj)
            {
                cache[key].Value = result;
                cache[key].ExpireAt = DateTime.Now.Add(ttl);
                cache[key].IsLoading = false;

                Monitor.PulseAll(lockObj);
            }

            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CACHE ERROR] {ex.Message}");
            return "Cache error";
        }
    }

    public void StartCleanupLoop()
    {
        while (true)
        {
            try
            {
                lock (lockObj)
                {
                    //linq
                    var expiredKeys = cache
                        .Where(x => x.Value.ExpireAt <= DateTime.Now && !x.Value.IsLoading)
                        .Select(x => x.Key)
                        .ToList();

                    foreach (var key in expiredKeys)
                    {
                        cache.Remove(key);
                        Console.WriteLine($"[CACHE REMOVED] {key}");
                    }
                }

                Thread.Sleep(5000);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CACHE CLEANER ERROR] {ex.Message}");
            }
        }
    }
}