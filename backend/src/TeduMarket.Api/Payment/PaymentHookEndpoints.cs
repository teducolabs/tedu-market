using Mediator;
using Microsoft.AspNetCore.Mvc;
using TeduMarket.Api.Common;
using TeduMarket.Application.Payment.Commands.ReceivePaymentHook;

namespace TeduMarket.Api.Payment;

/// <summary>Body Hook thanh toán báo tiền về (FR-12): nội dung chuyển khoản (Mã đơn), số tiền đồng và mã giao dịch ngân hàng nếu có.</summary>
public sealed record PaymentHookRequest(string? TransferContent, decimal? Amount, string? TransactionReference);

/// <summary>Body 200 của Hook: trạng thái Đơn sau khi xử lý.</summary>
public sealed record PaymentHookResponse(string OrderStatus);

/// <summary>Body lỗi của Hook (400, 500), không dùng ProblemDetails (conventions §4).</summary>
public sealed record PaymentHookErrorResponse(string ErrorCode, string ErrorMessage);

/// <summary>Hook thanh toán <c>POST /api/v1/payments/hook</c> (T47, FR-12, NFR-07, NFR-10): xác thực bằng header <c>X-API-Token</c>, không cần đăng nhập.</summary>
public static class PaymentHookEndpoints
{
    public const string Path = "/api/v1/payments/hook";
    public const string TokenHeader = "X-API-Token";

    public static IEndpointRouteBuilder MapPaymentHookEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/payments/hook", async (
                [FromHeader(Name = TokenHeader)] string? apiToken,
                PaymentHookRequest? request,
                IMediator mediator,
                CancellationToken cancellationToken) =>
            {
                var result = await mediator.Send(
                    new ReceivePaymentHookCommand(apiToken, request?.TransferContent, request?.Amount, request?.TransactionReference),
                    cancellationToken);
                return result.ErrorCode is { } errorCode
                    ? Results.Json(new PaymentHookErrorResponse(errorCode, result.ErrorMessage!), statusCode: StatusCodes.Status400BadRequest)
                    : Results.Ok(new PaymentHookResponse(result.OrderStatus!));
            })
            .WithTags("Payment")
            .AllowAnonymous()
            .RequireRateLimiting(ApiPolicies.PaymentHookRateLimitPolicy)
            .Produces<PaymentHookResponse>()
            .Produces<PaymentHookErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<PaymentHookErrorResponse>(StatusCodes.Status500InternalServerError);

        return api;
    }
}
