using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Hosting;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// Pins the four <c>Auth:Session</c> keys on a test host, so that an environment variable or a
/// developer's user-secrets cannot change what the suite runs with.
/// </summary>
/// <remarks>
/// The values are the shipped ones, H17's, as appsettings.json holds them;
/// <c>TestHost_SessionOptions_ShouldEqualTheShippedValues</c> fails if they drift apart. The guard
/// test reads <see cref="RevalidationInterval"/> to build a deadline that is not shorter than it.
/// </remarks>
internal static class SessionSettingPins
{
    public const string RevalidationInterval = "00:15:00";

    public const string ValidationDeadline = "00:00:15";

    public const string IdleTimeout = "08:00:00";

    public const string AbsoluteLifetime = "12:00:00";

    /// <summary>
    /// <c>UseSetting</c> for the four <c>Auth:Session</c> keys at these values.
    /// </summary>
    public static void Apply(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting(Key(nameof(EnvanexSessionOptions.RevalidationInterval)), RevalidationInterval);
        builder.UseSetting(Key(nameof(EnvanexSessionOptions.ValidationDeadline)), ValidationDeadline);
        builder.UseSetting(Key(nameof(EnvanexSessionOptions.IdleTimeout)), IdleTimeout);
        builder.UseSetting(Key(nameof(EnvanexSessionOptions.AbsoluteLifetime)), AbsoluteLifetime);
    }

    private static string Key(string property) => $"{EnvanexSessionOptions.SectionName}:{property}";
}
