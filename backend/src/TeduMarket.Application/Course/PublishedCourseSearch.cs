using System.Text;

namespace TeduMarket.Application.Course;

/// <summary>Chuyển Từ khóa tìm kiếm của người dùng thành chuỗi <c>tsquery</c> khớp tiền tố từng từ (FR-44).</summary>
public static class PublishedCourseSearch
{
    /// <summary>
    /// Giữ lại các từ gồm chữ và số (Unicode), bỏ mọi ký tự khác, nối bằng AND, mỗi từ khớp tiền tố: <c>"lập trì"</c> → <c>"lập:* &amp; trì:*"</c>.
    /// Vì chỉ còn chữ và số nên chuỗi trả về không thể mang cú pháp <c>tsquery</c> của người dùng. Trả <c>null</c> khi không nhập gì;
    /// trả chuỗi rỗng khi nhập nhưng không có từ nào (không khớp khóa nào).
    /// </summary>
    public static string? ToPrefixQuery(string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return null;
        }

        var terms = new List<string>();
        var term = new StringBuilder();
        foreach (var character in searchText.Normalize(NormalizationForm.FormC))
        {
            if (char.IsLetterOrDigit(character))
            {
                term.Append(character);
                continue;
            }

            Flush(terms, term);
        }

        Flush(terms, term);
        return string.Join(" & ", terms);
    }

    private static void Flush(List<string> terms, StringBuilder term)
    {
        if (term.Length == 0)
        {
            return;
        }

        terms.Add(term + ":*");
        term.Clear();
    }
}
