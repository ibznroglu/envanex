using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Envanex.Web.Components.Labels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The shelf label on its own, with codes that the login page's examples do not have: a long one, and one
/// without a barcode.
/// </summary>
public sealed partial class ShelfLabelTests
{
    // Each size is a share of the label's width. In the wrong one a code breaks in two, or stays small where
    // it has room.
    [Theory]
    [InlineData("RLM-6308-ZZ2", "label-code-large")]
    [InlineData("RLM-6308-ZZ20", "label-code-medium")]
    [InlineData("KBL-NYAF-25-SY", "label-code-medium")]
    [InlineData("KBL-NYAF-25-SYH", "label-code-small")]
    public async Task Code_OfAnyLength_ShouldBeSetInItsSize(string code, string size)
    {
        var line = CodeLine().Match(await RenderAsync(code));

        line.Groups["code"].Value.ShouldBe(code);
        line.Groups["size"].Value.ShouldBe(size);
    }

    [Fact]
    public async Task Label_WithACodeThatHasNoBarcode_ShouldStillShowTheProduct()
    {
        // Control: the same code without its Turkish capital has one.
        (await RenderAsync("VIDA-8")).ShouldContain("<svg");

        var label = await RenderAsync("VİDA-8");

        label.ShouldNotContain("<svg");
        label.ShouldContain("VİDA-8");
        label.ShouldContain("Cıvata M8×40");
        label.ShouldContain("adet fiyatı");
        label.ShouldContain("6,85 TL");
    }

    // The bars of a long code would run together into a grey band on a narrow label.
    [Fact]
    public async Task Label_ShouldLeaveOutTheBarcodeOfACodeThatIsTooLongForOne()
    {
        const string twenty = "KBL-N2XH-4X10-1KV-TR";
        twenty.Length.ShouldBe(20, "Control");

        (await RenderAsync(twenty)).ShouldContain("<svg");

        var label = await RenderAsync(twenty + "U");

        label.ShouldNotContain("<svg");
        label.ShouldContain(twenty + "U");
    }

    // The bars themselves are Code128Tests' business. Here they have to be drawn, and to fill their frame.
    [Fact]
    public async Task Label_ShouldDrawTheBarcodeOfItsCode()
    {
        var barcode = Code128.TryCreate("VIDA-8").ShouldNotBeNull();

        var label = await RenderAsync("VIDA-8");

        label.ShouldContain($"viewBox=\"0 0 {barcode.Width} 1\" preserveAspectRatio=\"none\"");
        label.ShouldContain($"d=\"{barcode.Path}\"");
    }

    // The width that the bars have on paper. With a comma in it the browser would pass it over.
    [Fact]
    public async Task Label_OnAHostWithATurkishCulture_ShouldNameTheWidthOfItsBarsAsABrowserReadsIt()
    {
        var culture = CultureInfo.CurrentCulture;
        Code128.TryCreate("VIDA-8").ShouldNotBeNull().Width.ShouldBe(101, "Control: a quarter of a millimetre for each.");

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            (await RenderAsync("VIDA-8")).ShouldContain("width=\"25.25mm\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    private static async Task<string> RenderAsync(string code)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);

        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(ShelfLabel.Code)] = code,
            [nameof(ShelfLabel.Name)] = "Cıvata M8×40",
            [nameof(ShelfLabel.Unit)] = "adet",
            [nameof(ShelfLabel.Price)] = "6,85 TL",
        });

        return await renderer.Dispatcher.InvokeAsync(async () =>
            WebUtility.HtmlDecode((await renderer.RenderComponentAsync<ShelfLabel>(parameters)).ToHtmlString()));
    }

    [GeneratedRegex("<p class=\"label-code (?<size>[^\"]*)\"[^>]*>(?<code>[^<]*)</p>")]
    private static partial Regex CodeLine();
}
