using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Cart;

internal static class CartAccess
{
    /// <summary>Id Học viên đang đăng nhập; Khách hoặc không phải Học viên thì <see cref="ForbiddenException"/> (giỏ chỉ của chính Học viên, NFR-08).</summary>
    public static Guid RequireStudentId(ICurrentUser currentUser, string action) =>
        currentUser.IsInRole(RoleNames.Student) && currentUser.UserId is { } studentId
            ? studentId
            : throw new ForbiddenException($"Chỉ Học viên đã đăng nhập mới được {action}");
}
