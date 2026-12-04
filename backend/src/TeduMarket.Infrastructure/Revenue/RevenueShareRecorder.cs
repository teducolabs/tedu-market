using Microsoft.EntityFrameworkCore;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Instructor;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Revenue;
using TeduMarket.Infrastructure.Persistence;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Infrastructure.Revenue;

internal sealed class RevenueShareRecorder(AppDbContext dbContext, IDefaultShareRateProvider defaultShareRateProvider) : IRevenueShareRecorder
{
    public async Task RecordAsync(Guid orderId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var lines = await (
            from item in dbContext.Set<OrderItem>()
            where item.OrderId == orderId
            join course in dbContext.Set<CourseAggregate>() on item.CourseId equals course.CourseId
            join profile in dbContext.Set<InstructorProfile>() on course.InstructorProfileId equals profile.InstructorProfileId
            select new
            {
                item.CourseId,
                item.FinalPrice,
                item.ShareRate,
                profile.InstructorProfileId,
                OwnShareRate = profile.InstructorShareRate,
            }).AsNoTracking().ToListAsync(cancellationToken);

        var sharedCourseIds = await dbContext.Set<RevenueShare>()
            .Where(share => share.OrderId == orderId)
            .Select(share => share.CourseId)
            .ToListAsync(cancellationToken);

        foreach (var line in lines)
        {
            // Tỷ lệ đã sao chép lần đầu thì giữ nguyên: Đơn Đã hủy rồi Đã thanh toán lại không lấy tỷ lệ mới.
            var shareRate = line.ShareRate ?? line.OwnShareRate ?? defaultShareRateProvider.DefaultShareRate;
            if (line.ShareRate is null)
            {
                await dbContext.Set<OrderItem>()
                    .Where(item => item.OrderId == orderId && item.CourseId == line.CourseId && item.ShareRate == null)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.ShareRate, shareRate), cancellationToken);
            }

            if (!sharedCourseIds.Contains(line.CourseId))
            {
                dbContext.Set<RevenueShare>().Add(
                    RevenueShare.Create(orderId, line.CourseId, line.InstructorProfileId, line.FinalPrice, shareRate, now));
            }
        }
    }
}
