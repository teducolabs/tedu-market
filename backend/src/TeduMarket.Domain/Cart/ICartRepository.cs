namespace TeduMarket.Domain.Cart;

public interface ICartRepository
{
    void Add(Cart cart);

    /// <summary>Tìm giỏ của Học viên kèm các khóa trong giỏ; <c>null</c> khi chưa có giỏ.</summary>
    Task<Cart?> FindByStudentAsync(Guid studentId, CancellationToken cancellationToken);
}
