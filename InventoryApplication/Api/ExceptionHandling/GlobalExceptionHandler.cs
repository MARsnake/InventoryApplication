using FluentValidation;
using InventoryApplication.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryApplication.Api.ExceptionHandling;


public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ProblemDetails problemDetails;

        switch (exception)
        {
            case ValidationException validationEx:
            {
                var errors = validationEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(e => e.ErrorMessage).ToArray());

                problemDetails = new HttpValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "خطای اعتبارسنجی ورودی",
                    Detail = "یک یا چند فیلد ورودی معتبر نیستند."
                };
                break;
            }

            case NotFoundException notFoundEx:
                problemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "یافت نشد",
                    Detail = notFoundEx.Message
                };
                break;

            case BusinessRuleException businessEx:
                problemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "نقض قانون کسب‌وکار",
                    Detail = businessEx.Message
                };
                break;

            case DbUpdateConcurrencyException:
                problemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "تداخل هم‌زمانی در موجودی انبار",
                    Detail = "موجودی انبار هم‌زمان تغییر کرده است؛ لطفاً مجدداً تلاش کنید."
                };
                break;

            default:
                _logger.LogError(exception, "خطای پیش‌بینی‌نشده در پردازش درخواست {Path}", httpContext.Request.Path);
                return false;
        }

        httpContext.Response.StatusCode = problemDetails.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }
}
