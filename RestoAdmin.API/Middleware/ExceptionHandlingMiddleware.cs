using System.Net;
using System.Text.Json;
using RestoAdmin.Application.Common.Exceptions;
using DomainException = RestoAdmin.Domain.Exceptions.DomainException;
using DomainValidationException = RestoAdmin.Domain.Exceptions.DomainValidationException;

namespace RestoAdmin.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "Ocurrió una excepción no controlada.");

        var response = context.Response;
        response.ContentType = "application/json";

        var statusCode = exception switch
        {
            FluentValidation.ValidationException => HttpStatusCode.BadRequest,
            DomainValidationException => HttpStatusCode.BadRequest,
            NotFoundException => HttpStatusCode.NotFound,
            UnauthorizedAccessException => HttpStatusCode.Unauthorized,
            ForbiddenException => HttpStatusCode.Forbidden,
            DomainException => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.InternalServerError
        };

        response.StatusCode = (int)statusCode;

        object errorResponse;

        if (exception is FluentValidation.ValidationException fluentEx)
        {
            var errors = fluentEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );

            errorResponse = new
            {
                status = (int)statusCode,
                title = "Validation Failed",
                errors
            };
        }
        else if (exception is DomainValidationException domainValEx)
        {
            // Construir respuesta estructurada con el nombre de la propiedad
            var errors = new Dictionary<string, string[]>
        {
            { domainValEx.PropertyName, new[] { domainValEx.Message } }
        };

            errorResponse = new
            {
                status = (int)statusCode,
                title = "Domain Validation Failed",
                errors
            };
        }
        else
        {
            errorResponse = new
            {
                status = (int)statusCode,
                title = statusCode.ToString(),
                detail = exception.Message
            };
        }

        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await response.WriteAsync(JsonSerializer.Serialize(errorResponse, jsonOptions));
    }

}