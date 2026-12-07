using System.Text.RegularExpressions;
using RestoAdmin.Domain.Enums;
using RestoAdmin.Domain.Exceptions;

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

    /// <summary>Instrucciones de pago que el bot da al cliente (transferencia, efectivo...).</summary>
    public string? PaymentInstructions { get; private set; }

    /// <summary>Rango de entrega prometido, en minutos (ej. 45).</summary>
    public int? DeliveryEstimateMinutes { get; private set; }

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
