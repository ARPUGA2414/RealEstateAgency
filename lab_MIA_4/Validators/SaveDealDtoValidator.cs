using FluentValidation;
using MongoDB.Bson;
using RealEstateAgency.Dtos;

namespace RealEstateAgency.Validators;

public class SaveDealDtoValidator : AbstractValidator<SaveDealDto>
{
    private const string ObjectIdMessage = "Значення має бути коректним ObjectId (24 шістнадцяткові символи).";

    public SaveDealDtoValidator()
    {
        RuleFor(x => x.ContractNumber)
            .NotEmpty().WithMessage("Номер договору є обов'язковим.")
            .Matches(@"^SD-\d{4}-\d{4}$").WithMessage("Номер договору має бути у форматі SD-2026-0001.");

        RuleFor(x => x.PropertyListingId)
            .Must(id => ObjectId.TryParse(id, out _)).WithMessage(ObjectIdMessage);

        RuleFor(x => x.BuyerName)
            .NotEmpty().WithMessage("ПІБ покупця є обов'язковим.")
            .Matches(@"^[\p{L}'’\-]+(\s[\p{L}'’\-]+){1,2}$")
                .WithMessage("ПІБ покупця має містити 2–3 слова (лише літери).");

        RuleFor(x => x.BuyerEmail)
            .NotEmpty().WithMessage("Email покупця є обов'язковим.")
            .Matches(@"^[^@\s]+@[^@\s]+\.[^@\s]+$").WithMessage("Некоректний email покупця.");

        RuleFor(x => x.BuyerPhone)
            .NotEmpty().WithMessage("Телефон покупця є обов'язковим.")
            .Matches(@"^\+380\d{9}$").WithMessage("Телефон має бути у форматі +380XXXXXXXXX.");

        RuleFor(x => x.FinalPrice)
            .GreaterThan(0).WithMessage("Фінальна ціна має бути більшою за 0.");

        RuleFor(x => x.SellerRealtorId)
            .Must(id => ObjectId.TryParse(id, out _)).WithMessage(ObjectIdMessage);

        RuleFor(x => x.BuyerRealtorId)
            .Must(id => ObjectId.TryParse(id, out _)).When(x => !string.IsNullOrEmpty(x.BuyerRealtorId))
            .WithMessage(ObjectIdMessage);
    }
}
