using Borrowly.Application.Common.Exceptions;
using Borrowly.Application.Common.Interfaces;
using Borrowly.Application.DTOs.Equipment;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Borrowly.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/v1/equipment")]
public sealed class EquipmentController : ControllerBase
{
    private readonly IEquipmentService _equipmentService;

    private readonly ICurrentUserService _currentUserService;

    public EquipmentController(
        IEquipmentService equipmentService,
        ICurrentUserService currentUserService)
    {
        _equipmentService = equipmentService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [ProducesResponseType(
    typeof(EquipmentResponse),
    StatusCodes.Status201Created)]
    [ProducesResponseType(
    StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
    StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
    StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
    StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>>
    CreateEquipment(
        [FromBody] CreateEquipmentRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();

        var result = await _equipmentService
            .CreateAsync(userId, request, ct);

        return CreatedAtAction(nameof(GetEquipmentById), new { id = result.EquipmentId }, result);
    }

    [HttpGet]
    [ProducesResponseType(
    typeof(EquipmentPagedResponse),
    StatusCodes.Status200OK)]
    [ProducesResponseType(
    StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
    StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
    StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<EquipmentPagedResponse>>
    GetEquipment(
        [FromQuery] EquipmentQueryRequest request,
        CancellationToken ct)
    {
        var userId = GetRequiredUserId();

        var result = await _equipmentService
            .GetEquipmentAsync(userId, request, ct);

        return Ok(result);
    }

    [HttpGet("mine")]
    [ProducesResponseType(
        typeof(IReadOnlyList<EquipmentResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(
        StatusCodes.Status403Forbidden)]
    public async Task<
        ActionResult<IReadOnlyList<EquipmentResponse>>>
        GetMyEquipment(CancellationToken ct)
    {
        var userId = GetRequiredUserId();

        var result = await _equipmentService
            .GetMyEquipmentAsync(userId, ct);

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(EquipmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentResponse>> GetEquipmentById(int id, CancellationToken ct) =>
        Ok(await _equipmentService.GetByIdAsync(GetRequiredUserId(), id, ct));

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(EquipmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EquipmentResponse>> UpdateEquipment(
        int id, [FromBody] UpdateEquipmentRequest request, CancellationToken ct) =>
        Ok(await _equipmentService.UpdateAsync(GetRequiredUserId(), id, request, ct));

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveEquipment(int id, CancellationToken ct)
    {
        await _equipmentService.RemoveAsync(GetRequiredUserId(), id, ct);
        return NoContent();
    }

    private int GetRequiredUserId()
    {
        return _currentUserService.UserId
            ?? throw new AuthenticationFailedException(
                "User identity claim is missing.",
                "UNAUTHORIZED");
    }
}