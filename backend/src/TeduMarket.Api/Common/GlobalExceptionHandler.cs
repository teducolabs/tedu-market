using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Domain.Common;

namespace TeduMarket.Api.Common;

/// <summary>Đổi mọi exception thành ProblemDetails (RFC 9457); lỗi không lường chỉ trả INTERNAL_ERROR, không lộ stack hay thông điệp.</summary>
public sealed partial class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var correlationId = httpContext.TraceIdentifier;
        if (httpContext.Request.Path.Equals(Payment.PaymentHookEndpoints.Path, StringComparison.OrdinalIgnoreCase))
        {
            return await WriteHookErrorAsync(httpContext, exception, correlationId, cancellationToken);
        }

        var problem = exception switch
        {
            RequestValidationException validation => Create(StatusCodes.Status400BadRequest, "Dữ liệu không hợp lệ", "INVALID_REQUEST", correlationId, validation.Errors),
            DomainException domain => Create(StatusCodes.Status400BadRequest, domain.Message, domain.ErrorCode, correlationId),
            NotFoundException notFound => Create(StatusCodes.Status404NotFound, notFound.Message, "NOT_FOUND", correlationId),
            ForbiddenException forbidden => Create(StatusCodes.Status403Forbidden, forbidden.Message, "FORBIDDEN", correlationId),
            DbUpdateConcurrencyException or DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                Create(StatusCodes.Status409Conflict, "Yêu cầu đang được xử lý hoặc dữ liệu vừa thay đổi, vui lòng thử lại", "CONFLICT", correlationId),
            _ => Create(StatusCodes.Status500InternalServerError, "Có lỗi xảy ra, vui lòng thử lại", "INTERNAL_ERROR", correlationId),
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, correlationId);
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", cancellationToken);
        return true;
    }

    // Hook thanh toán trả body { errorCode, errorMessage } thay cho ProblemDetails (conventions §4); lỗi không lường là 500 INTERNAL_ERROR.
    private async ValueTask<bool> WriteHookErrorAsync(HttpContext httpContext, Exception exception, string correlationId, CancellationToken cancellationToken)
    {
        var isBadRequest = exception is DomainException or Microsoft.AspNetCore.Http.BadHttpRequestException or System.Text.Json.JsonException;
        var status = isBadRequest ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        if (!isBadRequest)
        {
            LogUnhandled(logger, exception, correlationId);
        }

        var body = isBadRequest
            ? new Payment.PaymentHookErrorResponse("INVALID_REQUEST", "Yêu cầu không hợp lệ")
            : new Payment.PaymentHookErrorResponse("INTERNAL_ERROR", "Có lỗi xảy ra, vui lòng thử lại");
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(body, cancellationToken);
        return true;
    }

    private static ProblemDetails Create(int status, string title, string errorCode, string correlationId, IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problem = new ProblemDetails
        {
            Type = $"https://httpstatuses.io/{status}",
            Title = title,
            Status = status,
        };
        problem.Extensions["errorCode"] = errorCode;
        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        problem.Extensions["correlationId"] = correlationId;
        return problem;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Lỗi không xử lý, correlationId {CorrelationId}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string correlationId);
}
