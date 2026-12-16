using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;
using RestoAdmin.Domain.ValueObjects;

namespace RestoAdmin.Domain.Entities;

/// <summary>
/// Restaurante cliente del SaaS. Es la raíz del aislamiento: todo dato de negocio
/// cuelga de un <c>TenantId</c>.
///
/// Ojo: Tenant NO implementa ITenantEntity a propósito. Es la entidad raíz, no
/// pertenece a sí misma, y por eso queda fuera del filtro global.
/// </summary>
public class Tenant : BaseEntity
{
    public const int MaxNameLength = 200;
    public const int MaxSlugLength = 60;

    /// <summary>Slugs que romperían el enrutamiento por subdominio o confundirían al usuario.</summary>
    private static readonly HashSet<string> ReservedSlugs = new(StringComparer.Ordinal)
    {
        "www", "api", "app", "admin", "support", "soporte", "status", "mail",
        "static", "assets", "cdn", "docs", "blog", "help", "ayuda", "test",
        "staging", "dev", "beta", "internal", "sistema", "root"
    };

    private static readonly Regex SlugPattern = new(
        "^[a-z0-9]+(?:-[a-z0-9]+)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public TenantStatus Status { get; private set; } = TenantStatus.Trial;
    public TenantPlan PlanCode { get; private set; } = TenantPlan.Basico;
    public DateTime? TrialEndsAtUtc { get; private set; }
    public DateTime? CurrentPeriodEndUtc { get; private set; }
    public string TimeZone { get; private set; } = "America/Havana";
    public string Currency { get; private set; } = "CUP";
    public WhatsAppMode WhatsAppMode { get; private set; } = WhatsAppMode.Qr;

    /// <summary>
    /// Quién cobra el envío por defecto: restaurante, mensajero o personalizado.
    /// El default es mensajero porque es el modelo más común en Cuba.
    /// </summary>
    public DeliveryFeeMode DeliveryFeeMode { get; private set; } = DeliveryFeeMode.Messenger;

    /// <summary>Instrucciones de pago que el bot da al cliente (transferencia, efectivo...).</summary>
    public string? PaymentInstructions { get; private set; }

    /// <summary>Rango de entrega prometido, en minutos (ej. 45).</summary>
    public int? DeliveryEstimateMinutes { get; private set; }

    // ── Perfil público del restaurante (opcional hasta completar onboarding) ──

    public string? Description { get; private set; }
    public string? Cuisine { get; private set; }
    public string? PriceRange { get; private set; }

    public string? AddressCity { get; private set; }
    public string? AddressMunicipality { get; private set; }
    public string? AddressStreet { get; private set; }
    public string? AddressReference { get; private set; }
    public string? AddressCountry { get; private set; }
    public string? PostalCode { get; private set; }
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }

    public string? PublicPhone { get; private set; }
    public string? WhatsApp { get; private set; }
    public string? PublicEmail { get; private set; }
    public string? Website { get; private set; }
    public string? Instagram { get; private set; }
    public string? Facebook { get; private set; }

    /// <summary>Horario semanal en JSON; null hasta que el restaurante lo configure.</summary>
    public string? OpeningHoursJson { get; private set; }

    public string? LogoUrl { get; private set; }
    public string? CoverUrl { get; private set; }

    public decimal? DeliveryFee { get; private set; }
    public decimal? MinimumOrder { get; private set; }
    public string? DeliveryZones { get; private set; }

    /// <summary>Flag de la función de reparto (Beta). Apagada por defecto.</summary>
    public bool CourierEnabled { get; private set; }

    /// <summary>
    /// Límites del plan en JSON (conversaciones/mes, usuarios, sucursales).
    /// Se guarda como texto para no migrar el esquema cada vez que cambia un límite.
    /// </summary>
    public string? LimitsJson { get; private set; }

    private Tenant() { }

    public Tenant(string name, string slug, string? timeZone = null, string? currency = null)
    {
        Name = ValidateName(name);
        Slug = NormalizeSlug(slug);

        if (!string.IsNullOrWhiteSpace(timeZone))
            TimeZone = timeZone.Trim();

        if (!string.IsNullOrWhiteSpace(currency))
            Currency = currency.Trim().ToUpperInvariant();

        Status = TenantStatus.Trial;
    }

    /// <summary>Un restaurante en Trial o Active puede operar; el resto no.</summary>
    public bool HasAccess => Status is TenantStatus.Active or TenantStatus.Trial;

    public void StartTrial(DateTime endsAtUtc)
    {
        if (endsAtUtc <= DateTime.UtcNow)
            throw new DomainValidationException(nameof(endsAtUtc), "El fin del trial debe ser futuro.");

        Status = TenantStatus.Trial;
        TrialEndsAtUtc = endsAtUtc;
        MarkAsUpdated();
    }

    public void Activate(DateTime? periodEndUtc = null)
    {
        Status = TenantStatus.Active;
        CurrentPeriodEndUtc = periodEndUtc;
        MarkAsUpdated();
    }

    public void Suspend()
    {
        Status = TenantStatus.Suspended;
        MarkAsUpdated();
    }

    public void Cancel()
    {
        Status = TenantStatus.Cancelled;
        MarkAsUpdated();
    }

    public void ChangePlan(TenantPlan plan, string? limitsJson = null)
    {
        PlanCode = plan;
        LimitsJson = limitsJson;
        MarkAsUpdated();
    }

    public void SetLimits(string? limitsJson)
    {
        LimitsJson = limitsJson;
        MarkAsUpdated();
    }

    public void SetWhatsAppMode(WhatsAppMode mode)
    {
        WhatsAppMode = mode;
        MarkAsUpdated();
    }

    public void SetDeliveryFeeMode(DeliveryFeeMode mode)
    {
        if (!Enum.IsDefined(mode))
            throw new DomainValidationException(nameof(mode), "Modo de cobro de envío inválido.");

        DeliveryFeeMode = mode;
        MarkAsUpdated();
    }

    public void UpdateCheckoutSettings(string? paymentInstructions, int? deliveryEstimateMinutes)
    {
        var instructions = string.IsNullOrWhiteSpace(paymentInstructions) ? null : paymentInstructions.Trim();
        if (instructions is { Length: > 1000 })
            throw new DomainValidationException(nameof(paymentInstructions), "Las instrucciones de pago no pueden exceder 1000 caracteres.");

        if (deliveryEstimateMinutes is < 0 or > 240)
            throw new DomainValidationException(nameof(deliveryEstimateMinutes), "El tiempo de entrega debe estar entre 0 y 240 minutos.");

        PaymentInstructions = instructions;
        DeliveryEstimateMinutes = deliveryEstimateMinutes;
        MarkAsUpdated();
    }

    /// <summary>
    /// Actualiza el perfil público. Los campos vacíos se guardan como null:
    /// el perfil puede quedar incompleto mientras el restaurante lo llena.
    /// </summary>
    public void UpdateProfile(TenantProfileData profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Description = NormalizeOptional(profile.Description, 1000, nameof(profile.Description));
        Cuisine = NormalizeOptional(profile.Cuisine, 100, nameof(profile.Cuisine));
        PriceRange = NormalizeOptional(profile.PriceRange, 20, nameof(profile.PriceRange));

        AddressCity = NormalizeOptional(profile.AddressCity, 100, nameof(profile.AddressCity));
        AddressMunicipality = NormalizeOptional(profile.AddressMunicipality, 100, nameof(profile.AddressMunicipality));
        AddressStreet = NormalizeOptional(profile.AddressStreet, 200, nameof(profile.AddressStreet));
        AddressReference = NormalizeOptional(profile.AddressReference, 500, nameof(profile.AddressReference));
        AddressCountry = NormalizeOptional(profile.AddressCountry, 100, nameof(profile.AddressCountry));
        PostalCode = NormalizeOptional(profile.PostalCode, 20, nameof(profile.PostalCode));

        if (profile.Latitude.HasValue != profile.Longitude.HasValue)
            throw new DomainValidationException("location", "Latitud y longitud deben ir juntas.");
        if (profile.Latitude is < -90 or > 90)
            throw new DomainValidationException(nameof(profile.Latitude), "La latitud debe estar entre -90 y 90.");
        if (profile.Longitude is < -180 or > 180)
            throw new DomainValidationException(nameof(profile.Longitude), "La longitud debe estar entre -180 y 180.");

        Latitude = profile.Latitude;
        Longitude = profile.Longitude;

        PublicPhone = NormalizePhone(profile.PublicPhone, nameof(profile.PublicPhone));
        WhatsApp = NormalizePhone(profile.WhatsApp, nameof(profile.WhatsApp));
        PublicEmail = NormalizeEmail(profile.PublicEmail, nameof(profile.PublicEmail));
        Website = NormalizeUrl(profile.Website, 300, nameof(profile.Website));
        Instagram = NormalizeUrl(profile.Instagram, 200, nameof(profile.Instagram));
        Facebook = NormalizeUrl(profile.Facebook, 200, nameof(profile.Facebook));

        OpeningHoursJson = NormalizeOpeningHours(profile.OpeningHoursJson);

        LogoUrl = NormalizeUrl(profile.LogoUrl, 500, nameof(profile.LogoUrl));
        CoverUrl = NormalizeUrl(profile.CoverUrl, 500, nameof(profile.CoverUrl));

        DeliveryFee = NormalizeMoney(profile.DeliveryFee, nameof(profile.DeliveryFee));
        MinimumOrder = NormalizeMoney(profile.MinimumOrder, nameof(profile.MinimumOrder));
        DeliveryZones = NormalizeDeliveryZones(profile.DeliveryZones);

        CourierEnabled = profile.CourierEnabled;
        MarkAsUpdated();
    }

    private static string? NormalizeOptional(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainValidationException(fieldName, $"No puede exceder {maxLength} caracteres.");

        return trimmed;
    }

    private static string? NormalizeEmail(string? value, string fieldName)
    {
        var normalized = NormalizeOptional(value, 200, fieldName);
        if (normalized is null) return null;

        if (!MailAddress.TryCreate(normalized, out _))
            throw new DomainValidationException(fieldName, "El email no tiene un formato válido.");

        return normalized;
    }

    private static string? NormalizePhone(string? value, string fieldName)
    {
        var normalized = NormalizeOptional(value, 30, fieldName);
        if (normalized is null) return null;

        if (!Regex.IsMatch(normalized, @"^[0-9+()\-\s]{6,30}$"))
            throw new DomainValidationException(fieldName, "El teléfono solo admite números, +, paréntesis, espacios y guiones.");

        return normalized;
    }

    private static string? NormalizeUrl(string? value, int maxLength, string fieldName)
    {
        var normalized = NormalizeOptional(value, maxLength, fieldName);
        if (normalized is null) return null;

        if (normalized.StartsWith('/')) return normalized;

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new DomainValidationException(fieldName, "Debe ser una URL http(s) o una ruta que empiece por /.");

        return normalized;
    }

    private static string? NormalizeOpeningHours(string? value)
    {
        var normalized = NormalizeOptional(value, 4000, "openingHoursJson");
        if (normalized is null) return null;

        try
        {
            using var document = JsonDocument.Parse(normalized);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new DomainValidationException("openingHoursJson", "El horario debe ser una lista de días.");
        }
        catch (JsonException)
        {
            throw new DomainValidationException("openingHoursJson", "El horario no es un JSON válido.");
        }

        return normalized;
    }

    private static decimal? NormalizeMoney(decimal? value, string fieldName)
    {
        if (value is < 0 or > 1_000_000)
            throw new DomainValidationException(fieldName, "El monto debe estar entre 0 y 1.000.000.");

        return value;
    }

    /// <summary>
    /// Zonas de entrega como JSON: [{ place, fee, etaMinutes?, minimumOrder? }].
    /// Lugar y costo son obligatorios; el resto es opcional.
    /// </summary>
    private static string? NormalizeDeliveryZones(string? value)
    {
        var normalized = NormalizeOptional(value, 4000, "deliveryZones");
        if (normalized is null) return null;

        try
        {
            using var document = JsonDocument.Parse(normalized);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
                throw new DomainValidationException("deliveryZones", "Las zonas de entrega deben ser una lista.");

            foreach (var zone in document.RootElement.EnumerateArray())
            {
                if (zone.ValueKind != JsonValueKind.Object ||
                    !zone.TryGetProperty("place", out var place) ||
                    place.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(place.GetString()) ||
                    place.GetString()!.Trim().Length > 120)
                    throw new DomainValidationException("deliveryZones", "Cada zona necesita un lugar válido.");

                if (!zone.TryGetProperty("fee", out var fee) ||
                    !fee.TryGetDecimal(out var feeValue) ||
                    feeValue is < 0 or > 1_000_000)
                    throw new DomainValidationException("deliveryZones", "Cada zona necesita un costo de envío válido.");

                if (zone.TryGetProperty("etaMinutes", out var eta) &&
                    eta.ValueKind != JsonValueKind.Null &&
                    (!eta.TryGetInt32(out var etaValue) || etaValue is < 0 or > 240))
                    throw new DomainValidationException("deliveryZones", "El tiempo de entrega debe estar entre 0 y 240 minutos.");

                if (zone.TryGetProperty("minimumOrder", out var minimum) &&
                    minimum.ValueKind != JsonValueKind.Null &&
                    (!minimum.TryGetDecimal(out var minimumValue) || minimumValue is < 0 or > 1_000_000))
                    throw new DomainValidationException("deliveryZones", "El pedido mínimo debe estar entre 0 y 1.000.000.");

                if (zone.TryGetProperty("feeOwner", out var feeOwner) && feeOwner.ValueKind != JsonValueKind.Null)
                {
                    if (feeOwner.ValueKind != JsonValueKind.String ||
                        !Enum.TryParse<DeliveryFeeOwner>(feeOwner.GetString(), true, out _))
                        throw new DomainValidationException("deliveryZones", "El dueño del envío de la zona es inválido.");
                }

                if (zone.TryGetProperty("feeCurrency", out var feeCurrency) && feeCurrency.ValueKind != JsonValueKind.Null)
                {
                    if (feeCurrency.ValueKind != JsonValueKind.String ||
                        !Enum.TryParse<Currency>(feeCurrency.GetString(), true, out _))
                        throw new DomainValidationException("deliveryZones", "La moneda del envío de la zona es inválida.");
                }
            }
        }
        catch (JsonException)
        {
            throw new DomainValidationException("deliveryZones", "Las zonas de entrega no son un JSON válido.");
        }

        return normalized;
    }

    public void Rename(string name)
    {
        Name = ValidateName(name);
        MarkAsUpdated();
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException(nameof(name), "El nombre del restaurante es requerido.");

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new DomainValidationException(nameof(name), $"El nombre no puede exceder {MaxNameLength} caracteres.");

        return trimmed;
    }

    /// <summary>
    /// Convierte "  Rei Sushi! " en "rei-sushi".
    /// El slug es parte de la URL pública (subdominio o cabecera X-Tenant-Slug),
    /// así que se normaliza en vez de rechazarse: es más amable con el usuario.
    /// </summary>
    public static string NormalizeSlug(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            throw new DomainValidationException(nameof(slug), "El slug del restaurante es requerido.");

        var normalized = slug.Trim().ToLowerInvariant();

        // Acentos → su equivalente sin acento (rei-sushi, no reï-sushi)
        normalized = normalized
            .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i')
            .Replace('ó', 'o').Replace('ú', 'u').Replace('ü', 'u')
            .Replace('ñ', 'n');

        // Todo lo que no sea letra/número pasa a guion
        normalized = Regex.Replace(normalized, "[^a-z0-9]+", "-");

        // Sin guiones repetidos ni en los extremos
        normalized = normalized.Trim('-');
        normalized = Regex.Replace(normalized, "-{2,}", "-");

        if (normalized.Length == 0)
            throw new DomainValidationException(nameof(slug), "El slug no contiene caracteres válidos.");

        if (normalized.Length > MaxSlugLength)
            throw new DomainValidationException(nameof(slug), $"El slug no puede exceder {MaxSlugLength} caracteres.");

        if (!SlugPattern.IsMatch(normalized))
            throw new DomainValidationException(nameof(slug), "El slug solo admite letras minúsculas, números y guiones.");

        if (ReservedSlugs.Contains(normalized))
            throw new DomainValidationException(nameof(slug), $"El slug '{normalized}' está reservado por el sistema.");

        return normalized;
    }
}
