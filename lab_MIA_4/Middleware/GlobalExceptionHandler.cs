using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RealEstateAgency.Exceptions;

namespace RealEstateAgency.Middleware;

/// <summary>
/// Єдина точка обробки виняткових ситуацій: перетворює винятки сервісів
/// у відповідні HTTP-статуси (ProblemDetails). Контролери не містять try/catch.
/// </summary>
public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case FluentValidation.ValidationException ve:
                var errors = ve.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                problem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Помилка валідації."
                };
                break;

            case NotFoundException nf:
                problem = new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = nf.Message };
                break;

            case ConflictException cf:
                problem = new ProblemDetails { Status = StatusCodes.Status409Conflict, Title = cf.Message };
                break;

            case BusinessRuleException br:
                problem = new ProblemDetails { Status = StatusCodes.Status422UnprocessableEntity, Title = br.Message };
                problem.Extensions["errors"] = br.Errors;
                break;

            case AuthenticationFailedException af:
                problem = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = af.Message };
                break;

            default:
                return false; // інші винятки → стандартна відповідь 500
        }

        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), ct);
        return true;
    }
}
