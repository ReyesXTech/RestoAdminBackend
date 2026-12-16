using RestoAdmin.Domain.Common;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Domain.Entities;

public class Product : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string? ImageUrl { get; private set; }
    public string DetailedDescription { get; private set; } // Ingredientes y preparación
    public Money Price { get; private set; }
    public ProductCategory Category { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Etiquetas libres: "picante, vegano, nuevo".</summary>
    public string? Tags { get; private set; }

    /// <summary>Alérgenos declarados: "gluten, lactosa, frutos secos".</summary>
    public string? Allergens { get; private set; }

    private Product() { }

    public Product(string name, string description, string detailedDescription, Money price, ProductCategory category)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        DetailedDescription = detailedDescription ?? throw new ArgumentNullException(nameof(detailedDescription));
        Price = price ?? throw new ArgumentNullException(nameof(price));
        Category = category;
        IsActive = true;

        ValidateBusinessRules();
    }

    public void UpdateDetails(string name, string description, string detailedDescription, Money price, ProductCategory category)
    {
        Name = name;
        Description = description;
        DetailedDescription = detailedDescription;
        Price = price;
        Category = category;
        ValidateBusinessRules();
        MarkAsUpdated();
    }

    public void UpdateImage(string? imageUrl)
    {
        ImageUrl = imageUrl;
        MarkAsUpdated();
    }

    public void UpdateTags(string? tags, string? allergens)
    {
        var newTags = string.IsNullOrWhiteSpace(tags) ? null : tags.Trim();
        var newAllergens = string.IsNullOrWhiteSpace(allergens) ? null : allergens.Trim();

        if (newTags is { Length: > 200 })
            throw new DomainValidationException(nameof(tags), "Las etiquetas no pueden exceder 200 caracteres.");
        if (newAllergens is { Length: > 300 })
            throw new DomainValidationException(nameof(allergens), "Los alérgenos no pueden exceder 300 caracteres.");

        Tags = newTags;
        Allergens = newAllergens;
        MarkAsUpdated();
    }

    public void Enable()
    {
        IsActive = true;
        MarkAsUpdated();
    }

    public void Disable()
    {
        IsActive = false;
        MarkAsUpdated();
    }

    private void ValidateBusinessRules()
    {
        if (string.IsNullOrWhiteSpace(Name.Trim())) throw new DomainValidationException(nameof(Name), "El nombre del producto es obligatorio.");
      //  if (string.IsNullOrWhiteSpace(DetailedDescription.Trim())) throw new DomainValidationException(nameof(DetailedDescription), "La descripción detallada es obligatoria.");
    }
}