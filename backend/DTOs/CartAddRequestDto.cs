using System.ComponentModel.DataAnnotations;

namespace ECommerceWebsite.DTOs;

// Cart add request
public sealed class CartAddRequestDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}
