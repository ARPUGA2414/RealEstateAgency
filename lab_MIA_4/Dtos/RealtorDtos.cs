using System.ComponentModel.DataAnnotations;

namespace RealEstateAgency.Dtos;

/// <summary>Вхідна DTO рієлтора (створення та оновлення). Валідація — DataAnnotations.</summary>
public class SaveRealtorDto
{
    [Required(ErrorMessage = "ПІБ є обов'язковим.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "ПІБ має містити від 3 до 100 символів.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email є обов'язковим.")]
    [EmailAddress(ErrorMessage = "Некоректний формат email.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Телефон є обов'язковим.")]
    [RegularExpression(@"^\+380\d{9}$", ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Номер ліцензії є обов'язковим.")]
    [RegularExpression(@"^RE-\d{6}$", ErrorMessage = "Номер ліцензії має бути у форматі RE-123456.")]
    public string LicenseNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Район міста є обов'язковим.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Назва району має містити від 2 до 60 символів.")]
    public string District { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

/// <summary>Вихідна DTO рієлтора.</summary>
public class RealtorDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
