using System.Text;
using TeduMarket.Application.Course;

namespace TeduMarket.Application.Tests.Course;

[Trait("Category", "Unit")]
public sealed class PublishedCourseSearchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToPrefixQuery_BlankText_ReturnsNull(string? searchText)
    {
        // Act
        var result = PublishedCourseSearch.ToPrefixQuery(searchText);

        // Assert
        Assert.Null(result);
    }

    [Theory]
    [InlineData("lap", "lap:*")]
    [InlineData("lap trinh", "lap:* & trinh:*")]
    [InlineData("  Lập   trình  ", "Lập:* & trình:*")]
    [InlineData("C# 2024", "C:* & 2024:*")]
    public void ToPrefixQuery_Words_JoinsPrefixTermsWithAnd(string searchText, string expected)
    {
        // Act
        var result = PublishedCourseSearch.ToPrefixQuery(searchText);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("'; DROP TABLE courses; --", "DROP:* & TABLE:* & courses:*")]
    [InlineData("lap & | ! ( ) : * <-> trinh", "lap:* & trinh:*")]
    [InlineData("\"a\" OR -b", "a:* & OR:* & b:*")]
    public void ToPrefixQuery_QuerySyntax_KeepsOnlyWords(string searchText, string expected)
    {
        // Act
        var result = PublishedCourseSearch.ToPrefixQuery(searchText);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("-")]
    [InlineData("!!! ()")]
    public void ToPrefixQuery_NoWords_ReturnsEmptyString(string searchText)
    {
        // Act
        var result = PublishedCourseSearch.ToPrefixQuery(searchText);

        // Assert
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void ToPrefixQuery_DecomposedVietnamese_IsComposed()
    {
        // Arrange
        var decomposed = "Lập trình".Normalize(NormalizationForm.FormD);

        // Act
        var result = PublishedCourseSearch.ToPrefixQuery(decomposed);

        // Assert
        Assert.Equal("Lập:* & trình:*", result);
    }
}
