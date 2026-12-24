namespace Envanex.Infrastructure.Identity;

/// <summary>
/// The bound shape of the <c>Demo</c> configuration section, which <see cref="DemoAccountSeeder"/>
/// applies at every boot: with <see cref="Enabled"/> true the read-only demo account exists, and with
/// it false every account that carries <see cref="DemoAccountMarker"/> is deleted.
/// </summary>
/// <remarks>
/// The password is never committed. <c>appsettings.json</c> ships it empty and it follows the JWT
/// signing key's path: user-secrets locally, App Service configuration in production.
/// </remarks>
public sealed class DemoAccountOptions
{
    public const string SectionName = "Demo";

    public bool Enabled { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
