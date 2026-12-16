using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Email;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.TenantRequests;

/// <summary>
/// Recibe la solicitud de alta desde la web pública. No crea el restaurante:
/// guarda el lead y avisa al propietario de la plataforma por correo.
/// </summary>
public record SubmitTenantRequestCommand(
    string RestaurantName,
    string ContactName,
    string Email,
    string Phone,
    string? Message
) : IRequest<Guid>;

public class SubmitTenantRequestCommandValidator : AbstractValidator<SubmitTenantRequestCommand>
{
    public SubmitTenantRequestCommandValidator()
    {
        RuleFor(x => x.RestaurantName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email)
            .NotEmpty()
            .MaximumLength(Domain.Entities.User.MaxEmailLength)
            .EmailAddress().WithMessage("El email no tiene un formato válido.");
        RuleFor(x => x.Phone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Message).MaximumLength(1000);
    }
}

public class SubmitTenantRequestCommandHandler : IRequestHandler<SubmitTenantRequestCommand, Guid>
{
    private readonly ITenantRequestRepository _requests;
    private readonly IEmailService _email;
    private readonly PlatformSettings _platform;
    private readonly FrontendSettings _frontend;
    private readonly IRequestContext _requestContext;
    private readonly ILogger<SubmitTenantRequestCommandHandler> _logger;

    public SubmitTenantRequestCommandHandler(
        ITenantRequestRepository requests,
        IEmailService email,
        PlatformSettings platform,
        FrontendSettings frontend,
        IRequestContext requestContext,
        ILogger<SubmitTenantRequestCommandHandler> logger)
    {
        _requests = requests;
        _email = email;
        _platform = platform;
        _frontend = frontend;
        _requestContext = requestContext;
        _logger = logger;
    }

    public async Task<Guid> Handle(SubmitTenantRequestCommand request, CancellationToken cancellationToken)
    {
        var entity = new TenantRequest(
            request.RestaurantName,
            request.ContactName,
            request.Email,
            request.Phone,
            request.Message);

        await _requests.CreateAsync(entity, cancellationToken);

        // Aviso al dueño. Si el correo falla, la solicitud queda guardada igual.
        if (!string.IsNullOrWhiteSpace(_platform.OwnerEmail))
        {
            try
            {
                await _email.SendAsync(
                    new EmailMessage(
                        _platform.OwnerEmail,
                        $"Nueva solicitud de alta: {entity.RestaurantName}",
                        EmailTemplates.TenantRequestReceived(
                            entity.RestaurantName,
                            entity.ContactName,
                            entity.Email,
                            entity.Phone,
                            entity.Message,
                            _requestContext.IpAddress,
                            $"{_frontend.BaseUrl.TrimEnd('/')}/solicitudes"),
                        $"Solicitud de {entity.RestaurantName} ({entity.Email}, {entity.Phone})"),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo avisar de la solicitud {RequestId}", entity.Id);
            }
        }

        return entity.Id;
    }
}
