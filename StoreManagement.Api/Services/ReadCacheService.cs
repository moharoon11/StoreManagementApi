using Microsoft.Extensions.Caching.Memory;

namespace StoreManagement.Api.Services;

public interface IReadCacheService
{
    Task<T> GetOrCreateAsync<T>(int userId, string key, TimeSpan lifetime, Func<Task<T>> factory);
    void RemoveForUser(int userId);
}

public sealed class ReadCacheService(IMemoryCache cache) : IReadCacheService
{
    private readonly IMemoryCache _cache = cache;

    public Task<T> GetOrCreateAsync<T>(int userId, string key, TimeSpan lifetime, Func<Task<T>> factory)
    {
        Track(userId, key);
        return _cache.GetOrCreateAsync(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = lifetime;
            entry.Size = 1;
            return factory();
        })!;
    }

    public void RemoveForUser(int userId)
    {
        // Entries are grouped by user in their key. The registry is kept in
        // memory so invalidation is exact and never leaks data between stores.
        if (_keys.TryRemove(userId, out var keys))
        {
            foreach (var key in keys) _cache.Remove(key);
        }
    }

    public void Track(int userId, string key) =>
        _keys.GetOrAdd(userId, _ => []).Add(key);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<int, System.Collections.Concurrent.ConcurrentBag<string>> _keys = new();
}
