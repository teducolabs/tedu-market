using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Npgsql;
using TeduMarket.Application.Cart;
using TeduMarket.Application.Common.Outbox;
using TeduMarket.Application.Coupon;
using TeduMarket.Application.Course;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Identity.Queries.ListUsers;
using TeduMarket.Application.Instructor;
using TeduMarket.Application.Notification;
using TeduMarket.Application.Order;
using TeduMarket.Application.Payment;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Sample.Queries.GetSampleNotes;
using TeduMarket.Application.Video;
using TeduMarket.Domain.Cart;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Coupon;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Enrollment;
using TeduMarket.Domain.Instructor;
using TeduMarket.Domain.Order;
using TeduMarket.Domain.Outbox;
using TeduMarket.Domain.Sample;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Cart;
using TeduMarket.Infrastructure.Coupon;
using TeduMarket.Infrastructure.Course;
using TeduMarket.Infrastructure.Enrollment;
using TeduMarket.Infrastructure.Health;
using TeduMarket.Infrastructure.Identity;
using TeduMarket.Infrastructure.Instructor;
using TeduMarket.Infrastructure.Notification;
using TeduMarket.Infrastructure.Order;
using TeduMarket.Infrastructure.Outbox;
using TeduMarket.Infrastructure.Payment;
using TeduMarket.Infrastructure.Persistence;
using TeduMarket.Infrastructure.Revenue;
using TeduMarket.Infrastructure.Sample;
using TeduMarket.Infrastructure.Video;

namespace TeduMarket.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Tag của health check được <c>/health/ready</c> chạy.</summary>
    public const string ReadyTag = "ready";

    /// <summary>Đăng ký PostgreSQL: một NpgsqlDataSource dùng chung cho EF Core (ghi) và Dapper (đọc). Chuỗi kết nối đọc lúc dùng lần đầu.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => new NpgsqlDataSourceBuilder(
            configuration.GetConnectionString("Default")
                ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:Default")).Build());
        services.AddDbContext<AppDbContext>((provider, options) =>
            {
                options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>(), npgsql => npgsql.MigrationsHistoryTable("migrations_history"));
                options.UseOpenIddict<Guid>();
            });
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.AddSingleton<OutboxProcessor>();
        services.AddHostedService<OutboxBackgroundService>();
        services.Configure<ResendOptions>(configuration.GetSection(ResendOptions.SectionName));
        services.Configure<NotificationOptions>(configuration.GetSection(NotificationOptions.SectionName));
        services.AddHttpClient(ResendEmailSender.HttpClientName, (provider, client) =>
        {
            client.BaseAddress = provider.GetRequiredService<IOptions<ResendOptions>>().Value.BaseUrl;
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddScoped<IEmailSender, ResendEmailSender>();
        services.AddSingleton<IStudentWebLinks, StudentWebLinks>();
        services.AddScoped<IOutboxMessageHandler, SendWelcomeEmailOutboxHandler>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        services.AddScoped<IUserReader, UserDapperReader>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICategoryReader, CategoryDapperReader>();
        services.AddScoped<IPublishedCourseReader, PublishedCourseDapperReader>();
        services.AddScoped<IManagedCourseReader, ManagedCourseDapperReader>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IInstructorCourseGate, InstructorCourseGate>();
        services.AddScoped<ILessonRepository, LessonRepository>();
        services.AddScoped<ILessonReader, LessonDapperReader>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICartReader, CartDapperReader>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponReader, CouponDapperReader>();
        services.AddScoped<ICouponCourseReader, CouponCourseDapperReader>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderReader, OrderDapperReader>();
        services.AddScoped<IOrderCompletionReader, OrderCompletionDapperReader>();
        services.Configure<OrderExpirationOptions>(configuration.GetSection(OrderExpirationOptions.SectionName));
        services.AddSingleton<OrderExpirationProcessor>();
        services.AddHostedService<OrderExpirationBackgroundService>();
        services.Configure<RevenueOptions>(configuration.GetSection(RevenueOptions.SectionName));
        services.AddSingleton<IDefaultShareRateProvider, ConfiguredDefaultShareRateProvider>();
        services.Configure<PaymentOptions>(configuration.GetSection(PaymentOptions.SectionName));
        services.AddScoped<IPaymentAccountProvider, ConfiguredPaymentAccountProvider>();
        services.Configure<PaymentHookOptions>(configuration.GetSection(PaymentHookOptions.SectionName));
        services.AddScoped<IPaymentHookAuthenticator, ConfiguredPaymentHookAuthenticator>();
        services.AddScoped<IRevenueShareRecorder, RevenueShareRecorder>();
        services.AddScoped<IRevenueShareApprover, RevenueShareApprover>();
        services.AddScoped<IRevenueShareReader, RevenueShareDapperReader>();
        services.AddScoped<IPayoutCreator, PayoutCreator>();
        services.AddScoped<IPayoutReader, PayoutDapperReader>();
        services.AddScoped<IRevenueReader, RevenueDapperReader>();
        services.AddScoped<IOrderPaidRecorder, OrderPaidRecorder>();
        services.AddScoped<IOrderOnHoldRecorder, OrderOnHoldRecorder>();
        services.AddScoped<IOrderResolutionRecorder, OrderResolutionRecorder>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IEnrollmentReader, EnrollmentDapperReader>();
        services.AddScoped<IOutboxMessageHandler, GrantEnrollmentsOutboxHandler>();
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IVideoReader, VideoDapperReader>();
        services.AddScoped<IVideoErrorReportRepository, VideoErrorReportRepository>();
        services.AddScoped<IVideoErrorReportReader, VideoErrorReportDapperReader>();
        services.Configure<VideoStorageOptions>(configuration.GetSection(VideoStorageOptions.SectionName));
        services.Configure<VideoEncodingOptions>(configuration.GetSection(VideoEncodingOptions.SectionName));
        services.AddSingleton<VideoFilePaths>();
        services.Configure<VideoPlaybackOptions>(configuration.GetSection(VideoPlaybackOptions.SectionName));
        services.AddSingleton<IPlaybackTokenService, HmacPlaybackTokenService>();
        services.AddSingleton<IPlaybackFileLocator, FilePlaybackFileLocator>();
        services.AddScoped<IVideoStorage, FileVideoStorage>();
        services.AddSingleton<IFfmpegRunner, ProcessFfmpegRunner>();
        services.AddSingleton<VideoEncodingProcessor>();
        services.AddHostedService<VideoEncodingBackgroundService>();
        services.AddScoped<ILastApprovedVersionRepository, LastApprovedVersionRepository>();
        services.AddScoped<CourseVersioning>();
        services.AddScoped<ICourseRejectionRepository, CourseRejectionRepository>();
        services.AddScoped<ICourseRejectionReader, CourseRejectionDapperReader>();
        services.AddScoped<IInstructorProfileRepository, InstructorProfileRepository>();
        services.AddScoped<IInstructorProfileReader, InstructorProfileDapperReader>();
        services.AddScoped<ISampleNoteRepository, SampleNoteRepository>();
        services.AddScoped<ISampleNoteReader, SampleNoteDapperReader>();
        services.Configure<MinioOptions>(configuration.GetSection(MinioOptions.SectionName));
        services.AddHttpClient(MinioHealthCheck.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(configuration["Minio:Endpoint"] ?? throw new InvalidOperationException("Thiếu cấu hình Minio:Endpoint"));
            client.Timeout = TimeSpan.FromSeconds(3);
        });
        services.AddHttpClient(MinioThumbnailStorage.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<IThumbnailStorage, MinioThumbnailStorage>();
        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: [ReadyTag])
            .AddCheck<MinioHealthCheck>("minio", tags: [ReadyTag]);
        return services;
    }
}
