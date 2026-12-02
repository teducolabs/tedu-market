using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Notification;
using TeduMarket.Application.Order;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Enrollment;

namespace TeduMarket.Application.Tests.Enrollment;

[Trait("Category", "Unit")]
public sealed class GrantEnrollmentsOutboxHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 2, 8, 0, 0, TimeSpan.Zero);
    private static readonly Uri _myCoursesUrl = new("https://hoc.example.test/my-courses");

    private readonly Guid _orderId = Guid.NewGuid();
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly Guid _courseA = Guid.NewGuid();
    private readonly Guid _courseB = Guid.NewGuid();
    private readonly Store _store = new();
    private readonly FakeEmailSender _sender = new();
    private readonly FakeOrderCompletionReader _orders = new()
    {
        Order = new OrderCompletionDto("ABCDE23456", "hoc.vien@example.test", ["Khóa A", "Khóa B"], 1_500_000, "Paid"),
    };

    [Fact]
    public async Task Handle_OrderWithTwoCourses_CreatesOneEnrollmentPerCourseAsync()
    {
        // Arrange
        var handler = CreateHandler();

        // Act
        await handler.HandleAsync(CreateMessage(_courseA, _courseB), CancellationToken.None);

        // Assert
        Assert.Equal(new[] { _courseA, _courseB }.Order(), _store.Enrollments.Select(e => e.CourseId).Order());
        Assert.All(_store.Enrollments, e =>
        {
            Assert.Equal(_studentId, e.StudentId);
            Assert.Equal(_now, e.EnrolledAt);
        });
    }

    [Fact]
    public async Task Handle_SameMessageTwice_DoesNotCreateDuplicateEnrollmentAsync()
    {
        // Arrange
        var handler = CreateHandler();
        var message = CreateMessage(_courseA, _courseB);

        // Act
        await handler.HandleAsync(message, CancellationToken.None);
        await handler.HandleAsync(message, CancellationToken.None);

        // Assert
        Assert.Equal(2, _store.Enrollments.Count);
    }

    [Fact]
    public async Task Handle_StudentAlreadyEnrolledInOneCourse_CreatesOnlyTheMissingOneAsync()
    {
        // Arrange
        _store.Enrollments.Add(Domain.Enrollment.Enrollment.Create(_studentId, _courseA, _now.AddDays(-1)));
        var handler = CreateHandler();

        // Act
        await handler.HandleAsync(CreateMessage(_courseA, _courseB), CancellationToken.None);

        // Assert
        Assert.Equal(2, _store.Enrollments.Count);
        Assert.Equal(_now.AddDays(-1), _store.Enrollments.Single(e => e.CourseId == _courseA).EnrolledAt);
    }

    [Fact]
    public async Task Handle_ValidMessage_SendsEmailWithOrderCodeCoursesTotalAndMyCoursesLinkAsync()
    {
        // Arrange
        var handler = CreateHandler();
        var message = CreateMessage(_courseA, _courseB);

        // Act
        await handler.HandleAsync(message, CancellationToken.None);

        // Assert
        var sent = Assert.Single(_sender.Sent);
        Assert.Equal("hoc.vien@example.test", sent.Message.To);
        Assert.Equal(message.OutboxMessageId.ToString(), sent.IdempotencyKey);
        Assert.Contains("ABCDE23456", sent.Message.Subject, StringComparison.Ordinal);
        Assert.Contains("ABCDE23456", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("<li>Khóa A</li>", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("<li>Khóa B</li>", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("1.500.000", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("href=\"https://hoc.example.test/my-courses\"", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("- Khóa A", sent.Message.TextBody, StringComparison.Ordinal);
        Assert.Contains("https://hoc.example.test/my-courses", sent.Message.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_CourseTitleContainsHtml_EncodesItInHtmlBodyAsync()
    {
        // Arrange
        _orders.Order = _orders.Order! with { CourseTitles = ["<script>x</script>"] };
        var handler = CreateHandler();

        // Act
        await handler.HandleAsync(CreateMessage(_courseA), CancellationToken.None);

        // Assert
        var sent = Assert.Single(_sender.Sent);
        Assert.DoesNotContain("<script>", sent.Message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;", sent.Message.HtmlBody, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_EmailFails_KeepsEnrollmentsAndPropagatesExceptionAsync()
    {
        // Arrange
        _sender.Failure = new InvalidOperationException("Resend lỗi");
        var handler = CreateHandler();

        // Act
        var act = async () => await handler.HandleAsync(CreateMessage(_courseA, _courseB), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Equal(2, _store.Enrollments.Count);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task Handle_OrderNotFound_ThrowsWithoutCreatingEnrollmentsAsync()
    {
        // Arrange
        _orders.Order = null;
        var handler = CreateHandler();

        // Act
        var act = async () => await handler.HandleAsync(CreateMessage(_courseA), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Empty(_store.Enrollments);
        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData("Cancelled")]
    [InlineData("OnHold")]
    public async Task Handle_OrderNoLongerPaid_CreatesNoEnrollmentAndSendsNoEmailAsync(string status)
    {
        // Arrange
        _orders.Order = _orders.Order! with { Status = status };
        var handler = CreateHandler();

        // Act
        await handler.HandleAsync(CreateMessage(_courseA, _courseB), CancellationToken.None);

        // Assert
        Assert.Empty(_store.Enrollments);
        Assert.Empty(_sender.Sent);
    }

    private GrantEnrollmentsOutboxHandler CreateHandler()
    {
        return new GrantEnrollmentsOutboxHandler(
            _store, _store, _store, _orders, _sender, new FakeLinks(), new FakeTimeProvider(_now));
    }

    private TeduMarket.Domain.Outbox.OutboxMessage CreateMessage(params Guid[] courseIds) =>
        OrderPaidPayload.CreateOutboxMessage(_orderId, _studentId, courseIds, _now);

    private sealed class Store : IEnrollmentReader, IEnrollmentRepository, IUnitOfWork
    {
        public List<Domain.Enrollment.Enrollment> Enrollments { get; } = [];

        public int SaveCount { get; private set; }

        public void Add(Domain.Enrollment.Enrollment enrollment) => Enrollments.Add(enrollment);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            SaveCount++;
            return Task.FromResult(0);
        }

        public Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
            Task.FromResult(Enrollments.Any(e => e.StudentId == studentId && e.CourseId == courseId));

        public Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
            Task.FromResult(Enrollments.Any(e => e.CourseId == courseId));

        public Task<IReadOnlyList<MyCourseDto>> ListMyCoursesAsync(Guid studentId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MyCourseDto>>([]);
    }

    private sealed class FakeOrderCompletionReader : IOrderCompletionReader
    {
        public OrderCompletionDto? Order { get; set; }

        public Task<OrderCompletionDto?> FindAsync(Guid orderId, CancellationToken cancellationToken) => Task.FromResult(Order);
    }

    private sealed class FakeLinks : IStudentWebLinks
    {
        public Uri CourseListUrl => new("https://hoc.example.test/courses");

        public Uri MyCoursesUrl => _myCoursesUrl;
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<(EmailMessage Message, string IdempotencyKey)> Sent { get; } = [];

        public Exception? Failure { get; set; }

        public Task SendAsync(EmailMessage message, string idempotencyKey, CancellationToken cancellationToken)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Sent.Add((message, idempotencyKey));
            return Task.CompletedTask;
        }
    }
}
