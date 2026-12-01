using Microsoft.EntityFrameworkCore;
using TeduMarket.Domain.Cart;
using TeduMarket.Infrastructure.Persistence;
using CartAggregate = TeduMarket.Domain.Cart.Cart;

namespace TeduMarket.Infrastructure.Cart;

internal sealed class CartRepository(AppDbContext dbContext) : ICartRepository
{
    public void Add(CartAggregate cart) => dbContext.Set<CartAggregate>().Add(cart);

    public Task<CartAggregate?> FindByStudentAsync(Guid studentId, CancellationToken cancellationToken) =>
        dbContext.Set<CartAggregate>().Include(cart => cart.Items).SingleOrDefaultAsync(cart => cart.StudentId == studentId, cancellationToken);
}
