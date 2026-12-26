using Envanex.Application.Products.Queries;
using Envanex.Web.Components.Products;
using Microsoft.AspNetCore.Components;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The steps that a user takes through the product list. The browser here reports a new address only when the
/// test says so, because in a circuit that takes a round trip, and a quick user does not wait for it.
/// </summary>
public sealed class ProductListNavigationTests
{
    private readonly FarBrowser _browser = new();
    private readonly ProductListNavigation _list;

    public ProductListNavigationTests()
    {
        _list = new ProductListNavigation(_browser);
    }

    [Fact]
    public void Go_BeforeTheStepBeforeItIsReported_ShouldGoOnFromThatStep()
    {
        _list.Search("boru");
        _list.Go(now => now with { IsActive = true });
        _browser.Report();
        _list.Go(now => now with { Sort = ProductSortField.Name });

        _browser.Asked.ShouldBe(["?search=boru", "?search=boru&status=active", "?search=boru&status=active&sort=name"]);

        // The reports that still come are of older steps, and take the list nowhere.
        _browser.Report();
        _list.Address.ToUri().ShouldBe("?search=boru&status=active&sort=name");
        _browser.Report();
        _list.Address.ToUri().ShouldBe("?search=boru&status=active&sort=name");
    }

    // Compared with what was asked for last: the browser is still where the second step leads.
    [Fact]
    public void Go_BackBeforeTheStepAwayIsReported_ShouldLeadBack()
    {
        _list.Go(now => now with { IsActive = false });
        _list.Go(now => now with { IsActive = null });

        _browser.Asked.ShouldBe(["?status=inactive", ""]);
    }

    [Fact]
    public void Go_ToWhereTheListIs_ShouldBeNoStep()
    {
        _browser.Open("?status=active");

        _list.Go(now => now with { IsActive = true });
        _list.Correct(now => now);
        _list.Search("  ");

        _browser.Asked.ShouldBeEmpty();
    }

    [Fact]
    public void Correct_ShouldTakeThePlaceOfTheAddress()
    {
        _browser.Open("?page=9");

        _list.Correct(now => now with { Page = 4 });

        _browser.Asked.ShouldBe(["instead: ?page=4"]);
    }

    // The first search leaves the list before it behind, and the next ones take the place of the one before
    // them, until the user does something else.
    [Fact]
    public void Search_AgainAndAgain_ShouldBeOneStepForTheBackButton()
    {
        _browser.Open("?page=3");

        _list.Search("b");
        _list.Search("bo");
        _browser.Report();
        _browser.Report();
        _list.Search("bor ");
        _list.Go(now => now with { IsActive = true });
        _list.Search("boru");
        _list.Search(null);

        _browser.Asked.ShouldBe(
        [
            "?search=b",
            "instead: ?search=bo",
            "instead: ?search=bor",
            "?search=bor&status=active",
            "?search=boru&status=active",
            "instead: ?status=active",
        ]);
    }

    [Fact]
    public void Address_AfterTheBackButton_ShouldBeWhatTheBrowserSays()
    {
        _browser.Open("?page=3");
        _list.Search("boru");
        _browser.Report();

        _browser.Open("?page=3");

        _list.Address.ToUri().ShouldBe("?page=3");

        // And the next search is a step of its own.
        _list.Search("vana");
        _browser.Asked[^1].ShouldBe("?search=vana");
    }

    // A report that got lost, or one that was overtaken: the list is where the browser says, and goes on there.
    [Fact]
    public void Address_WhenTheBrowserIsSomewhereElseThanAsked_ShouldBeWhatTheBrowserSays()
    {
        _list.Go(now => now with { Page = 2 });
        _browser.Open("?unit=MT");

        _list.Address.ToUri().ShouldBe("?unit=MT");

        _browser.Report();
        _list.Address.ToUri().ShouldBe("?page=2");
    }

    // The way back from a product leads to the list that the user left. A search from there is a new list.
    [Fact]
    public void Address_OnAProductsPage_ShouldStayWhatTheUserLeft()
    {
        _browser.Open("?unit=MT&page=2");
        _list.IsAtList.ShouldBeTrue();

        _browser.Open("products/1");

        _list.IsAtList.ShouldBeFalse();
        _list.Address.ToUri().ShouldBe("?unit=MT&page=2");

        _list.Search("boru");
        _list.IsAtList.ShouldBeTrue("The browser is on its way there.");
        _list.Search("boru 3/4");

        _browser.Asked.ShouldBe(["?search=boru", "instead: ?search=boru%203%2F4"]);
    }

    [Fact]
    public void Address_AfterAFullLoadOfAProductsPage_ShouldBeThePlainList()
    {
        _browser.Open("products/1");

        _list.Address.ShouldBe(new ProductListAddress());
        _list.IsAtList.ShouldBeFalse();
    }

    private sealed class FarBrowser : NavigationManager
    {
        private readonly Queue<string> _onTheWay = new();

        public FarBrowser()
        {
            Initialize("https://envanex.test/", "https://envanex.test/");
        }

        /// <summary>Every address that was asked for, marked where it takes the place of the one before it.</summary>
        public List<string> Asked { get; } = [];

        /// <summary>Goes to the oldest address that was asked for and not gone to yet, and says so.</summary>
        public void Report() => Open(_onTheWay.Dequeue());

        /// <summary>Goes to an address that nobody here has asked for, as the back button and a link do.</summary>
        public void Open(string address)
        {
            Uri = ToAbsoluteUri(address).AbsoluteUri;
            NotifyLocationChanged(isInterceptedLink: false);
        }

        protected override void NavigateToCore(string uri, NavigationOptions options)
        {
            Asked.Add(options.ReplaceHistoryEntry ? $"instead: {uri}" : uri);
            _onTheWay.Enqueue(uri);
        }
    }
}
