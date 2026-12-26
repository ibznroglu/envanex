using Envanex.Application.Products.Queries;
using Envanex.Web.Components.Products;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The product list's address: what it says, what it leaves out, and what becomes of an address that somebody
/// wrote by hand.
/// </summary>
public sealed class ProductListAddressTests
{
    private const string Root = "https://envanex.test/";

    // Each address says what differs from the plain list and nothing else, so one list has one address.
    [Theory]
    [InlineData("")]
    [InlineData("?search=%C3%A7elik%20boru%203%2F4")]
    [InlineData("?status=active")]
    [InlineData("?status=inactive")]
    [InlineData("?unit=KG")]
    [InlineData("?currency=USD")]
    [InlineData("?sort=-code")]
    [InlineData("?sort=name")]
    [InlineData("?sort=-price")]
    [InlineData("?sort=unit")]
    [InlineData("?sort=reorder-point")]
    [InlineData("?page=2")]
    [InlineData("?search=boru&status=active&unit=MT&currency=TRY&sort=-price&page=3")]
    public void Address_ShouldComeBackAsItWasRead(string address)
        => ProductListAddress.FromUri(Root + address).ToUri().ShouldBe(address);

    [Fact]
    public void Read_ShouldTakeEachWordForWhatItSays()
    {
        var address = ProductListAddress.FromUri(Root + "?search=boru&status=inactive&unit=MT&currency=TRY&sort=-price&page=3");

        address.Search.ShouldBe("boru");
        address.IsActive.ShouldBe(false);
        address.Unit.ShouldBe("MT");
        address.Currency.ShouldBe("TRY");
        address.Sort.ShouldBe(ProductSortField.ListPrice);
        address.Descending.ShouldBeTrue();
        address.Page.ShouldBe(3);
        address.IsFiltered.ShouldBeTrue();
    }

    // Anyone can write an address. What it does not say right is not said, and the list still opens.
    [Theory]
    [InlineData("?search=%20%20")]
    [InlineData("?status=Active")]
    [InlineData("?unit=")]
    [InlineData("?unit=LONGER-THAN-ANY-CODE-IS")]
    [InlineData("?currency=XYZ")]
    [InlineData("?sort=weight")]
    [InlineData("?sort=-")]
    [InlineData("?sort=--price")]
    [InlineData("?page=0")]
    [InlineData("?page=-4")]
    [InlineData("?page=abc")]
    [InlineData("?page=99999999999999999999")]
    [InlineData("?colour=red")]
    public void Read_ShouldTakeAWordThatItDoesNotKnowAsNotSaid(string address)
    {
        var read = ProductListAddress.FromUri(Root + address);

        read.ShouldBe(new ProductListAddress());
        read.IsFiltered.ShouldBeFalse();
        read.ToUri().ShouldBeEmpty();
    }

    // The codes are kept in capitals, and the unit that the list goes by is the one that its filter shows.
    [Fact]
    public void Read_ShouldTakeAUnitInSmallLettersForTheUnit()
        => ProductListAddress.FromUri(Root + "?unit=mt").ShouldBe(new ProductListAddress { Unit = "MT" });

    // The page's own parameters take the first as well (ProductPagesTests), and the two must not read one address as
    // two lists.
    [Fact]
    public void Read_WhenTheAddressSaysSomethingTwice_ShouldTakeTheFirst()
        => ProductListAddress.FromUri(Root + "?page=2&search=boru&page=3&search=vana").ToUri().ShouldBe("?search=boru&page=2");

    [Fact]
    public void ToQuery_ShouldAskForThePageThatTheAddressNames()
    {
        var query = ProductListAddress.FromUri(Root + "?search=boru&status=active&unit=MT&currency=TRY&sort=-reorder-point&page=3").ToQuery();

        query.ShouldBe(new GetProductListQuery
        {
            Search = "boru",
            IsActive = true,
            UnitOfMeasureCode = "MT",
            CurrencyCode = "TRY",
            SortBy = ProductSortField.ReorderPoint,
            Descending = true,
            Skip = 2 * ProductListAddress.PageSize,
            Take = ProductListAddress.PageSize,
        });
    }

    // The query refuses what is beyond its bounds, so no address may lead there.
    [Theory]
    [InlineData("1000000")]
    [InlineData("2147483647")]
    public void ToQuery_ForAPageFarBeyondTheEnd_ShouldStayInsideTheQuerysBounds(string page)
    {
        var query = ProductListAddress.FromUri($"{Root}?page={page}").ToQuery();

        query.Skip.ShouldBeInRange(1, GetProductListQuery.MaxSkip);
        query.Take.ShouldBeInRange(1, GetProductListQuery.MaxTake);
    }
}
