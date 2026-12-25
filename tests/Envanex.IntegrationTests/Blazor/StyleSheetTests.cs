using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>
/// The rules that keep the design in one place: a colour is written once, as a token, and the tokens
/// that meet on the screen can be told apart. They read the stylesheets as text and start no host.
/// </summary>
public sealed partial class StyleSheetTests
{
    private static readonly string WebDirectory = Path.Combine(FindSolutionDirectory(), "src", "Envanex.Web");

    private static readonly string AppStyles = File.ReadAllText(Path.Combine(WebDirectory, "wwwroot", "app.css"));

    /// <summary>A colour written out: hexadecimal, by a function such as rgb() or oklch(), or by its name.</summary>
    private static readonly Regex ColourLiteral = new(
        @"#[0-9a-f]{3,8}\b|\b(rgba?|hsla?|hwb|lab|lch|oklab|oklch|color|color-mix)\(|(?<![\w-])("
            + string.Join('|', ColourNames()) + @")(?![\w-])",
        RegexOptions.IgnoreCase);

    [Fact]
    public void Colours_ShouldBeWrittenOnlyAsTokens()
    {
        var tokens = TokenBlock().Match(AppStyles);
        tokens.Success.ShouldBeTrue("app.css has no :root block, so this test would check nothing.");
        ColoursIn(tokens.Value).Length.ShouldBeGreaterThan(10, "Control: the tokens' own colours must be seen.");

        ColoursIn(AppStyles.Remove(tokens.Index, tokens.Length))
            .ShouldBeEmpty("app.css writes a colour outside its :root block.");

        var componentStyles = Directory.GetFiles(Path.Combine(WebDirectory, "Components"), "*.razor.css", SearchOption.AllDirectories);
        componentStyles.ShouldNotBeEmpty("Control: no component stylesheet was found.");

        foreach (var file in componentStyles)
        {
            ColoursIn(File.ReadAllText(file))
                .ShouldBeEmpty($"{Path.GetFileName(file)} writes a colour of its own instead of a token.");
        }
    }

    // The rule above is only as good as its eye for a colour.
    [Theory]
    [InlineData("a { color: #FFF; }", 1)]
    [InlineData("a { box-shadow: 0 1px 2px rgb(29 26 23 / 0.06), 0 8px 24px hsl(20 10% 10%); }", 2)]
    [InlineData("a { background: oklch(0.7 0.1 200) }", 1)]
    [InlineData("a { border: 1px solid lightyellow; outline-color: DarkSlateGrey; }", 2)]
    [InlineData("a:hover { white-space: nowrap; color: var(--ev-text); background: transparent; fill: currentColor; }", 0)]
    [InlineData("/* color: red; */ #fade { font-family: \"Tan Snow\", serif; }", 0)]
    public void ColoursIn_ShouldTellAWrittenColourFromAnythingElse(string css, int count)
        => ColoursIn(css).Length.ShouldBe(count);

    [Fact]
    public void Tokens_ThatAreUsed_ShouldAllBeDefined()
    {
        var defined = TokenDefinition().Matches(AppStyles).Select(match => match.Groups["name"].Value).ToHashSet();

        var used = Directory.GetFiles(Path.Combine(WebDirectory, "Components"), "*.razor.css", SearchOption.AllDirectories)
            .Select(File.ReadAllText)
            .Append(AppStyles)
            .SelectMany(css => TokenUse().Matches(css))
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .ToArray();

        used.Length.ShouldBeGreaterThan(10, "Control: the pattern must see the stylesheets' uses.");

        // CSS drops a declaration that names an unknown token, and says nothing.
        used.Except(defined).ShouldBeEmpty();
    }

    [Fact]
    public void Fonts_ShouldExistAndBePreloaded()
    {
        var urls = StyleUrl().Matches(AppStyles).Select(match => match.Groups["path"].Value).ToArray();

        urls.ShouldNotBeEmpty("Control: app.css loads its fonts by url().");
        urls.Where(url => !File.Exists(Path.Combine(WebDirectory, "wwwroot", url))).ShouldBeEmpty();

        // The label face's Latin Extended file waits for a page that sets one of its letters in that face. The
        // others are preloaded: the text face by every page, the label face by the layouts that ask for it. A
        // preload of any other address downloads a file that no page uses.
        const string onDemand = "fonts/sofia-sans-extra-condensed-latin-ext.woff2";
        urls.ShouldContain(onDemand);

        new[] { "App.razor", Path.Combine("Layout", "LabelFontPreload.razor") }
            .SelectMany(file => Preload().Matches(ReadComponent(file)))
            .Select(match => match.Groups["path"].Value)
            .ShouldBe(urls.Where(url => url != onDemand), ignoreOrder: true);
    }

    [Fact]
    public void Layouts_ThatSetATitleInTheLabelFace_ShouldPreloadIt()
    {
        var layouts = Directory.GetFiles(Path.Combine(WebDirectory, "Components", "Layout"), "*.razor.css")
            .Where(file => File.ReadAllText(file).Contains("var(--ev-font-label)", StringComparison.Ordinal))
            .Select(file => Path.Combine("Layout", Path.GetFileNameWithoutExtension(file)))
            .ToArray();

        layouts.ShouldNotBeEmpty("Control: no layout uses the label face.");
        layouts.Where(file => !ReadComponent(file).Contains("<LabelFontPreload />", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    // The one colour that is written twice, because a meta element cannot read a token.
    [Fact]
    public void ThemeColour_ShouldBeTheBrandColour()
    {
        var theme = ThemeColour().Match(ReadComponent("App.razor"));

        theme.Success.ShouldBeTrue("App.razor names no theme colour.");
        AppStyles.ShouldContain($"--ev-brand: {theme.Groups["colour"].Value};");
    }

    // WCAG 2.2, 1.4.3 for text and 1.4.11 for the parts of a control, computed from the values that ship.
    [Theory]
    [InlineData("text", "page", 4.5)]
    [InlineData("text", "surface-muted", 4.5)]
    [InlineData("text-secondary", "page", 4.5)]
    [InlineData("text-secondary", "surface-muted", 4.5)]
    [InlineData("on-brand", "brand", 4.5)]
    [InlineData("primary", "brand", 4.5)]
    [InlineData("primary", "page", 4.5)]
    [InlineData("on-primary", "primary", 4.5)]
    [InlineData("on-primary", "primary-hover", 4.5)]
    [InlineData("danger", "page", 4.5)]
    [InlineData("danger", "danger-tint", 4.5)]
    [InlineData("border-strong", "page", 3.0)]
    public void Tokens_ThatMeet_ShouldHaveEnoughContrast(string foreground, string background, double minimum)
    {
        var (first, second) = (Luminance(foreground), Luminance(background));

        ((Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05))
            .ShouldBeGreaterThanOrEqualTo(minimum, $"--ev-{foreground} on --ev-{background} is too faint.");
    }

    private static string ReadComponent(string file) => File.ReadAllText(Path.Combine(WebDirectory, "Components", file));

    /// <summary>The relative luminance of WCAG 2.x for a token that holds a six-digit colour.</summary>
    private static double Luminance(string token)
    {
        var match = Regex.Match(AppStyles, $@"--ev-{Regex.Escape(token)}: #([0-9a-f]{{6}});");
        match.Success.ShouldBeTrue($"app.css defines no six-digit colour --ev-{token}.");

        double Channel(int start)
        {
            var value = int.Parse(match.Groups[1].Value.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
    }

    /// <summary>The colours written out in the values of <paramref name="css"/>, comments and strings aside.</summary>
    private static string[] ColoursIn(string css)
        => Declaration().Matches(CommentOrString().Replace(css, " "))
            .SelectMany(declaration => ColourLiteral.Matches(declaration.Groups["value"].Value))
            .Select(match => match.Value)
            .ToArray();

    /// <summary>
    /// CSS's named colours. .NET knows them all, but spells them with "Gray" only; its system colours and
    /// Transparent are left out.
    /// </summary>
    private static IEnumerable<string> ColourNames()
        => Enum.GetValues<KnownColor>()
            .Where(known => known != KnownColor.Transparent && !Color.FromKnownColor(known).IsSystemColor)
            .SelectMany(known => new[] { known.ToString(), known.ToString().Replace("Gray", "Grey", StringComparison.Ordinal) })
            .Distinct();

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Envanex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Envanex.slnx was not found above the test's own directory.");
    }

    [GeneratedRegex(@":root \{[^}]*\}")]
    private static partial Regex TokenBlock();

    [GeneratedRegex(@"/\*.*?\*/|""[^""]*""", RegexOptions.Singleline)]
    private static partial Regex CommentOrString();

    [GeneratedRegex(@":(?<value>[^:;{}]*)[;}]")]
    private static partial Regex Declaration();

    [GeneratedRegex(@"^\s*(?<name>--ev-[a-z-]+):", RegexOptions.Multiline)]
    private static partial Regex TokenDefinition();

    [GeneratedRegex(@"var\((?<name>--ev-[a-z-]+)\)")]
    private static partial Regex TokenUse();

    [GeneratedRegex(@"url\(""(?<path>[^""]+)""\)")]
    private static partial Regex StyleUrl();

    [GeneratedRegex(@"<link rel=""preload"" href=""(?<path>[^""]+)"" as=""font""")]
    private static partial Regex Preload();

    [GeneratedRegex(@"<meta name=""theme-color"" content=""(?<colour>[^""]+)""")]
    private static partial Regex ThemeColour();
}
