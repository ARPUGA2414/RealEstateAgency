namespace RealEstateAgency.Models;

/// <summary>Спільний інтерфейс документів MongoDB (рядковий ObjectId).</summary>
public interface IDocument
{
    string? Id { get; set; }
}
