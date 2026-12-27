using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Web.Components.Labels;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Playwright;
using Shouldly;
using static Microsoft.Playwright.Assertions;

namespace Envanex.BrowserTests;

/// <summary>
/// "Etiketi yazdır": one label alone on the paper, with a barcode that a scanner can read or with none.
/// </summary>
[Collection(BrowserCollection.Name)]
public sealed partial class PrintLabelTests
{
    // A sheet and four rolls of labels, in millimetres. The label is twice as wide as it is high, so a roll can be too
    // narrow for it or too low.
    private static readonly (int Width, int Height)[] Papers = [(210, 297), (100, 50), (100, 40), (58, 40), (40, 30)];

    private readonly BrowserFixture _fixture;

    public PrintLabelTests(BrowserFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    // What a printer gets: a PDF says in plain text where its links are, so the label is made one here. On the list it stands
    // in a panel that a window as narrow as the paper does not show.
    [Fact]
    public async Task Label_OnPaper_ShouldFillARoll_AndHaveItsRealSizeInTheCornerOfASheet()
    {
        await using var visit = await _fixture.OpenPageAsync("/?search=KLP-W4-40-60");
        var page = visit.Page;
        await ClickWithoutADialogAsync(page);
        await page.EvaluateAsync(
            """
            () => {
                const face = document.querySelector(".label-face");
                const link = document.createElement("a");
                link.href = "/";
                link.style.display = "block";
                face.replaceWith(link);
                link.append(face);
            }
            """);

        await ShouldStandAsync((210, 297), left: 12, top: 12, width: 100, height: 50);
        await ShouldStandAsync((100, 50), left: 0, top: 0, width: 100, height: 50);
        await ShouldStandAsync((100, 40), left: 10, top: 0, width: 80, height: 40);
        await ShouldStandAsync((58, 40), left: 0, top: 0, width: 58, height: 29);

        async Task ShouldStandAsync((int Width, int Height) paper, double left, double top, double width, double height)
        {
            var pdf = await PrintAsync(page, paper);
            PageOfAPdf().Count(pdf).ShouldBe(1, $"{paper}: one label, one page.");

            // From the lower left corner, in points.
            var link = LinkInAPdf().Match(pdf).Groups;
            var (x1, y1, x2, y2) = (Millimetres(link["x1"]), Millimetres(link["y1"]), Millimetres(link["x2"]), Millimetres(link["y2"]));
            double[] place = [x1, paper.Height - y2, x2 - x1, y2 - y1];
            place.ShouldBe([left, top, width, height], tolerance: 1, $"{paper}");
        }

        static double Millimetres(Group points) => double.Parse(points.Value, CultureInfo.InvariantCulture) / 72 * 25.4;
    }

    // Chrome on Android did not wait for its dialog before version 151: print() came back at once, and the page was laid
    // out for the paper after that, once more for every change in the dialog.
    [Fact]
    public async Task PrintButton_ShouldKeepTheLabelOnThePaperUntilItsReaderIsBack()
    {
        await using var visit = await _fixture.OpenPageAsync(BrowserFixture.AProduct, width: 390, isPhone: true);
        var page = visit.Page;
        var title = await page.TitleAsync();

        await ClickWithoutADialogAsync(page);
        await PrintAsync(page, Papers[0]);
        await PrintAsync(page, Papers[1]);

        // The name of a PDF.
        await Expect(page).ToHaveTitleAsync("KLP-W4-40-60");
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        await Expect(page.Locator(".label-code")).ToBeVisibleAsync();
        (await page.EvaluateAsync<string[]>(
            """
            () => [...document.body.querySelectorAll("*")]
                .filter(element => element.getClientRects().length > 0 && !element.closest(".label"))
                .map(element => element.outerHTML.slice(0, 80))
            """)).ShouldBeEmpty("Beside the label.");

        await page.EmulateMediaAsync(new() { Media = Media.Null });
        await page.GetByRole(AriaRole.Heading, new() { Level = 1 }).TapAsync();
        await Expect(page).ToHaveTitleAsync(title);
        await Expect(page.Locator("[data-print]")).ToHaveCountAsync(0);

        // Blazor still writes the title.
        await page.GetByRole(AriaRole.Link, new() { Name = "Ürünler" }).TapAsync();
        await Expect(page).ToHaveTitleAsync("Ürünler · Envanex");
        visit.ShouldHaveNoComplaints();
    }

    [Fact]
    public async Task PrintButton_ShouldGiveThePageBackAtAnySignOfItsReader()
    {
        await using var visit = await _fixture.OpenPageAsync(BrowserFixture.AProduct);
        var page = visit.Page;
        var title = await page.TitleAsync();
        var button = page.GetByRole(AriaRole.Button, new() { Name = "Etiketi yazdır" });

        await ShouldEndWithAsync(() => page.EvaluateAsync("() => { dispatchEvent(new Event('focus')); }"));
        await ShouldEndWithAsync(() => page.Locator("main").DispatchEventAsync("pointerdown"));
        await ShouldEndWithAsync(() => page.Mouse.MoveAsync(1, 1));
        await ShouldEndWithAsync(() => page.Keyboard.PressAsync("Shift"));

        // Two labels without a sign in between: these clicks come from no pointer and no key.
        await button.DispatchEventAsync("click");
        await button.EvaluateAsync("button => { button.dataset.printLabel = 'TSL-115-1'; }");
        await button.DispatchEventAsync("click");
        await Expect(page).ToHaveTitleAsync("TSL-115-1");
        await page.Mouse.MoveAsync(2, 2);
        await Expect(page).ToHaveTitleAsync(title);

        async Task ShouldEndWithAsync(Func<Task> sign)
        {
            await ClickWithoutADialogAsync(page);
            await Expect(page).ToHaveTitleAsync("KLP-W4-40-60");
            await sign();
            await Expect(page).ToHaveTitleAsync(title);
            await Expect(page.Locator("[data-print]")).ToHaveCountAsync(0);
        }
    }

    // The bars are as wide as a scanner needs them, and not every label has room for that. Then it has none: a barcode that
    // is cut or squeezed is read wrong or not at all. A window as large as the paper lays the page out as the paper does.
    [Fact]
    public async Task Label_OnAnyPaper_ShouldFitItWithAWholeBarcodeOrNone()
    {
        await using var visit = await _fixture.OpenPageAsync(BrowserFixture.AProduct);
        var page = visit.Page;
        await page.EvaluateAsync("() => { document.documentElement.dataset.print = ''; }");
        await page.EmulateMediaAsync(new() { Media = Media.Print });
        var longUnit = new string('m', UnitOfMeasure.NameMaxLength);

        (await PapersWithABarcodeAsync("VIDA8", "6,85 TL")).ShouldBe("210x297 100x50 100x40 58x40 40x30");
        (await PapersWithABarcodeAsync("TSL-115-1", "18,90 TL")).ShouldBe("210x297 100x50 100x40 58x40");
        (await PapersWithABarcodeAsync("KLP-W4-40-60", "218,00 TL")).ShouldBe("210x297 100x50 100x40");
        (await PapersWithABarcodeAsync("CVT-M12X80-109", "8.950,00 TL")).ShouldBe("210x297 100x50");
        (await PapersWithABarcodeAsync("VIDA-8", "99.999.999.999.999,9999 TL")).ShouldBe("");
        (await PapersWithABarcodeAsync("VIDA-8", "6,85 TL", unit: longUnit)).ShouldBe("");

        // From 15 characters on the price stands above the bars.
        (await PapersWithABarcodeAsync("KBL-N2XH-4X10-1", "1.286,40 TL")).ShouldBe("210x297 100x50 100x40");
        (await PapersWithABarcodeAsync("KBL-N2XH-4X10-1KV-TR", "1.286,40 TL")).ShouldBe("210x297 100x50 100x40");
        (await PapersWithABarcodeAsync("KBL-N2XH-4X10-1KV-TR", "99.999.999.999.999,9999 TL", unit: longUnit)).ShouldBe("210x297 100x50 100x40");
        (await PapersWithABarcodeAsync("KBL-N2XH-4X10-1KV-TURUNCU", "1.286,40 TL")).ShouldBe("");

        async Task<string> PapersWithABarcodeAsync(string code, string price, string unit = "paket")
        {
            await page.Locator(".facts-label").EvaluateAsync("(element, label) => { element.innerHTML = label; }", await RenderAsync(code, price, unit));
            var found = new List<string>();

            foreach (var (width, height) in Papers)
            {
                await page.SetViewportSizeAsync(Pixels(width), Pixels(height));
                var barcode = await page.EvaluateAsync<string>(LookAtTheLabel);
                barcode.ShouldBeOneOf(["whole", "none"], $"{code} on {width}x{height}");

                if (barcode == "whole")
                {
                    found.Add($"{width}x{height}");
                }
            }

            return string.Join(' ', found);
        }
    }

    // What is wrong with the label on this paper, or else whether it has a barcode.
    private const string LookAtTheLabel =
        """
        () => {
            const millimetre = 96 / 25.4;
            const parts = [".label", ".label-face", ".label-name", ".label-code", ".label-foot", ".label-price", ".label-bars"]
                .map(part => document.querySelector(part));
            const [label, face, name, code, foot, price, bars] = parts.map(part => part?.getBoundingClientRect());
            const [labelStyle, faceStyle, , , footStyle, , barsStyle] = parts.map(part => part && getComputedStyle(part));

            if (label.right > innerWidth + 1 || label.bottom > innerHeight + 1) {
                return "larger than the paper";
            }

            // The line to cut along. A label that fills its paper needs none.
            const hasLine = labelStyle.outlineStyle === "solid" || faceStyle.borderTopStyle === "solid";

            if (hasLine !== (innerWidth > 120 * millimetre)) {
                return hasLine ? "a line on a roll" : "no line on a sheet";
            }

            // The price stands behind its unit, and has to be there however long that is. The name's line is as wide as the
            // room inside the label.
            const amount = document.createRange();
            amount.selectNodeContents(parts[5].lastChild);

            if ([code, price, amount.getBoundingClientRect()]
                    .some(part => part.left < name.left - 1 || part.right > name.right + 1 || part.bottom > label.bottom)
                || parts[2].scrollWidth > parts[2].clientWidth
                || code.bottom > price.top + millimetre) {
                return "crowded";
            }

            // Not drawn, or in a line that the foot cuts off.
            if (!bars?.width || (bars.top >= foot.bottom && footStyle.overflowY === "hidden")) {
                return "none";
            }

            // A scanner needs ten modules of empty space at both ends. Beside a price only what the layout keeps free for that
            // counts, because the next price can be longer.
            const module = bars.width / parts[6].viewBox.baseVal.width / millimetre;
            const kept = price.bottom > bars.top
                ? parseFloat(footStyle.columnGap) + parseFloat(barsStyle.marginRight)
                : label.right - bars.right;
            const quiet = Math.min(bars.left - label.left, kept) / millimetre;

            return Math.abs(module - 0.25) < 0.001 && quiet > 2.49 && bars.bottom <= foot.bottom
                ? "whole"
                : `bars of ${module} mm, with ${quiet} mm beside them`;
        }
        """;

    private static int Pixels(int millimetres) => (int)Math.Round(millimetres * 96 / 25.4);

    /// <summary>Nobody is here to close the browser's print dialog, so nothing opens. The browser says all the same that it has printed.</summary>
    private static async Task ClickWithoutADialogAsync(IPage page)
    {
        await page.EvaluateAsync("() => { window.print = () => { dispatchEvent(new Event('afterprint')); }; }");
        await page.GetByRole(AriaRole.Button, new() { Name = "Etiketi yazdır" }).ClickAsync();
    }

    /// <summary>
    /// The page on this paper as a PDF, read as the text that most of it is. The browser's dialog brings margins of its
    /// own, and so does this.
    /// </summary>
    private static async Task<string> PrintAsync(IPage page, (int Width, int Height) paper)
    {
        const string margin = "10mm";

        return Encoding.Latin1.GetString(await page.PdfAsync(new()
        {
            Width = $"{paper.Width}mm",
            Height = $"{paper.Height}mm",
            Margin = new() { Top = margin, Right = margin, Bottom = margin, Left = margin },
        }));
    }

    /// <summary>A label with a name as long as a product's may be, of which two lines go on the paper.</summary>
    private static async Task<string> RenderAsync(string code, string price, string unit)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, NullLoggerFactory.Instance);

        var name = string.Concat(Enumerable.Repeat("Paslanmaz çelik kelepçe W4, 40–60 mm ayarlı, ", 5))[..Product.NameMaxLength];
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(ShelfLabel.Code)] = code,
            [nameof(ShelfLabel.Name)] = name,
            [nameof(ShelfLabel.Unit)] = unit,
            [nameof(ShelfLabel.Price)] = price,
        });

        return await renderer.Dispatcher.InvokeAsync(async () => (await renderer.RenderComponentAsync<ShelfLabel>(parameters)).ToHtmlString());
    }

    [GeneratedRegex(@"/Type\s*/Page\b")]
    private static partial Regex PageOfAPdf();

    [GeneratedRegex(@"/Rect\s*\[(?<x1>[\d.]+) (?<y1>[\d.]+) (?<x2>[\d.]+) (?<y2>[\d.]+)\]")]
    private static partial Regex LinkInAPdf();
}
