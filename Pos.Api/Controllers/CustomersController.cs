using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pos.Api.DTOs.Customers;
using Pos.Api.Services;
using Pos.Api.Services.Interfaces;
using System.Security.Claims;

namespace Pos.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = "AllStaff")]
public class CustomersController(ICustomerService customerService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = true)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        return Ok(await customerService.GetAllAsync(activeOnly, role));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request)
    {
        var (customer, error) = await customerService.CreateAsync(request);
        if (customer is null) return BadRequest(new { message = error });
        return CreatedAtAction(nameof(GetAll), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerRequest request)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        // Only owners can change the confidential flag; strip it for other roles
        var effectiveRequest = role != "owner" && request.IsConfidential.HasValue
            ? request with { IsConfidential = null }
            : request;
        var (customer, error) = await customerService.UpdateAsync(id, effectiveRequest);
        if (customer is null) return BadRequest(new { message = error });
        return Ok(customer);
    }

    /// <summary>Soft-deletes the customer (is_active = false); the record is retained for history.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await customerService.DeleteAsync(id);
        if (!success) return BadRequest(new { message = error });
        return NoContent();
    }

    [HttpGet("{id:guid}/pricing")]
    [Authorize(Policy = "AllStaff")]
    public async Task<IActionResult> GetPricing(Guid id)
    {
        var result = await customerService.GetPricingAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPut("{id:guid}/pricing")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> UpdatePricing(Guid id, [FromBody] UpdateCustomerPricingRequest request)
    {
        var (success, error) = await customerService.UpdatePricingAsync(id, request);
        if (!success) return BadRequest(new { message = error });
        return Ok(new { message = "Harga khusus berhasil diperbarui." });
    }

    /// <summary>FR-CST-012 — active customers with a custom price for one product (bulk adjustment preview).</summary>
    [HttpGet("pricing")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetPricingByProduct([FromQuery(Name = "product_id")] Guid productId)
    {
        var result = await customerService.GetPricingByProductAsync(productId);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>FR-CST-012 — shift the selected customers' custom price for one product by a fixed amount.</summary>
    [HttpPost("pricing/bulk-adjust")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> BulkAdjustPricing([FromBody] BulkAdjustCustomerPricingRequest request)
    {
        var (result, error) = await customerService.BulkAdjustPricingAsync(request);
        if (result is null) return BadRequest(new { message = error });
        return Ok(result);
    }

    [HttpGet("{id:guid}/debt")]
    [Authorize(Policy = "OwnerOnly")]
    public async Task<IActionResult> GetDebt(Guid id)
    {
        var result = await customerService.GetDebtAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// FR-CON-009 — net container balance per product; shown next to the empty-container rows of the
    /// transaction overlay. All roles; a confidential customer is 404 for non-owners.
    /// </summary>
    [HttpGet("{id:guid}/container-loans")]
    public async Task<IActionResult> GetContainerLoans(Guid id)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        var result = await customerService.GetContainerLoansAsync(id, role);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{id:guid}/debt-history")]
    [Authorize(Policy = "OwnerOrKasir")]
    public async Task<IActionResult> GetDebtHistory(Guid id)
    {
        var result = await customerService.GetDebtHistoryAsync(id);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// FR-CST-011 — per-customer "Pergerakan Stok" summary for a resolved period
    /// (Harian / Mingguan / Bulanan / Tahunan / Kustom). Visible to all roles.
    /// </summary>
    [HttpGet("{id:guid}/stock-summary")]
    public async Task<IActionResult> GetStockSummary(
        Guid id,
        [FromQuery] string? period,
        [FromQuery] DateOnly? date,
        [FromQuery(Name = "start_date")] DateOnly? startDate,
        [FromQuery(Name = "end_date")] DateOnly? endDate)
    {
        var anchor = date ?? WibTimeZone.TodayWib();

        if (!StockPeriodRange.TryResolve(period, anchor, startDate, endDate,
                out var normalizedPeriod, out var rangeStart, out var rangeEnd, out var error))
            return BadRequest(new { message = error });

        var result = await customerService.GetStockSummaryAsync(id, normalizedPeriod, rangeStart, rangeEnd);
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>
    /// FR-CON-010 — "Riwayat Kontainer": the customer's container ledger for the same period selector as
    /// the stock summary. All roles; a confidential customer is 404 for non-owners.
    /// </summary>
    [HttpGet("{id:guid}/container-history")]
    public async Task<IActionResult> GetContainerHistory(
        Guid id,
        [FromQuery] string? period,
        [FromQuery] DateOnly? date,
        [FromQuery(Name = "start_date")] DateOnly? startDate,
        [FromQuery(Name = "end_date")] DateOnly? endDate)
    {
        var anchor = date ?? WibTimeZone.TodayWib();

        if (!StockPeriodRange.TryResolve(period, anchor, startDate, endDate,
                out var normalizedPeriod, out var rangeStart, out var rangeEnd, out var error))
            return BadRequest(new { message = error });

        var role = User.FindFirstValue(ClaimTypes.Role);
        var result = await customerService.GetContainerHistoryAsync(id, normalizedPeriod, rangeStart, rangeEnd, role);
        return result is null ? NotFound() : Ok(result);
    }
}
