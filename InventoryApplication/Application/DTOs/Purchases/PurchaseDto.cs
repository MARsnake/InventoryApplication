using InventoryApplication.Domain.Enum;

namespace InventoryApplication.Application.DTOs.Purchases;

public class PurchaseDto
{
    public int Id { get; set; }

    public required string PurchaseNumber { get; set; }

    public DateTime PurchaseDate { get; set; }

    public PurchaseStatus Status { get; set; }

    public int SupplierId { get; set; }

    public required string SupplierName { get; set; }

    public string? Description { get; set; }

    public decimal TotalBaseAmount { get; set; }

    public decimal TotalDiscountAmount { get; set; }

    public decimal TotalNetAmount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public List<PurchaseItemDto> Items { get; set; } = [];
}
