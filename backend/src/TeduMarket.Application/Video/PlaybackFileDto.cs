namespace TeduMarket.Application.Video;

/// <param name="PhysicalPath">Đường dẫn tuyệt đối của file trên đĩa.</param>
/// <param name="AccelRedirectPath">Đường dẫn nội bộ cho X-Accel-Redirect; <c>null</c> thì API tự stream.</param>
/// <param name="ContentType">Loại nội dung của file.</param>
/// <param name="IsKey">File là khóa AES: không cho cache.</param>
public sealed record PlaybackFileDto(string PhysicalPath, string? AccelRedirectPath, string ContentType, bool IsKey);
