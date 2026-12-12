using InventoryApplication.Application.DTOs.Products;
using InventoryApplication.Application.Exceptions;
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
    public async Task<ActionResult<ProductDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null)
            throw new NotFoundException("محصول", id);

        return Ok(product);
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
    public async Task<ActionResult<ProductDto>> Create(
        [FromBody] CreateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _productService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProductDto>> Update(
        int id,
        [FromBody] UpdateProductDto dto,
        CancellationToken cancellationToken = default)
    {
        dto.Id = id;
        var updated = await _productService.UpdateAsync(dto, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _productService.ActivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _productService.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
