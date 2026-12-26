using Deque.AxeCore.Commons;
using Microsoft.Playwright;
using Shouldly;

namespace Envanex.BrowserTests;

/// <summary>
/// axe-core, which finds the faults against WCAG 2.2, levels A and AA, that a program can find. The contrast of
/// every text, as it is rendered, is among them.
/// </summary>
internal static class Axe
{
    private static readonly string Script = new BundledAxeScriptProvider().GetScript();

    public static async Task ShouldFindNothingAsync(IPage page)
    {
        await page.EvaluateAsync(Script);

        var faults = await page.EvaluateAsync<string[]>(
            """
            async () => {
                const levels = ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa", "wcag22aa"];

                // Without this, axe asks for every style sheet once more, for a rule that is not among these.
                const preload = { assets: ["media"] };
                const { violations } = await axe.run(document, { runOnly: levels, preload });

                return violations.flatMap(rule => rule.nodes.map(node => `${rule.id}, ${node.target}: ${node.failureSummary}`));
            }
            """);

        faults.ShouldBeEmpty(page.Url);
    }
}
