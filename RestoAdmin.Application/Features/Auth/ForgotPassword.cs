using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Application.Common.Email;
using RestoAdmin.Application.Common.Models;
using RestoAdmin.Application.Common.Security;
using RestoAdmin.Domain.Entities;

namespace RestoAdmin.Application.Features.Auth;

/// <summary>
/// Solicita un enlace de recuperación. Siempre responde igual, exista o no el
/// email: es el comportamiento correcto para no revelar qué clientes tienes.
/// </summary>
public record ForgotPasswordCommand(string Email) : IRequest, ISensitiveRequest;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(Domain.Entities.User.MaxEmailLength);
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand>
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    private readonly IUserRepository _userRepository;
    private readonly IPasswordResetTokenRepository _tokenRepository;
    private readonly IEmailService _emailService;
    private readonly FrontendSettings _frontend;
    private readonly ILogger<ForgotPasswordCommandHandler> _logger;

    public ForgotPasswordCommandHandler(
        IUserRepository userRepository,
        IPasswordResetTokenRepository tokenRepository,
        IEmailService emailService,
        FrontendSettings frontend,
        ILogger<ForgotPasswordCommandHandler> logger)
    {
        _userRepository = userRepository;
        _tokenRepository = tokenRepository;
        _emailService = emailService;
        _frontend = frontend;
        _logger = logger;
    }

    public async Task Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        Domain.Entities.User? user;
        try
        {
            user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        }
        catch (Domain.Exceptions.DomainValidationException)
        {
            // Email con formato inválido: misma respuesta silenciosa que si no existiera.
            return;
        }

        if (user is null || !user.IsActive || string.IsNullOrEmpty(user.Email))
            return;

        // Un token nuevo invalida los anteriores: si pides el correo dos veces,
        // solo el último enlace funciona.
        await _tokenRepository.InvalidateActiveForUserAsync(user.Id, cancellationToken);

        var rawToken = PasswordToken.Create();
        var token = new PasswordResetToken(user.Id, PasswordToken.Hash(rawToken), DateTime.UtcNow.Add(TokenLifetime));
        await _tokenRepository.CreateAsync(token, cancellationToken);

        var link = $"{_frontend.BaseUrl.TrimEnd('/')}/reset-password?token={rawToken}";

        try
        {
            await _emailService.SendAsync(
                new EmailMessage(
                    user.Email,
                    "Restablece tu contraseña de RestoAdmin",
                    EmailTemplates.PasswordReset(user.FullName, link),
                    $"Restablece tu contraseña: {link}"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            // No propagamos: un fallo de envío no debe revelar si el email existe
            // (500 sí/400 no sería un oráculo perfecto para enumerar clientes).
            _logger.LogError(ex, "No se pudo enviar el correo de recuperación a {Email}", user.Email);
        }
    }
}
