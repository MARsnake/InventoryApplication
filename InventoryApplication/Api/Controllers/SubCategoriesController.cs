using InventoryApplication.Application.DTOs.SubCategories;
using InventoryApplication.Application.Exceptions;
using InventoryApplication.Application.Interfaces.SubCategories;
using Microsoft.AspNetCore.Mvc;

namespace InventoryApplication.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SubCategoriesController : ControllerBase
{
    private readonly ISubCategoryService _subCategoryService;

    public SubCategoriesController(ISubCategoryService subCategoryService)
    {
        _subCategoryService = subCategoryService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SubCategoryDto>>> GetAll(
        [FromQuery] int? categoryId = null,
        [FromQuery] bool? isActive = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _subCategoryService.GetAllAsync(categoryId, isActive, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubCategoryDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        var subCategory = await _subCategoryService.GetByIdAsync(id, cancellationToken);
        if (subCategory is null)
            throw new NotFoundException("زیردسته‌بندی", id);

        return Ok(subCategory);
    }

    [HttpPost]
    public async Task<ActionResult<SubCategoryDto>> Create(
        [FromBody] CreateSubCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        var created = await _subCategoryService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubCategoryDto>> Update(
        int id,
        [FromBody] UpdateSubCategoryDto dto,
        CancellationToken cancellationToken = default)
    {
        dto.Id = id;
        var updated = await _subCategoryService.UpdateAsync(dto, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _subCategoryService.ActivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _subCategoryService.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        await _subCategoryService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
