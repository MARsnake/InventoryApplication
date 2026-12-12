namespace InventoryApplication.Application.DTOs.Sales;

public class SaleDto
{
    public int Id { get; set; }

    public required string SaleNumber { get; set; }

    public DateTime SaleDate { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public int? CompanyId { get; set; }

    public string? CompanyName { get; set; }

    public string? Description { get; set; }

    public decimal TotalSuggestedAmount { get; set; }

    public decimal TotalDiscountAmount { get; set; }

    public decimal TotalNetAmount { get; set; }

    public decimal TotalCostAmount { get; set; }

    public decimal TotalProfit { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<SaleItemDto> Items { get; set; } = [];
}
