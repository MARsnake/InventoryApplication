namespace InventoryApplication.Application.DTOs.Sales;

public class CreateSaleDto
{
    public DateTime SaleDate { get; set; }

    public int? CustomerId { get; set; }

    public int? CompanyId { get; set; }

    public string? Description { get; set; }

    public List<CreateSaleItemDto> Items { get; set; } = [];
}
