using TeduMarket.Application.Order.Queries.ListManagedOrders;
using TeduMarket.Application.Order.Queries.ListOrderHistory;

namespace TeduMarket.Application.Tests.Order;

[Trait("Category", "Unit")]
public sealed class ListOrdersQueryValidatorTests
{
    [Fact]
    public void Validate_DefaultManagedQuery_IsValid()
    {
        // Arrange
        var validator = new ListManagedOrdersQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedOrdersQuery());

        // Assert
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("Pending")]
    [InlineData("paid")]
    public void Validate_UnknownStatus_IsInvalid(string status)
    {
        // Arrange
        var validator = new ListManagedOrdersQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedOrdersQuery(status));

        // Assert
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(ListManagedOrdersQuery.Status));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Validate_ManagedPagingOutOfRange_IsInvalid(int pageNumber, int pageSize)
    {
        // Arrange
        var validator = new ListManagedOrdersQueryValidator();

        // Act
        var result = validator.Validate(new ListManagedOrdersQuery(null, pageNumber, pageSize));

        // Assert
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    public void Validate_HistoryPagingOutOfRange_IsInvalid(int pageNumber, int pageSize)
    {
        // Arrange
        var validator = new ListOrderHistoryQueryValidator();

        // Act
        var result = validator.Validate(new ListOrderHistoryQuery(pageNumber, pageSize));

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validate_HistoryDefaults_IsValid()
    {
        // Arrange
        var validator = new ListOrderHistoryQueryValidator();

        // Act
        var result = validator.Validate(new ListOrderHistoryQuery());

        // Assert
        Assert.True(result.IsValid);
    }
}
