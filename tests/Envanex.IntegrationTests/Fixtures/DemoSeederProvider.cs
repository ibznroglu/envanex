using Envanex.Infrastructure;
using Envanex.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Envanex.IntegrationTests.Fixtures;

/// <summary>
/// The root provider a host's boot hands <see cref="DemoAccountSeeder.SeedAsync"/>, built from
/// <c>AddInfrastructure</c> and the <c>Demo</c> settings a test chooses. Calling
/// <see cref="DemoAccountSeeder.SeedAsync"/> on it is what the next boot with those settings does.
/// </summary>
internal static class DemoSeederProvider
{
    /// <summary>
    /// A provider with the given <c>Demo</c> settings. With a <paramref name="failure"/>,
    /// <see cref="FailingDemoUserManager"/> replaces <see cref="UserManager{TUser}"/> and the failure
    /// is a singleton, so a test can disarm it and call again on the same provider.
    /// </summary>
    public static ServiceProvider Build(
        string connectionString,
        bool enabled,
        string email,
        string password,
        DemoSeederFailure? failure = null)
    {
        ArgumentNullException.ThrowIfNull(connectionString);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EnvanexDb"] = connectionString,
                ["Jwt:Issuer"] = "https://envanex.local",
                ["Jwt:Audience"] = "envanex-api",
                ["Jwt:SigningKey"] = EnvanexWebApplicationFactory.TestSigningKey,
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenIdleDays"] = "7",
                ["Jwt:RefreshTokenAbsoluteDays"] = "30",
                ["Demo:Enabled"] = enabled ? "true" : "false",
                ["Demo:Email"] = email,
                ["Demo:Password"] = password,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

        if (failure is not null)
        {
            services.AddSingleton(failure);

            // After AddInfrastructure, so this registration is the one the container resolves.
            services.AddScoped<UserManager<EnvanexUser>, FailingDemoUserManager>();
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
