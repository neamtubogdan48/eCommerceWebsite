using System.Text;
using System.Xml.Linq;
using ECommerceWebsite.DTOs;
using ECommerceWebsite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceWebsite.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SeoController : ControllerBase
{
    private readonly ISeoService _seoService;

    public SeoController(ISeoService seoService)
    {
        _seoService = seoService;
    }

    // GET /api/seo/sitemap.xml
    [HttpGet("sitemap.xml")]
    [Produces("application/xml")]
    [AllowAnonymous]
    public async Task<IActionResult> GetSitemap()
    {
        var result = await _seoService.GetSitemapAsync();
        if (!result.Success)
        {
            return BadRequest(new { error = result.Error });
        }

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urlset = new XElement(ns + "urlset");

        foreach (var p in result.Data ?? Array.Empty<SitemapItemDto>())
        {
            var host = Request.Host.HasValue ? Request.Host.Value : Request.Host.ToString();
            var slug = BuildProductSlug(p.Id, p.Name);
            var loc = $"{Request.Scheme}://{host}/product/{slug}";

            var url = new XElement(ns + "url",
                new XElement(ns + "loc", loc)
            );

            urlset.Add(url);
        }

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), urlset);
        var xml = doc.ToString();

        return Content(xml, "application/xml", Encoding.UTF8);
    }

    // Generates a friendly slug from product ID and name
    private static string BuildProductSlug(int productId, string productName)
    {
        var slugified = Slugify(productName);
        return $"{productId}-{slugified}";
    }

    // Converts a string to lowercase slug format
    private static string Slugify(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // Lowercase the input
        var normalized = text.Trim().ToLowerInvariant();
        var sb = new StringBuilder();

        // Keep only safe URL characters and turn whitespace into hyphens
        foreach (var c in normalized)
        {
            if (char.IsLetterOrDigit(c) || c == '-')
            {
                sb.Append(c);
            }
            else if (char.IsWhiteSpace(c))
            {
                if (sb.Length > 0 && sb[^1] != '-')
                    sb.Append('-');
            }
        }

        // Trim trailing hyphens and collapse multiple hyphens
        var result = sb.ToString().TrimEnd('-');
        var compacted = System.Text.RegularExpressions.Regex.Replace(result, "-+", "-");
        return compacted;
    }
}
