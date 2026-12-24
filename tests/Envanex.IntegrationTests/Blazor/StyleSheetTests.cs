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

    [Fact]
    public void Colours_ShouldBeWrittenOnlyAsTokens()
    {
        var tokens = TokenBlock().Match(AppStyles);
        tokens.Success.ShouldBeTrue("app.css has no :root block, so this test would check nothing.");
        ColourLiteral().Count(tokens.Value).ShouldBeGreaterThan(10, "Control: the pattern must see the tokens' own colours.");

        ColourLiteral().Matches(AppStyles.Remove(tokens.Index, tokens.Length)).Select(match => match.Value)
            .ShouldBeEmpty("app.css writes a colour outside its :root block.");

        var componentStyles = Directory.GetFiles(Path.Combine(WebDirectory, "Components"), "*.razor.css", SearchOption.AllDirectories);
        componentStyles.ShouldNotBeEmpty("Control: no component stylesheet was found.");

        foreach (var file in componentStyles)
        {
            ColourLiteral().Matches(File.ReadAllText(file)).Select(match => match.Value)
                .ShouldBeEmpty($"{Path.GetFileName(file)} writes a colour of its own instead of a token.");
        }
    }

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
    public void Fonts_ShouldExistAndIncludeTheOneThatEveryPagePreloads()
    {
        var urls = StyleUrl().Matches(AppStyles).Select(match => match.Groups["path"].Value).ToArray();

        urls.ShouldNotBeEmpty("Control: app.css loads its fonts by url().");
        urls.Where(url => !File.Exists(Path.Combine(WebDirectory, "wwwroot", url))).ShouldBeEmpty();

        // A preload of any other address downloads a file that no page uses.
        var preload = Preload().Match(File.ReadAllText(Path.Combine(WebDirectory, "Components", "App.razor")));
        preload.Success.ShouldBeTrue("App.razor preloads no font.");
        urls.ShouldContain(preload.Groups["path"].Value);
    }

    // WCAG 2.2, 1.4.3 for text and 1.4.11 for the parts of a control. The visual decisions of
    // 2026-11-07 computed the contrast of the drawings; this computes it from the values that ship.
    [Theory]
    [InlineData("text", "page", 4.5)]
    [InlineData("text", "surface", 4.5)]
    [InlineData("text-title", "page", 4.5)]
    [InlineData("text-secondary", "page", 4.5)]
    [InlineData("text-secondary", "surface", 4.5)]
    [InlineData("text-secondary", "surface-muted", 4.5)]
    [InlineData("primary", "surface", 4.5)]
    [InlineData("primary", "page", 4.5)]
    [InlineData("on-primary", "primary", 4.5)]
    [InlineData("on-primary", "primary-hover", 4.5)]
    [InlineData("on-primary", "primary-active", 4.5)]
    [InlineData("primary-hover", "primary-tint", 4.5)]
    [InlineData("success", "success-tint", 4.5)]
    [InlineData("danger", "danger-tint", 4.5)]
    [InlineData("warning", "warning-tint", 4.5)]
    [InlineData("demo", "demo-tint", 4.5)]
    [InlineData("border-strong", "surface", 3.0)]
    [InlineData("danger-border", "danger-tint", 3.0)]
    [InlineData("warning-border", "warning-tint", 3.0)]
    public void Tokens_ThatMeet_ShouldHaveEnoughContrast(string foreground, string background, double minimum)
    {
        var (first, second) = (Luminance(foreground), Luminance(background));

        ((Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05))
            .ShouldBeGreaterThanOrEqualTo(minimum, $"--ev-{foreground} on --ev-{background} is too faint.");
    }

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

    // Hexadecimal and functional colours, and the two names that a stylesheet reaches for first.
    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|\b(rgb|hsl)a?\(|(?<=[\s:])(white|black)(?=[\s;])")]
    private static partial Regex ColourLiteral();

    [GeneratedRegex(@"^\s*(?<name>--ev-[a-z-]+):", RegexOptions.Multiline)]
    private static partial Regex TokenDefinition();

    [GeneratedRegex(@"var\((?<name>--ev-[a-z-]+)\)")]
    private static partial Regex TokenUse();

    [GeneratedRegex(@"url\(""(?<path>[^""]+)""\)")]
    private static partial Regex StyleUrl();

    [GeneratedRegex(@"<link rel=""preload"" href=""(?<path>[^""]+)"" as=""font""")]
    private static partial Regex Preload();
}
