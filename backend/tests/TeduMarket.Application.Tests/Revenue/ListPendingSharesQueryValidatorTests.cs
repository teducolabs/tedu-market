using TeduMarket.Application.Revenue.Queries.ListPendingShares;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class ListPendingSharesQueryValidatorTests
{
    private readonly ListPendingSharesQueryValidator _validator = new();

    [Fact]
    public void Validate_DefaultPaging_IsValid()
    {
        // Arrange
        var query = new ListPendingSharesQuery();

        // Act
        var result = _validator.Validate(query);

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, ListPendingSharesQuery.MaxPageSize + 1)]
    public void Validate_PagingOutOfRange_IsInvalid(int pageNumber, int pageSize)
    {
        // Arrange
        var query = new ListPendingSharesQuery(pageNumber, pageSize);

        // Act
        var result = _validator.Validate(query);

        // Assert
        Assert.False(result.IsValid);
    }
}
