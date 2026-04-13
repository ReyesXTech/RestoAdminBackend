using MediatR;
using FluentValidation;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using RestoAdmin.Domain.Entities;
using RestoAdmin.Domain.Exceptions;

namespace RestoAdmin.Application.Features.ExchangeRate;

public record UpsertTodayExchangeRateCommand(decimal UsdToCup, decimal EurToCup) : IRequest;

public class UpsertTodayExchangeRateCommandValidator : AbstractValidator<UpsertTodayExchangeRateCommand>
{
    public UpsertTodayExchangeRateCommandValidator()
    {
        RuleFor(x => x.UsdToCup).GreaterThan(0).WithMessage("La tasa USD a CUP debe ser mayor a cero.");
        RuleFor(x => x.EurToCup).GreaterThan(0).WithMessage("La tasa EUR a CUP debe ser mayor a cero.");
    }
}

public class UpsertTodayExchangeRateCommandHandler : IRequestHandler<UpsertTodayExchangeRateCommand>
{
    private readonly ICurrentExchangeRateRepository _exchangeRateRepository;
    private readonly ICurrentUserService _currentUserService;

    public UpsertTodayExchangeRateCommandHandler(
        ICurrentExchangeRateRepository exchangeRateRepository,
        ICurrentUserService currentUserService)
    {
        _exchangeRateRepository = exchangeRateRepository;
        _currentUserService = currentUserService;
    }

    public async Task Handle(UpsertTodayExchangeRateCommand request, CancellationToken cancellationToken)
    {
        // Cualquier usuario autenticado puede actualizar las tasas
        if (!_currentUserService.IsAuthenticated)
            throw new DomainException("Debe iniciar sesión para modificar las tasas de cambio.");

        var rate = CurrentExchangeRate.Create(request.UsdToCup, request.EurToCup);
        await _exchangeRateRepository.UpsertAsync(rate, cancellationToken);
    }
}