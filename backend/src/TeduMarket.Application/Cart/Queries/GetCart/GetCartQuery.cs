using Mediator;

namespace TeduMarket.Application.Cart.Queries.GetCart;

/// <summary>Giỏ hàng của chính Học viên đang đăng nhập (FR-06).</summary>
public sealed record GetCartQuery : IQuery<CartDto>;
