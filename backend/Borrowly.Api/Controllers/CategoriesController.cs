using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/v1/categories")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetCategories(CancellationToken ct) =>
        Ok(await categoryService.GetAllAsync(ct));
}
