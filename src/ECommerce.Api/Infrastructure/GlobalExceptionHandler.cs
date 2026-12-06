using System.Text.Json;
using ECommerce.Api.Localization;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Infrastructure;

/// <summary>
/// Converts every unhandled exception into an RFC 7807 ProblemDetails response.
/// Lower layers only throw translation keys; this is the single place where they become texts
/// in the request's language (see <see cref="IMessageLocalizer"/>). Unexpected errors never expose internal details.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IMessageLocalizer messages,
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
                .ToDictionary(g => g.Key, g => g.Select(Translate).Distinct().ToArray())),
            RequestValidationException ex => Validation(new Dictionary<string, string[]>
            {
                [ToCamelCase(ex.PropertyName)] = [Translate(ex)]
            }),
            DomainException ex => Validation(new Dictionary<string, string[]>
            {
                // Domain guards are a safety net behind the validators; their English text goes to the log only.
                [ToCamelCase(ex.PropertyName ?? string.Empty)] = [messages["Validation.InvalidValue"]]
            }),
            NotFoundException ex => Problem(StatusCodes.Status404NotFound, "Problem.NotFound", Translate(ex)),
            ConflictException ex => Problem(StatusCodes.Status409Conflict, "Problem.Conflict", Translate(ex)),
            AuthenticationFailedException ex => Problem(StatusCodes.Status401Unauthorized, "Problem.Unauthorized", Translate(ex)),
            InvalidFileException { TooLarge: true } ex => Problem(StatusCodes.Status413PayloadTooLarge, "Problem.FileTooLarge", Translate(ex)),
            InvalidFileException ex => Problem(StatusCodes.Status415UnsupportedMediaType, "Problem.UnsupportedFile", Translate(ex)),
            BadHttpRequestException ex => Problem(ex.StatusCode, "Problem.BadRequest", messages["Problem.BadRequestDetail"]),
            _ => null
        };

        if (problem is null)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            problem = Problem(StatusCodes.Status500InternalServerError, "Problem.ServerError", messages["Problem.ServerErrorDetail"]);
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

    private string Translate(AppException ex) => messages.Get(ex.MessageKey, ex.Arguments);

    /// <summary>Validator rules use the translation key as error code; FluentValidation's own text is the fallback.</summary>
    private string Translate(ValidationFailure failure) =>
        messages.Get(failure.ErrorCode, failure.FormattedMessagePlaceholderValues!, fallback: failure.ErrorMessage);

    private ValidationProblemDetails Validation(IDictionary<string, string[]> errors) =>
        new(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = messages["Problem.Validation"],
            Detail = messages["Problem.ValidationDetail"],
        };

    private ProblemDetails Problem(int status, string titleKey, string detail) =>
        new() { Status = status, Title = messages[titleKey], Detail = detail };

    private static string ToCamelCase(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(part => JsonNamingPolicy.CamelCase.ConvertName(part)));
}
