using ECommerceWebsite.DTOs;
using ECommerceWebsite.Models;

namespace ECommerceWebsite.Services;

public interface ISeoService
{
    Task<ServiceResult<IReadOnlyList<SitemapItemDto>>> GetSitemapAsync();
}
