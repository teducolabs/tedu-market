namespace TeduMarket.Domain.Course;

public interface ILastApprovedVersionRepository
{
    void Add(LastApprovedVersion version);

    /// <summary>Bản đã duyệt gần nhất của khóa (đang được theo dõi để thay snapshot); <c>null</c> nếu khóa chưa từng được duyệt.</summary>
    Task<LastApprovedVersion?> FindByCourseAsync(Guid courseId, CancellationToken cancellationToken);
}
