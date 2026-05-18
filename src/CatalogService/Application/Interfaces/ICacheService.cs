namespace CatalogService.Application.Interfaces;

/// <summary>Abstraction over a distributed cache (Redis).</summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan ttl);
    Task RemoveAsync(string key);
    Task RemoveByPatternAsync(string pattern);
}
