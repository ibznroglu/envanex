using Microsoft.AspNetCore.Components;
using Radzen.Blazor;

namespace Envanex.Web.Components.DataGrid;

/// <summary>
/// Radzen's grid, showing the page that it is told to show. The grid keeps its page number to itself and
/// starts at the first one; here the number belongs to the address, so the page that renders the grid
/// hands it in.
/// </summary>
public sealed class AddressedDataGrid<TItem> : RadzenDataGrid<TItem>
    where TItem : notnull
{
    private int _shownPage;
    private bool _hasPager;

    /// <summary>The page to show, counted from 1.</summary>
    [Parameter]
    [EditorRequired]
    public int PageNumber { get; set; } = 1;

    public override async Task SetParametersAsync(ParameterView parameters)
    {
        await base.SetParametersAsync(parameters);

        if (!_hasPager)
        {
            // The grid hands its page on to the pager whenever its parameters are set, but the first time
            // there is no pager yet: it is rendered with the grid. After this pause it is, in the page's
            // first HTML too. Not in OnParametersSetAsync: the grid marks its selected row after that, and
            // would mark it after its last render.
            _hasPager = true;
            await Task.Yield();

            // Twice: the pager works out which numbers it shows before it hears which page it is on. After one
            // call a far page has the numbers of the first pages, and none of them is marked.
            CalculatePager();
            CalculatePager();
        }
    }

    protected override Task OnParametersSetAsync()
    {
        // Only when the number changes. Between a click on the pager and the new address the grid is
        // ahead of its parameter, and setting the old number again would move the mark back and forth.
        if (PageNumber != _shownPage)
        {
            _shownPage = PageNumber;
            CurrentPage = PageNumber - 1;
            skip = CurrentPage * PageSize;
        }

        return base.OnParametersSetAsync();
    }
}
