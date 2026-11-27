using Envanex.Application.Abstractions.Authentication;
using Envanex.Infrastructure.Identity;
using Envanex.Web.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// A host whose clock, session-store reads and logs the test controls: the shared session host
/// (<see cref="SqlServerFixture.GetSessionHostAsync"/>), or a host of a case's own.
/// </summary>
/// <remarks>
/// Rules for classes on the shared session host, from the PR 7a plan: <c>InitializeAsync</c> calls
/// <see cref="ResetAsync"/>; each class ensures its own users and roles under emails unique to it;
/// each lockout case uses a user of its own; every instant comes from <see cref="Clock"/> and every
/// span from <see cref="Options"/>; assertions on reads filter on the test's own user; and the clock
/// only moves forward, by whole seconds unless a case says otherwise, with a case that leaves it at a
/// fractional second advancing it to the next whole second in <c>finally</c>.
/// </remarks>
internal sealed class SessionTestHost : IAsyncDisposable
{
    private readonly EnvanexWebApplicationFactory _baseFactory;

    private SessionTestHost(
        EnvanexWebApplicationFactory baseFactory,
        WebApplicationFactory<Program> factory,
        FakeTimeProvider clock,
        SessionTimeProvider timeProvider,
        SessionReaderControl reader,
        CapturingLoggerProvider logs,
        EnvanexSessionOptions options)
    {
        _baseFactory = baseFactory;
        Factory = factory;
        Clock = clock;
        TimeProvider = timeProvider;
        Reader = reader;
        Logs = logs;
        Options = options;
    }

    public WebApplicationFactory<Program> Factory { get; }

    public FakeTimeProvider Clock { get; }

    /// <summary>The registered <see cref="System.TimeProvider"/>.</summary>
    public SessionTimeProvider TimeProvider { get; }

    public SessionReaderControl Reader { get; }

    public CapturingLoggerProvider Logs { get; }

    /// <summary>The host's resolved <c>IOptions&lt;EnvanexSessionOptions&gt;.Value</c>.</summary>
    public EnvanexSessionOptions Options { get; }

    /// <summary>
    /// <c>new EnvanexWebApplicationFactory(connectionString)</c> with the clock, the session-store
    /// reader and the logger provider replaced, booted before it is returned.
    /// </summary>
    public static async Task<SessionTestHost> StartAsync(string connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);

        var clock = new FakeTimeProvider(SessionTimes.FloorToSecond(DateTimeOffset.UtcNow));
        var timeProvider = new SessionTimeProvider(clock);
        var reader = new SessionReaderControl(clock);
        var logs = new CapturingLoggerProvider();
        var baseFactory = new EnvanexWebApplicationFactory(connectionString);
        WebApplicationFactory<Program>? factory = null;

        try
        {
            factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(timeProvider);

                services.RemoveAll<ISessionStateReader>();
                services.AddScoped<SessionStateReader>();
                services.AddScoped<ISessionStateReader>(provider =>
                    new ControllableSessionStateReader(provider.GetRequiredService<SessionStateReader>(), reader));

                services.AddSingleton<ILoggerProvider>(logs);

                // The throwing endpoint the exception handler's re-execution case requests.
                services.AddControllers().AddApplicationPart(typeof(SessionTestThrowController).Assembly);
            }));

            // Boots the host, seeding included, so that no test pays for it or races it.
            _ = factory.Server;

            var options = factory.Services.GetRequiredService<IOptions<EnvanexSessionOptions>>().Value;

            return new SessionTestHost(baseFactory, factory, clock, timeProvider, reader, logs, options);
        }
        catch
        {
            if (factory is not null)
            {
                await factory.DisposeAsync();
            }

            await baseFactory.DisposeAsync();
            logs.Dispose();
            throw;
        }
    }

    /// <summary>
    /// In this order: <see cref="SessionTimeProvider.Disarm"/>, <see cref="SessionReaderControl.ResetAsync"/>,
    /// <see cref="CapturingLoggerProvider.Clear"/>. Disarming first releases any blocked clock read
    /// before the reader's holds are released and awaited.
    /// </summary>
    public async Task ResetAsync()
    {
        TimeProvider.Disarm();
        await Reader.ResetAsync();
        Logs.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        // Nothing blocked or held may outlive the host it blocks.
        TimeProvider.Disarm();
        await Reader.ResetAsync();

        await Factory.DisposeAsync();
        await _baseFactory.DisposeAsync();
        Logs.Dispose();
    }
}
