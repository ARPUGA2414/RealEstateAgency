using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;
using RealEstateAgency.Services;

namespace RealEstateAgency.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DealsController : ControllerBase
{
    private readonly IDealService _deals;

    public DealsController(IDealService deals)
    {
        _deals = deals;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DealDto>>> GetAll() =>
        Ok(await _deals.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<DealDto>> GetById(string id) =>
        Ok(await _deals.GetByIdAsync(id));

    [HttpGet("by-listing/{listingId}")]
    public async Task<ActionResult<IEnumerable<DealDto>>> GetByListing(string listingId) =>
        Ok(await _deals.GetByListingAsync(listingId));

    [HttpPost]
    public async Task<ActionResult<DealDto>> Create(SaveDealDto dto)
    {
        var created = await _deals.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<DealDto>> Update(string id, SaveDealDto dto) =>
        Ok(await _deals.UpdateAsync(id, dto));

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(string id)
    {
        await _deals.DeleteAsync(id);
        return NoContent();
    }

    // ----------- Бізнес-задача 3: укладання договору й комісія -----------

    /// <summary>Закриття угоди та розрахунок комісії (лише Admin).</summary>
    [HttpPost("{id}/close")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<CloseDealResultDto>> Close(string id) =>
        Ok(await _deals.CloseAsync(id));
}
