using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Envanex.Web.Components.Labels;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The barcode of a shelf label. A wrong bar looks like any other, so the bars are compared with the ones
/// that another implementation draws.
/// </summary>
public sealed partial class Code128Tests
{
    // The widths of the bars and the spaces in turn, as python-barcode 0.16.1 gives them for code set B,
    // with the last bar of the stop symbol. Together the texts draw every symbol that this code set can: the
    // second and the third hold its 95 characters, and the rest end in the eight check symbols that stand
    // for no character.
    [Theory]
    [InlineData(
        "RLM-6308-ZZ",
        "211214231131132131113123122132223112221132123122311222122132312311312311321221" + "2331112")]
    [InlineData(
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ-0123456789",
        "211214111323131123131321112313132113132311211313231113231311112133112331132131113123113321133121"
            + "313121211331231131213113213311213131311123311321331121312113312311122132123122123221223211221132"
            + "221231213212223112312131311222321122123122" + "2331112")]
    [InlineData(
        " !\"#$%&'()*+,./:;<=>?@[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~",
        "211214212222222122222221121223121322131222122213122312132212221213221312231212112232122231113222"
            + "321221312212322112322211212123212321232121332111314111221411431111111224111422121124121421141122"
            + "141221112214112412122114122411142112142211241211221114413111241112134111111242121142121241114212"
            + "124112124211411212421112421211212141214121412121111143111341131141231131" + "2331112")]
    [InlineData("KBL-15", "211214112331131123132131122132123221213212114113" + "2331112")]
    [InlineData("KBL-61", "211214112331131123132131122132223112123221114311" + "2331112")]
    [InlineData("KBL-6", "211214112331131123132131122132223112411113" + "2331112")]
    [InlineData("KBL-43", "211214112331131123132131122132221231221132411311" + "2331112")]
    [InlineData("KBL-34", "211214112331131123132131122132221132221231113141" + "2331112")]
    [InlineData("KBL-25", "211214112331131123132131122132223211213212114131" + "2331112")]
    [InlineData("KBL-16", "211214112331131123132131122132123221223112311141" + "2331112")]
    [InlineData("KBL-7", "211214112331131123132131122132312131411131" + "2331112")]
    public void TryCreate_ShouldDrawTheBarsThatAnotherImplementationDraws(string text, string widths)
    {
        var barcode = Code128.TryCreate(text).ShouldNotBeNull();

        Widths(barcode).ShouldBe(widths);
    }

    // Turkish capitals are allowed in a product's code, and code set B has none of them. Such a label shows
    // no barcode; a wrong one would send the reader to another product.
    [Theory]
    [InlineData("ÇELİK-10")]
    [InlineData("KBL\t25")]
    [InlineData("")]
    public void TryCreate_WithoutTheCharacters_ShouldDrawNothing(string text)
        => Code128.TryCreate(text).ShouldBeNull();

    /// <summary>The widths of the drawing's bars and of the spaces between them, in turn.</summary>
    private static string Widths(Code128 barcode)
    {
        var bars = Bar().Matches(barcode.Path);
        string.Concat(bars.Select(bar => bar.Value)).ShouldBe(barcode.Path, "The path draws something that is not a bar.");

        var widths = new StringBuilder();
        var position = 0;

        foreach (Match bar in bars)
        {
            var start = int.Parse(bar.Groups["start"].ValueSpan, CultureInfo.InvariantCulture);

            if (bar.Index == 0)
            {
                start.ShouldBe(0, "The first bar has to start at the left edge.");
            }
            else
            {
                start.ShouldBeGreaterThan(position, "Two bars that touch are one bar to a reader.");
                widths.Append(start - position);
            }

            widths.Append(bar.Groups["width"].Value);
            position = start + int.Parse(bar.Groups["width"].ValueSpan, CultureInfo.InvariantCulture);
        }

        position.ShouldBe(barcode.Width, "The drawing has to end where its viewBox ends.");

        return widths.ToString();
    }

    [GeneratedRegex(@"M(?<start>\d+) 0h(?<width>\d)v1h-\k<width>z")]
    private static partial Regex Bar();
}
