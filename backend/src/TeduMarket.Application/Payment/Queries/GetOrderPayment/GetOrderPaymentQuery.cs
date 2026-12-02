using Mediator;

namespace TeduMarket.Application.Payment.Queries.GetOrderPayment;

public sealed record GetOrderPaymentQuery(Guid OrderId) : IQuery<OrderPaymentDto>;
