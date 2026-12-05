using System.Text.Json;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Infrastructure;

/// <summary>
/// Converts every unhandled exception into an RFC 7807 ProblemDetails response.
/// Expected (business) errors keep their message; unexpected errors never expose internal details.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            // The client went away; nothing useful can be sent.
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var problem = exception switch
        {
            ValidationException ex => Validation(ex.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),
            RequestValidationException ex => Validation(ex.Errors.ToDictionary(e => ToCamelCase(e.Key), e => e.Value)),
            DomainException ex => Validation(new Dictionary<string, string[]>
            {
                [ToCamelCase(ex.PropertyName ?? string.Empty)] = [ex.Message]
            }),
            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "Tapılmadı", ex.Message),
            ConflictException ex => Problem(StatusCodes.Status409Conflict, "Konflikt", ex.Message),
            AuthenticationFailedException ex => Problem(StatusCodes.Status401Unauthorized, "Giriş uğursuz oldu", ex.Message),
            InvalidFileException { TooLarge: true } ex => Problem(StatusCodes.Status413PayloadTooLarge, "Fayl çox böyükdür", ex.Message),
            InvalidFileException ex => Problem(StatusCodes.Status415UnsupportedMediaType, "Fayl tipi dəstəklənmir", ex.Message),
            BadHttpRequestException ex => Problem(ex.StatusCode, "Yanlış sorğu", "Sorğu oxuna bilmədi."),
            _ => null
        };

        if (problem is null)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "Server xətası",
                "Gözlənilməz xəta baş verdi. Zəhmət olmasa bir az sonra yenidən cəhd edin.");
        }
        else
        {
            logger.LogInformation("Request failed with {StatusCode}: {Message}", problem.Status, exception.Message);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ValidationProblemDetails Validation(IDictionary<string, string[]> errors) =>
        new(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validasiya xətası",
            Detail = "Bir və ya bir neçə sahə yanlışdır.",
        };

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };

    private static string ToCamelCase(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(part => JsonNamingPolicy.CamelCase.ConvertName(part)));
}
