using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pos.Api.DTOs.Expenses;
using Pos.Api.Services.Interfaces;

namespace Pos.Api.Controllers;

/// <summary>
/// Operational expenses. The owner manages every expense from Arus Kas (FR-CSH-006); a kurir/kasir manages
/// only their own from the Tutup Kas page (FR-STL-014). Scoping is enforced in <see cref="IExpenseService"/>.
/// </summary>
[ApiController]
[Route("api/expenses")]
[Authorize(Policy = "AllStaff")]
public class ExpensesController(IExpenseService expenseService) : ControllerBase
{
    /// <summary>Lists operational expenses for a business date (defaults to today WIB).</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateOnly? date,
        [FromQuery(Name = "user_id")] Guid? userId) =>
        Ok(await expenseService.GetAllAsync(date, GetUserId(), GetRole(), userId));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateExpenseRequest request)
    {
        var (expense, error) = await expenseService.CreateAsync(request, GetUserId(), GetRole());
        if (expense is null) return BadRequest(new { message = error });
        return Ok(expense);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateExpenseRequest request)
    {
        var (expense, notFound, error) = await expenseService.UpdateAsync(id, request, GetUserId(), GetRole());
        if (expense is null) return notFound ? NotFound(new { message = error }) : BadRequest(new { message = error });
        return Ok(expense);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, notFound, error) = await expenseService.DeleteAsync(id, GetUserId(), GetRole());
        if (!success) return notFound ? NotFound(new { message = error }) : BadRequest(new { message = error });
        return NoContent();
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string GetRole() =>
        User.FindFirstValue(ClaimTypes.Role) ?? "kasir";
}
