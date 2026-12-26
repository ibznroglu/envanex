namespace Envanex.BrowserTests;

/// <summary>Waits for something that happens on the server, where Playwright cannot wait for it.</summary>
internal static class Eventually
{
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(30);

    public static async Task ShouldBeTrueAsync(Func<bool> condition, string otherwise)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        var until = DateTimeOffset.UtcNow + Bound;

        while (!condition())
        {
            if (DateTimeOffset.UtcNow > until)
            {
                throw new TimeoutException($"{otherwise} Waited for {Bound.TotalSeconds} s.");
            }

            await timer.WaitForNextTickAsync();
        }
    }
}
