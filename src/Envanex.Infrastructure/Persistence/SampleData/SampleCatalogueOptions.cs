namespace Envanex.Infrastructure.Persistence.SampleData;

/// <summary>
/// The bound shape of the <c>SampleCatalogue</c> configuration section, which
/// <see cref="SampleCatalogueSeeder"/> reads at every boot.
/// </summary>
public sealed class SampleCatalogueOptions
{
    public const string SectionName = "SampleCatalogue";

    public bool Enabled { get; set; }
}
