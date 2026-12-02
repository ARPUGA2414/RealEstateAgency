using AutoMapper;
using RealEstateAgency.Dtos;
using RealEstateAgency.Models;

namespace RealEstateAgency.Mapping;

/// <summary>Профіль AutoMapper: мапінг між документами MongoDB та DTO.</summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Realtor
        CreateMap<Realtor, RealtorDto>();
        CreateMap<SaveRealtorDto, Realtor>()
            .ForMember(d => d.Id, o => o.Ignore());

        // PropertyListing (+ вкладені перегляди)
        CreateMap<Viewing, ViewingDto>();
        CreateMap<PropertyListing, ListingDto>();
        CreateMap<PropertyListing, SaveListingDto>();
        CreateMap<SaveListingDto, PropertyListing>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.ReservedUntil, o => o.Ignore())
            .ForMember(d => d.Viewings, o => o.Ignore());

        // SalesDeal
        CreateMap<SalesDeal, DealDto>();
        CreateMap<SaveDealDto, SalesDeal>()
            .ForMember(d => d.Id, o => o.Ignore())
            .ForMember(d => d.Status, o => o.Ignore())
            .ForMember(d => d.CommissionRate, o => o.Ignore())
            .ForMember(d => d.AgencyCommission, o => o.Ignore())
            .ForMember(d => d.SellerRealtorShare, o => o.Ignore())
            .ForMember(d => d.BuyerRealtorShare, o => o.Ignore())
            .ForMember(d => d.ClosedAt, o => o.Ignore());
    }
}
