using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Authentication;
using Microsoft.Extensions.Configuration;
using Shouldly;

namespace Envanex.IntegrationTests.Configuration;

/// <summary>
/// The <c>Auth:Session</c> section that ships in <c>src/Envanex.Web/appsettings.json</c>, the code
/// defaults it must equal, the host that refuses an invalid value, and the test host that must run
/// with the shipped values.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class SessionAppSettingsTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private SessionTestHost _host = null!;

    public SessionAppSettingsTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    private static EnvanexSessionOptions ShippedOptions
    {
        get
        {
            var appSettingsPath = Path.Combine(
                FindSolutionDirectory(), "src", "Envanex.Web", "appsettings.json");

            File.Exists(appSettingsPath).ShouldBeTrue(
                $"appsettings.json not found at {appSettingsPath}; the walk-up may be broken.");

            var configuration = new ConfigurationBuilder()
                .AddJsonFile(appSettingsPath, optional: false)
                .Build();

            var section = configuration.GetSection(EnvanexSessionOptions.SectionName);

            section.Exists().ShouldBeTrue(
                $"The '{EnvanexSessionOptions.SectionName}' section is missing from {appSettingsPath}.");

            return section.Get<EnvanexSessionOptions>()!;
        }
    }

    public async Task InitializeAsync()
    {
        _host = await _fixture.GetSessionHostAsync();
        await _host.ResetAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void AppSettings_SessionSection_ShouldBindToTheCodeDefaults()
    {
        var shipped = ShippedOptions;
        var defaults = new EnvanexSessionOptions();

        shipped.RevalidationInterval.ShouldBe(defaults.RevalidationInterval);
        shipped.ValidationDeadline.ShouldBe(defaults.ValidationDeadline);
        shipped.IdleTimeout.ShouldBe(defaults.IdleTimeout);
        shipped.AbsoluteLifetime.ShouldBe(defaults.AbsoluteLifetime);
    }

    [Fact]
    public void AppSettings_SessionSection_ShouldShipTheDecidedValues()
    {
        // H17, the human's decision of 2026-11-13. Any later loosening of these values is a
        // separate human decision based on measurement.
        var shipped = ShippedOptions;

        shipped.RevalidationInterval.ShouldBe(TimeSpan.FromMinutes(15));
        shipped.ValidationDeadline.ShouldBe(TimeSpan.FromSeconds(15));
        shipped.IdleTimeout.ShouldBe(TimeSpan.FromHours(8));
        shipped.AbsoluteLifetime.ShouldBe(TimeSpan.FromHours(12));
    }

    [Fact]
    public async Task Host_WithAnInvalidSessionSetting_ShouldNotStart()
    {
        // The pinned interval as the deadline, so the deadline is not shorter than the interval
        // whatever the pinned values are.
        var key = $"{EnvanexSessionOptions.SectionName}:{nameof(EnvanexSessionOptions.ValidationDeadline)}";

        await using var factory = new EnvanexWebApplicationFactory(
            _fixture.ConnectionString,
            "Testing",
            new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                [key] = SessionSettingPins.RevalidationInterval,
            });

        var exception = Record.Exception(() => factory.CreateClient());

        exception.ShouldNotBeNull("The host started although its session deadline is not shorter than its interval.");

        var chain = ExceptionChain(exception).ToList();
        chain
            .OfType<InvalidOperationException>()
            .FirstOrDefault(candidate => candidate.Message.Contains(key, StringComparison.Ordinal))
            .ShouldNotBeNull(
                $"No InvalidOperationException naming {key} in the chain: "
                + string.Join(" -> ", chain.Select(link => link.GetType().FullName)));
    }

    [Fact]
    public void TestHost_SessionOptions_ShouldEqualTheShippedValues()
    {
        var shipped = ShippedOptions;

        _host.Options.RevalidationInterval.ShouldBe(shipped.RevalidationInterval);
        _host.Options.ValidationDeadline.ShouldBe(shipped.ValidationDeadline);
        _host.Options.IdleTimeout.ShouldBe(shipped.IdleTimeout);
        _host.Options.AbsoluteLifetime.ShouldBe(shipped.AbsoluteLifetime);
    }

    /// <summary>
    /// The exception and everything it wraps, depth first, following every inner exception of an
    /// <see cref="AggregateException"/> as well as <see cref="Exception.InnerException"/>.
    /// </summary>
    private static IEnumerable<Exception> ExceptionChain(Exception exception)
    {
        yield return exception;

        IEnumerable<Exception> inner = exception is AggregateException aggregate
            ? aggregate.InnerExceptions
            : exception.InnerException is null ? [] : [exception.InnerException];

        foreach (var link in inner.SelectMany(ExceptionChain))
        {
            yield return link;
        }
    }

    private static string FindSolutionDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (directory.GetFiles("Envanex.slnx").Length > 0
                || directory.GetFiles("Envanex.sln").Length > 0)
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "Envanex.sln or Envanex.slnx not found. The test must run from within the solution directory.");
    }
}
