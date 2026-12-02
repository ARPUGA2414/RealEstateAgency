using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;
using RealEstateAgency.Services;

namespace RealEstateAgency.Controllers;

/// <summary>Рівень представлення: приймає HTTP-запити та делегує роботу сервісу.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RealtorsController : ControllerBase
{
    private readonly IRealtorService _realtors;
    private readonly IListingService _listings;

    public RealtorsController(IRealtorService realtors, IListingService listings)
    {
        _realtors = realtors;
        _listings = listings;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RealtorDto>>> GetAll() =>
        Ok(await _realtors.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<ActionResult<RealtorDto>> GetById(string id) =>
        Ok(await _realtors.GetByIdAsync(id));

    /// <summary>Об'єкти, закріплені за рієлтором.</summary>
    [HttpGet("{id}/listings")]
    public async Task<ActionResult<IEnumerable<ListingDto>>> GetListings(string id) =>
        Ok(await _listings.GetByRealtorAsync(id));

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RealtorDto>> Create(SaveRealtorDto dto)
    {
        var created = await _realtors.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<RealtorDto>> Update(string id, SaveRealtorDto dto) =>
        Ok(await _realtors.UpdateAsync(id, dto));

    [HttpDelete("{id}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(string id)
    {
        await _realtors.DeleteAsync(id);
        return NoContent();
    }
}
