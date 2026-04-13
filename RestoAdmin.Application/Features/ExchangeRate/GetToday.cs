using MediatR;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Common.Exceptions;

namespace RestoAdmin.Application.Features.ExchangeRate;

public record GetTodayExchangeRateQuery : IRequest<ExchangeRateResponse>;

public record ExchangeRateResponse(
    decimal UsdToCup,
    decimal EurToCup,
    DateTime LastUpdatedUtc
);

public class GetTodayExchangeRateQueryHandler : IRequestHandler<GetTodayExchangeRateQuery, ExchangeRateResponse>
{
    private readonly ICurrentExchangeRateRepository _exchangeRateRepository;

    public GetTodayExchangeRateQueryHandler(ICurrentExchangeRateRepository exchangeRateRepository)
    {
        _exchangeRateRepository = exchangeRateRepository;
    }

    public async Task<ExchangeRateResponse> Handle(GetTodayExchangeRateQuery request, CancellationToken cancellationToken)
    {
        var current = await _exchangeRateRepository.GetCurrentAsync(cancellationToken);
        if (current is null)
            throw new NotFoundException("No se ha configurado la tasa de cambio actual.");

        return new ExchangeRateResponse(
            current.Rates.UsdToCup,
            current.Rates.EurToCup,
            current.Rates.LastUpdatedUtc
        );
    }
}