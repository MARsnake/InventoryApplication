using InventoryApplication.Application.DTOs.SubCategories;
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
        [FromQuery] bool? isActive = null)
    {
        var result = await _subCategoryService.GetAllAsync(categoryId, isActive);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubCategoryDto>> GetById(int id)
    {
        var subCategory = await _subCategoryService.GetByIdAsync(id);
        return subCategory is null ? NotFound() : Ok(subCategory);
    }

    [HttpPost]
    public async Task<ActionResult<SubCategoryDto>> Create([FromBody] CreateSubCategoryDto dto)
    {
        var created = await _subCategoryService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<SubCategoryDto>> Update(int id, [FromBody] UpdateSubCategoryDto dto)
    {
        dto.Id = id;
        var updated = await _subCategoryService.UpdateAsync(dto);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        await _subCategoryService.ActivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        await _subCategoryService.DeactivateAsync(id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _subCategoryService.DeleteAsync(id);
        return NoContent();
    }
}
