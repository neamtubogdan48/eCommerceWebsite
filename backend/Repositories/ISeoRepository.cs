using ECommerceWebsite.DTOs;

namespace ECommerceWebsite.Repositories;

public interface ISeoRepository
{
    // Gets active products for sitemap generation
    Task<IReadOnlyList<SitemapItemDto>> GetActiveProductsForSitemapAsync();
}
