using Envanex.Infrastructure.Persistence;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Envanex.BrowserTests;

/// <summary>The site on a real port, with a watcher in every circuit and on its database.</summary>
internal sealed class Site : IAsyncDisposable
{
    private readonly EnvanexWebApplicationFactory _baseFactory;
    private readonly WebApplicationFactory<Program> _factory;

    private Site(EnvanexWebApplicationFactory baseFactory, WebApplicationFactory<Program> factory, CircuitLog circuits, WatchedDatabase database)
    {
        _baseFactory = baseFactory;
        _factory = factory;
        Circuits = circuits;
        Database = database;
    }

    public string Address => _factory.ClientOptions.BaseAddress.ToString();

    public IServiceProvider Services => _factory.Services;

    /// <summary>The circuits that browsers have opened here.</summary>
    public CircuitLog Circuits { get; }

    public WatchedDatabase Database { get; }

    public static Site Start(string connectionString, IReadOnlyDictionary<string, string?> settings)
    {
        var circuits = new CircuitLog();
        var database = new WatchedDatabase();
        var baseFactory = new EnvanexWebApplicationFactory(connectionString, "Testing", settings);
        var factory = baseFactory.WithWebHostBuilder(builder => builder
            // Only Development serves the scripts and styles from where the build leaves them.
            .UseStaticWebAssets()

            // Any free port. Not through UseKestrel(0): a factory that is made from another one loses the number.
            .UseUrls("http://127.0.0.1:0")
            .ConfigureTestServices(services => services
                .AddSingleton(circuits)
                .AddScoped<CircuitHandler, WatchedCircuit>()
                .ConfigureDbContext<EnvanexDbContext>(options => options.AddInterceptors(database))));

        factory.UseKestrel();
        factory.StartServer();

        return new Site(baseFactory, factory, circuits, database);
    }

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _baseFactory.DisposeAsync();
    }
}
