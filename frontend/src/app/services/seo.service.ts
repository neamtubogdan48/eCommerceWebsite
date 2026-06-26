import { DOCUMENT } from '@angular/common';
import { Inject, Injectable, Renderer2, RendererFactory2 } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ProductDetail } from '../models/product-detail.model';

@Injectable({
  providedIn: 'root'
})
export class SeoService {
  private readonly siteName = 'Gain Depot';
  private readonly jsonLdScriptId = 'product-jsonld';
  private readonly renderer: Renderer2;

  constructor(
    private readonly title: Title,
    private readonly meta: Meta,
    rendererFactory: RendererFactory2,
    @Inject(DOCUMENT) private readonly document: Document
  ) {
    this.renderer = rendererFactory.createRenderer(null, null);
  }

  // Updates SEO for the product list page
  setProductListSeo(category: string): void {
    const normalizedCategory = category.trim();
    const title = normalizedCategory ? `${normalizedCategory} | ${this.siteName}` : `Shop | ${this.siteName}`;
    const description = normalizedCategory
      ? `Browse products from the ${normalizedCategory} category at ${this.siteName}.`
      : `Browse products, filter by brand and category, and add items to your cart at ${this.siteName}.`;

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
  }

  // Updates SEO and JSON-LD for a product detail page
  setProductDetailSeo(item: ProductDetail): void {
    const title = `${item.Name} | ${this.siteName}`;
    const description = this.buildDescription(item);

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.injectJsonLd(item, description);
  }

  // Resets SEO when a product cannot be found
  setProductNotFoundSeo(): void {
    const title = `Product not found | ${this.siteName}`;
    const description = 'The requested product could not be found.';

    this.title.setTitle(title);
    this.meta.updateTag({ name: 'description', content: description });
    this.meta.updateTag({ property: 'og:title', content: title });
    this.meta.updateTag({ property: 'og:description', content: description });
    this.clearProductJsonLd();
  }

  // Removes product structured data from head
  clearProductJsonLd(): void {
    const existingScript = this.document.getElementById(this.jsonLdScriptId);
    existingScript?.remove();
  }

  // Builds a product URL slug that matches the product detail route
  buildProductSlug(productId: number, productName: string): string {
    return `${productId}-${this.slugify(productName)}`;
  }

// Builds a description for the product based on its details
  private buildDescription(item: ProductDetail): string {
    const baseDescription = item.Description?.trim() || `${item.Name} is available in our store.`;
    const shortDescription = baseDescription.length > 155 ? `${baseDescription.slice(0, 152)}...` : baseDescription;

    return `${shortDescription} Brand: ${item.Brand}. Category: ${item.Category}.`;
  }

  // Injects structured data for the product into the head
  private injectJsonLd(item: ProductDetail, description: string): void {
    this.clearProductJsonLd();

    const price = this.getDiscountedPrice(item);
    const availability = item.StockQuantity > 0 ? 'https://schema.org/InStock' : 'https://schema.org/OutOfStock';

    const jsonLd = {
      '@context': 'https://schema.org',
      '@type': 'Product',
      name: item.Name,
      description,
      image: item.ImagePath,
      sku: item.SerialNumber,
      brand: {
        '@type': 'Brand',
        name: item.Brand || this.siteName
      },
      offers: {
        '@type': 'Offer',
        url: `${globalThis.location.origin}/product/${this.buildProductSlug(item.Id, item.Name)}`,
        priceCurrency: 'USD',
        price: price.toFixed(2),
        availability,
        itemCondition: 'https://schema.org/NewCondition'
      }
    };

    const script = this.renderer.createElement('script');
    this.renderer.setAttribute(script, 'type', 'application/ld+json');
    this.renderer.setAttribute(script, 'id', this.jsonLdScriptId);
    this.renderer.appendChild(script, this.renderer.createText(JSON.stringify(jsonLd)));
    this.renderer.appendChild(this.document.head, script);
  }

  private getDiscountedPrice(item: ProductDetail): number {
    return item.Price - (item.Price * item.DiscountPercentage / 100);
  }

  // Converts text into a URL-safe slug
  private slugify(value: string): string {
    return value
      .normalize('NFD')
      .replaceAll(/[\u0300-\u036f]/g, '')
      .toLowerCase()
      .replaceAll(/[^a-z0-9]+/g, '-')
      .replaceAll(/^-+|-+$/g, '');
  }
}
