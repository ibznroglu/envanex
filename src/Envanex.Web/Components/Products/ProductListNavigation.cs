using Microsoft.AspNetCore.Components;

namespace Envanex.Web.Components.Products;

/// <summary>
/// The user's way through the product list: the address that the list was last asked to show, every step to
/// another one, and the way back from a product. It lives as long as the circuit; after a full page load the
/// way back leads to the plain list.
/// </summary>
/// <remarks>
/// The browser reports a new address a round trip after it was asked for. So a step goes on from the address
/// that was asked for last, and not from the one that the browser is at: a filter that is chosen in that time
/// would undo the search before it.
/// </remarks>
public sealed class ProductListNavigation
{
    private readonly NavigationManager _navigation;

    // The addresses that were asked for and are not reported yet, the oldest first.
    private readonly Queue<ProductListAddress> _asked = new();

    private ProductListAddress _address = new();
    private bool _isFromSearch;
    private string? _reported;

    public ProductListNavigation(NavigationManager navigation)
    {
        _navigation = navigation;

        // Both belong to the circuit and end with it, so neither has to let go of the other.
        _navigation.LocationChanged += (_, _) => ReadReport();
    }

    /// <summary>What the list was last asked to show. On any other page it is what the user left.</summary>
    public ProductListAddress Address
    {
        get
        {
            ReadReport();

            return _address;
        }
    }

    /// <summary>Whether the browser is at the list, or on its way there.</summary>
    public bool IsAtList
    {
        get
        {
            ReadReport();

            return _asked.Count > 0 || IsList(_navigation.Uri);
        }
    }

    /// <summary>
    /// The product that was opened last, until the list has taken the user back to its row; null when there
    /// is none to go back to.
    /// </summary>
    public Guid? LastOpened { get; set; }

    /// <summary>Takes the list one step further. The browser's back button undoes it.</summary>
    public void Go(Func<ProductListAddress, ProductListAddress> step)
    {
        ArgumentNullException.ThrowIfNull(step);

        Ask(step(Address), replace: false, isSearch: false);
    }

    /// <summary>Puts another address in the place of this one, so the back button does not lead to it.</summary>
    public void Correct(Func<ProductListAddress, ProductListAddress> correction)
    {
        ArgumentNullException.ThrowIfNull(correction);

        Ask(correction(Address), replace: true, isSearch: false);
    }

    /// <summary>
    /// Searches the list for a text. From another page that is a new list, without the filters that the user
    /// left behind.
    /// </summary>
    /// <remarks>
    /// Typing is one step for the back button, however many times it rests: only the first search leaves the
    /// list before it behind, and the next ones take the place of the one before them.
    /// </remarks>
    public void Search(string? text)
    {
        var search = string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        if (!IsAtList)
        {
            Ask(new ProductListAddress { Search = search }, replace: false, isSearch: true);
        }
        else if (search != Address.Search)
        {
            Ask(Address with { Search = search, Page = 1 }, replace: _isFromSearch, isSearch: true);
        }
    }

    private void Ask(ProductListAddress next, bool replace, bool isSearch)
    {
        if (IsAtList && next == _address)
        {
            return;
        }

        _address = next;
        _isFromSearch = isSearch;
        _asked.Enqueue(next);
        _navigation.NavigateTo(next.ToUri(), replace: replace);
    }

    // Called for every report, and whenever somebody asks: the router renders the list inside the same event,
    // and may have heard of it first.
    private void ReadReport()
    {
        var uri = _navigation.Uri;

        if (uri == _reported)
        {
            return;
        }

        _reported = uri;

        if (!IsList(uri))
        {
            _asked.Clear();

            return;
        }

        var address = ProductListAddress.FromUri(uri);

        if (_asked.Contains(address))
        {
            while (_asked.Dequeue() != address)
            {
            }

            return;
        }

        // Not asked for here: the back button, or a link.
        _asked.Clear();
        _address = address;
        _isFromSearch = false;
    }

    private bool IsList(string uri) => new Uri(uri).AbsolutePath == new Uri(_navigation.BaseUri).AbsolutePath;
}
