using Microsoft.Extensions.Options;
using TeduMarket.Application.Video;

namespace TeduMarket.Infrastructure.Video;

/// <summary>Suy đường dẫn file Video trên đĩa từ tên file gốc do hệ thống sinh; tên có dấu phân cách thư mục bị từ chối.</summary>
public sealed class VideoFilePaths(IOptions<VideoStorageOptions> options)
{
    public string Source(string sourceFileName) => Combine(options.Value.SourceDirectory, sourceFileName);

    /// <summary>Thư mục HLS của một file gốc: tên là tên file gốc bỏ đuôi, nên mỗi lần tải lại có thư mục riêng.</summary>
    public string EncodedDirectory(string sourceFileName) =>
        Combine(options.Value.EncodedDirectory, VideoRules.EncodedDirectoryName(EnsurePlainName(sourceFileName)));

    /// <summary>File trong thư mục HLS có sẵn tên thư mục (từ Token phát) và tên file đã kiểm tra.</summary>
    public string EncodedFile(string encodedDirectoryName, string fileName) =>
        Path.GetFullPath(Path.Combine(options.Value.RootPath, options.Value.EncodedDirectory, EnsurePlainName(encodedDirectoryName), EnsurePlainName(fileName)));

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
