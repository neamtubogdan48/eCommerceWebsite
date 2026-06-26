using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;
using ECommerceWebsite.Repositories;

namespace ECommerceWebsite.Services;

public sealed class SeoService : ISeoService
{
    private readonly ISeoRepository _seoRepository;

    public SeoService(ISeoRepository seoRepository)
    {
        _seoRepository = seoRepository;
    }

    public async Task<ServiceResult<IReadOnlyList<SitemapItemDto>>> GetSitemapAsync()
    {
        var items = await _seoRepository.GetActiveProductsForSitemapAsync();
        return ServiceResult<IReadOnlyList<SitemapItemDto>>.Ok(items);
    }
}
