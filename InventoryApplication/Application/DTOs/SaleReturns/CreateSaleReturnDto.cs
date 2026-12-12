namespace InventoryApplication.Application.DTOs.SaleReturns;

public class CreateSaleReturnDto
{
    public int SaleId { get; set; }

    public DateTime? ReturnDate { get; set; }

    public required string Description { get; set; }

    public List<CreateSaleReturnItemDto> Items { get; set; } = [];
}
