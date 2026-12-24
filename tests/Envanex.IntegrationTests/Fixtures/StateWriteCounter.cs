using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// A test-only startup filter whose middleware, at the start of a request carrying
/// <see cref="RequestHeader"/>, subscribes to that request's <see cref="AuthenticationStateProvider"/>
/// and counts its <see cref="AuthenticationStateProvider.AuthenticationStateChanged"/> notifications
/// under the header's value.
/// </summary>
/// <remarks>
/// The test chooses the value and sends it, so a count belongs to one request only.
/// </remarks>
internal sealed class StateWriteCounter : IStartupFilter
{
    public const string RequestHeader = "X-Session-Test-Request";

    private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

    /// <summary>The notifications counted for <paramref name="requestId"/> so far.</summary>
    public int CountFor(string requestId)
    {
        ArgumentNullException.ThrowIfNull(requestId);

        return _counts.TryGetValue(requestId, out var count) ? count : 0;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                var requestId = context.Request.Headers[RequestHeader].ToString();

                if (requestId.Length > 0)
                {
                    var provider = context.RequestServices.GetRequiredService<AuthenticationStateProvider>();

                    provider.AuthenticationStateChanged += _ => _counts.AddOrUpdate(requestId, 1, (_, count) => count + 1);
                }

                await nextMiddleware(context);
            });

            next(app);
        };
    }
}
