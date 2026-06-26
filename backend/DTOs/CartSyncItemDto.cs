using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Cart sync item request
public sealed class CartSyncItemDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}
