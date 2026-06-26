namespace ECommerceWebsite.Models;

// Generic wrapper for paged query results
public sealed class PagedResult<T>
{
    public IEnumerable<T> Items { get; init; } = Array.Empty<T>();
    public int TotalCount { get; init; }
}