using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Interfaces.Products;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> Search(
        [FromQuery] string? searchTerm = null,
        [FromQuery] int? categoryId = null,
        [FromQuery] int? subCategoryId = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.SearchAsync(
            searchTerm,
            categoryId,
            subCategoryId,
            isActive,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpGet("{id:int}/price-history")]
    public async Task<ActionResult<List<ProductPriceHistoryDto>>> GetPriceHistory(
        int id,
        CancellationToken cancellationToken = default)
    {
        var history = await _productService.GetPriceHistoryAsync(id, cancellationToken);
        return Ok(history);
    }

    [HttpGet("units")]
    public ActionResult<List<UnitOptionDto>> GetUnits()
    {
        return Ok(_productService.GetUnitOptions());
    }

    [HttpGet("similar")]
    public async Task<ActionResult<List<SimilarProductSuggestionDto>>> SearchSimilar(
        [FromQuery] int subCategoryId,
        [FromQuery] string? term,
        [FromQuery] int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        var suggestions = await _productService.SearchSimilarProductsAsync(
            subCategoryId,
            term,
            maxResults,
            cancellationToken);

        return Ok(suggestions);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        var created = await _productService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] UpdateProductDto dto)
    {
        dto.Id = id;
        var updated = await _productService.UpdateAsync(dto);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/sale-price")]
    public async Task<ActionResult<ProductDto>> UpdateSalePrice(int id, [FromBody] UpdateProductSalePriceDto dto)
    {
        dto.ProductId = id;
        var updated = await _productService.UpdateSalePriceAsync(dto);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        await _productService.ActivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _productService.DeactivateAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _productService.DeleteAsync(id);
        return NoContent();
    }
}
