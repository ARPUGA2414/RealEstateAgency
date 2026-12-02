using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;
using RealEstateAgency.Services;

namespace RealEstateAgency.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ListingsController : ControllerBase
{
    private readonly IListingService _listings;

    public ListingsController(IListingService listings)
    {
        _listings = listings;
    }

    // ---------------------------- CRUD ----------------------------

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListingDto>>> GetAll() =>
        Ok(await _listings.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<ListingDto>> GetById(string id) =>
        Ok(await _listings.GetByIdAsync(id));

    /// <summary>Публічний пошук (без автентифікації): лише Listed / UnderOffer.</summary>
    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<ActionResult<IEnumerable<ListingDto>>> GetPublic(
        [FromQuery] PropertyType? type, [FromQuery] decimal? maxPrice) =>
        Ok(await _listings.GetPublicAsync(type, maxPrice));

    [HttpPost]
    public async Task<ActionResult<ListingDto>> Create(SaveListingDto dto)
    {
        var created = await _listings.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ListingDto>> Update(string id, SaveListingDto dto) =>
        Ok(await _listings.UpdateAsync(id, dto));

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(string id)
    {
        await _listings.DeleteAsync(id);
        return NoContent();
    }

    // ------------------ Бізнес-задача 1: публікація ------------------

    [HttpPost("{id}/publish")]
    public async Task<ActionResult<ListingDto>> Publish(string id) =>
        Ok(await _listings.PublishAsync(id));

    // -------------- Бізнес-задача 2: перегляди та інтерес --------------

    [HttpGet("{id}/viewings")]
    public async Task<ActionResult<IEnumerable<ViewingDto>>> GetViewings(string id) =>
        Ok(await _listings.GetViewingsAsync(id));

    [HttpPost("{id}/viewings")]
    public async Task<ActionResult<ViewingDto>> ScheduleViewing(string id, ScheduleViewingDto dto)
    {
        var viewing = await _listings.ScheduleViewingAsync(id, dto);
        return Created($"/api/listings/{id}/viewings", viewing);
    }

    [HttpPost("{id}/viewings/{viewingId:int}/feedback")]
    public async Task<ActionResult<ListingDto>> RecordFeedback(string id, int viewingId, ViewingFeedbackDto dto) =>
        Ok(await _listings.RecordFeedbackAsync(id, viewingId, dto));
}
