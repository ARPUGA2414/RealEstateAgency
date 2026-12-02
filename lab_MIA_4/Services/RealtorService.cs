using AutoMapper;
using RealEstateAgency.Dtos;
using RealEstateAgency.Exceptions;
using RealEstateAgency.Models;
using RealEstateAgency.Repositories;

namespace RealEstateAgency.Services;

public class RealtorService : IRealtorService
{
    private readonly IRealtorRepository _realtors;
    private readonly IListingRepository _listings;
    private readonly IMapper _mapper;

    // Constructor Injection: залежності надає DI-контейнер
    public RealtorService(IRealtorRepository realtors, IListingRepository listings, IMapper mapper)
    {
        _realtors = realtors;
        _listings = listings;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<RealtorDto>> GetAllAsync() =>
        _mapper.Map<List<RealtorDto>>(await _realtors.GetAllAsync());

    public async Task<RealtorDto> GetByIdAsync(string id) =>
        _mapper.Map<RealtorDto>(await GetOrThrowAsync(id));

    public async Task<RealtorDto> CreateAsync(SaveRealtorDto dto)
    {
        if (await _realtors.GetByLicenseNumberAsync(dto.LicenseNumber) is not null)
            throw new ConflictException($"Рієлтор з ліцензією {dto.LicenseNumber} вже існує.");

        var realtor = _mapper.Map<Realtor>(dto);
        await _realtors.CreateAsync(realtor);
        return _mapper.Map<RealtorDto>(realtor);
    }

    public async Task<RealtorDto> UpdateAsync(string id, SaveRealtorDto dto)
    {
        var realtor = await GetOrThrowAsync(id);

        var sameLicense = await _realtors.GetByLicenseNumberAsync(dto.LicenseNumber);
        if (sameLicense is not null && sameLicense.Id != id)
            throw new ConflictException($"Ліцензія {dto.LicenseNumber} належить іншому рієлтору.");

        _mapper.Map(dto, realtor);   // копіювання полів DTO → документ без ручного коду
        await _realtors.UpdateAsync(realtor);
        return _mapper.Map<RealtorDto>(realtor);
    }

    public async Task DeleteAsync(string id)
    {
        await GetOrThrowAsync(id);

        if ((await _listings.GetByRealtorIdAsync(id)).Count > 0)
            throw new ConflictException("Неможливо видалити рієлтора, за яким закріплені об'єкти.");

        await _realtors.DeleteAsync(id);
    }

    private async Task<Realtor> GetOrThrowAsync(string id) =>
        await _realtors.GetByIdAsync(id)
        ?? throw new NotFoundException($"Рієлтора з Id={id} не знайдено.");
}
