using System.Diagnostics.CodeAnalysis;

namespace Envanex.BrowserTests;

[CollectionDefinition(Name)]
[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Required by xUnit ICollectionFixture pattern")]
public sealed class BrowserCollection : ICollectionFixture<BrowserFixture>
{
    public const string Name = "Browser";
}
