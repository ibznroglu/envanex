using Microsoft.Playwright;

namespace Envanex.BrowserTests;

/// <summary>Where the parts of the product list are on its page.</summary>
internal sealed class ProductListPage(IPage page)
{
    public ILocator Search { get; } = page.GetByRole(AriaRole.Searchbox, new() { Name = "Ürün ara" });

    /// <summary>How many products there are, beside the title.</summary>
    public ILocator Count { get; } = page.Locator(".products-count");

    public ILocator Grid { get; } = page.Locator(".rz-data-grid-data");

    public ILocator Rows { get; } = page.Locator("tbody tr[aria-selected]");

    /// <summary>Which of the products are shown, beside the pager.</summary>
    public ILocator Range { get; } = page.Locator(".rz-pager-summary");

    /// <summary>The code on the label of the selected product, beside the list.</summary>
    public ILocator PanelCode { get; } = page.Locator(".products-panel .label-code");

    /// <summary>A row, counted from 1.</summary>
    public ILocator Row(int number) => Rows.Nth(number - 1);

    /// <summary>The code in a row of the table.</summary>
    public ILocator Code(int number) => Row(number).Locator(".row-code");

    public ILocator PageButton(int number) => page.GetByRole(AriaRole.Button, new() { Name = $"{number}. sayfaya git" });

    /// <summary>The id of a row's product, from the link that a narrow window shows.</summary>
    public async Task<string> IdAsync(int number)
        => (await Row(number).Locator(".row-link").GetAttributeAsync("href"))!.Split('/')[^1];
}
