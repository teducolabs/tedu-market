using Mediator;

namespace TeduMarket.Application.Order.Queries.GetOrder;

public sealed record GetOrderQuery(Guid OrderId) : IQuery<OrderDto>;
