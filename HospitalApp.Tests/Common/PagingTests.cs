using HospitalApp.Common;
using Xunit;

namespace HospitalApp.Tests.Common;

public class PagingTests
{
    [Fact]
    public void Calculate_ReturnsSinglePage_WhenThereAreNoItems()
    {
        var (page, totalPages) = Paging.Calculate(1, 0, 5);

        Assert.Equal(1, page);
        Assert.Equal(1, totalPages);
    }

    [Theory]
    [InlineData(12, 5, 3)]
    [InlineData(10, 5, 2)]
    [InlineData(1, 5, 1)]
    public void Calculate_ReturnsCorrectTotalPages(int totalItems, int pageSize, int expectedPages)
    {
        var (_, totalPages) = Paging.Calculate(1, totalItems, pageSize);

        Assert.Equal(expectedPages, totalPages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Calculate_ReturnsFirstPage_WhenRequestedPageIsBelowOne(int requestedPage)
    {
        var (page, _) = Paging.Calculate(requestedPage, 12, 5);

        Assert.Equal(1, page);
    }

    [Fact]
    public void Calculate_ReturnsLastPage_WhenRequestedPageIsTooHigh()
    {
        var (page, totalPages) = Paging.Calculate(99, 12, 5);

        Assert.Equal(3, page);
        Assert.Equal(3, totalPages);
    }

    [Fact]
    public void Calculate_Throws_WhenPageSizeIsLessThanOne()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Paging.Calculate(1, 10, 0));
    }
}