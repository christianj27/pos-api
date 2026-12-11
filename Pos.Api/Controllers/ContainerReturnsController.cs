using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pos.Api.DTOs.ContainerReturns;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Controllers;

/// <summary>
/// FR-CON-008 — empty containers returned without a sale. Kept apart from <see cref="ContainerLoansController"/>
/// because that controller is owner-only at class level, and ASP.NET requires every stacked policy to pass.
/// Cancelling a return reuses the owner-only <c>POST /api/stock/movements/{id}/reverse</c>.
/// </summary>
[ApiController]
[Route("api/container-returns")]
[Authorize(Policy = "AllStaff")]
public class ContainerReturnsController(IContainerLoanService containerLoanService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] DateOnly? date) =>
        Ok(await containerLoanService.GetReturnsAsync(GetUserId(), GetRole(), date));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContainerReturnRequest request)
    {
        var (containerReturn, error) = await containerLoanService.CreateReturnAsync(request, GetUserId(), GetRole());
        if (containerReturn is null) return BadRequest(new { message = error });
        return StatusCode(StatusCodes.Status201Created, containerReturn);
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string GetRole() =>
        User.FindFirstValue(ClaimTypes.Role) ?? "kasir";
}
