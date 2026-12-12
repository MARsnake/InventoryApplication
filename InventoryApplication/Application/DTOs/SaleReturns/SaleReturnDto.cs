namespace InventoryApplication.Application.DTOs.SaleReturns;

public class SaleReturnDto
{
    public int Id { get; set; }

    public required string ReturnNumber { get; set; }

    public DateTime ReturnDate { get; set; }

    public int SaleId { get; set; }

    public required string SaleNumber { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public int? CompanyId { get; set; }

    public string? CompanyName { get; set; }

    public string? Description { get; set; }

    public decimal TotalRefundAmount { get; set; }

    public decimal TotalCostReturned { get; set; }

    public decimal TotalProfitReversed { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<SaleReturnItemDto> Items { get; set; } = [];
}
