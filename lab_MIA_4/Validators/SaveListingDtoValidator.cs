using FluentValidation;
using MongoDB.Bson;
using RealEstateAgency.Dtos;

namespace RealEstateAgency.Validators;

public class SaveListingDtoValidator : AbstractValidator<SaveListingDto>
{
    public SaveListingDtoValidator()
    {
        RuleFor(x => x.Address)
            .NotEmpty().WithMessage("Адреса є обов'язковою.")
            .Matches(@"^[\p{L}0-9\s.,\-/'’]{5,150}$")
                .WithMessage("Адреса має містити 5–150 символів (літери, цифри, пробіли та . , - /).")
            .Matches(@"\d").WithMessage("Адреса має містити номер будинку.");

        RuleFor(x => x.District)
            .NotEmpty().WithMessage("Район є обов'язковим.")
            .Matches(@"^[\p{L}\s\-']{2,60}$").WithMessage("Назва району може містити лише літери, пробіли та дефіс.");

        RuleFor(x => x.TotalArea)
            .InclusiveBetween(5, 100000).WithMessage("Загальна площа має бути від 5 до 100000 м².");

        RuleFor(x => x.Rooms)
            .InclusiveBetween(1, 50).WithMessage("Кількість кімнат має бути від 1 до 50.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Вартість має бути більшою за 0.");

        RuleFor(x => x.Currency).IsInEnum().WithMessage("Невідома валюта.");
        RuleFor(x => x.PropertyType).IsInEnum().WithMessage("Невідомий тип нерухомості.");

        RuleFor(x => x.RealtorId)
            .Must(id => ObjectId.TryParse(id, out _))
            .WithMessage("RealtorId має бути коректним ObjectId (24 шістнадцяткові символи).");
    }
}
