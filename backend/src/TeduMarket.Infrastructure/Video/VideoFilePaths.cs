using Microsoft.Extensions.Options;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Suy đường dẫn file Video trên đĩa từ tên file gốc do hệ thống sinh; tên có dấu phân cách thư mục bị từ chối.</summary>
public sealed class VideoFilePaths(IOptions<VideoStorageOptions> options)
{
    public string Source(string sourceFileName) => Combine(options.Value.SourceDirectory, sourceFileName);

    /// <summary>Thư mục HLS của một file gốc: tên là tên file gốc bỏ đuôi, nên mỗi lần tải lại có thư mục riêng.</summary>
    public string EncodedDirectory(string sourceFileName) =>
        Combine(options.Value.EncodedDirectory, Path.GetFileNameWithoutExtension(EnsurePlainName(sourceFileName)));

    private string Combine(string directory, string name) =>
        Path.GetFullPath(Path.Combine(options.Value.RootPath, directory, EnsurePlainName(name)));

    private static string EnsurePlainName(string name)
    {
        if (string.IsNullOrEmpty(name) || name != Path.GetFileName(name))
        {
            throw new ArgumentException("Tên file Video không hợp lệ", nameof(name));
        }

        return name;
    }
}
