using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Envanex.Application.Authentication;
using Envanex.Application.Products.Queries;
using Envanex.Infrastructure.Persistence.Repositories;
using Envanex.IntegrationTests.Fixtures;
using Envanex.Web.Components.Products;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace Envanex.IntegrationTests.Persistence;

/// <summary>
/// The product list over more products than its pages hold: how the database finds a page, and what the last page
/// tells its reader.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed partial class ProductListVolumeTests : IClassFixture<LargeCatalogue>
{
    private const string TestEmail = "product-list-volume@envanex.test";
    private const string TestPassword = "Envanex-Test-Parola-1";

    private readonly SqlServerFixture _fixture;

    public ProductListVolumeTests(SqlServerFixture fixture, LargeCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        ArgumentNullException.ThrowIfNull(catalogue);
        _fixture = fixture;
    }

    // Without an index the server sorts the names of all products for one page. An index has two ends, so it serves both
    // directions, but only while the code, which settles equal names, goes the same way as the name.
    [Fact]
    public async Task APageByName_ShouldBeReadFromItsIndex_InBothDirections()
    {
        const string nameIndex = "Index Scan [IX_Products_Name_Code]";
        var byName = new GetProductListQuery { SortBy = ProductSortField.Name, Skip = 0, Take = 20 };

        var ascending = await PlanAsync(byName);
        ascending.ShouldContain(nameIndex);
        ascending.ShouldNotContain("Sort");

        var descending = await PlanAsync(byName with { Descending = true });
        descending.ShouldContain(nameIndex);
        descending.ShouldNotContain("Sort");

        // Control: a page in an order without an index is sorted, and the plan shows it.
        (await PlanAsync(byName with { SortBy = ProductSortField.ReorderPoint })).ShouldContain("Sort");
    }

    [Fact]
    public async Task TheLastPage_ShouldSayThatTheListEndsThere()
    {
        var services = _fixture.WebApplicationFactory.Services;
        await IdentitySeeder.EnsureRoleAsync(services, EnvanexRoles.Viewer);
        await IdentitySeeder.EnsureUserAsync(services, TestEmail, TestPassword);
        await IdentitySeeder.EnsureUserInRoleAsync(services, TestEmail, EnvanexRoles.Viewer);
        using var client = await CookieAuthHelper.SignInAsync(_fixture.WebApplicationFactory, TestEmail, TestPassword);

        var last = WebUtility.HtmlDecode(await client.GetStringAsync("/?page=501"));
        var lastButOne = WebUtility.HtmlDecode(await client.GetStringAsync("/?page=500"));
        var lastOfTheActive = WebUtility.HtmlDecode(await client.GetStringAsync("/?status=active&page=501"));

        ProductListAddress.MaxProducts.ShouldBe(10_020);
        last.ShouldContain("12.000 ürün<");
        last.ShouldContain("10.001–10.020 arası, 12.000 üründen");
        last.ShouldContain("Liste burada bitiyor. Kalan 1.980 ürünü arayarak ya da filtreleyerek bulabilirsiniz.");
        PageNumbers(last).ShouldBe("497 498 499 500 [501]");
        NextPage().Match(last).Value.ShouldContain(" disabled");

        lastButOne.ShouldNotContain("Liste burada bitiyor");
        PageNumbers(lastButOne).ShouldBe("497 498 499 [500] 501");
        NextPage().Match(lastButOne).Value.ShouldNotContain(" disabled");

        // The active products end exactly where the pages end, so there is nothing to say.
        lastOfTheActive.ShouldContain("10.001–10.020 arası, 10.020 üründen");
        lastOfTheActive.ShouldNotContain("Liste burada bitiyor");
    }

    // The numbers in the pager, with brackets round the one that is marked as the current page.
    private static string PageNumbers(string body) => string.Join(' ', PageNumber().Matches(body).Select(match =>
        match.Value.Contains("aria-current=\"page\"", StringComparison.Ordinal) ? $"[{match.Groups["number"].Value}]" : match.Groups["number"].Value));

    // The steps of the plan that the server has used for the page, each with the index that it reads. How much the server
    // reads would say less: that takes in the count of all products, and it changes with what other tests have left behind.
    private async Task<List<string>> PlanAsync(GetProductListQuery query)
    {
        await using var context = _fixture.CreateDbContext();
        (await new ProductReadRepository(context).GetPageAsync(query)).Items.Count.ShouldBe(query.Take);

        var plan = await context.Database
            .SqlQueryRaw<string>(
                """
                SELECT TOP (1) CAST(cached.query_plan AS nvarchar(max)) AS Value
                FROM sys.dm_exec_query_stats AS run
                CROSS APPLY sys.dm_exec_sql_text(run.sql_handle) AS sent
                CROSS APPLY sys.dm_exec_query_plan(run.plan_handle) AS cached
                WHERE sent.text LIKE '%FROM [[]Products]%FETCH NEXT%'
                ORDER BY run.last_execution_time DESC
                """)
            .SingleAsync();

        XNamespace showplan = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";

        return [.. XDocument.Parse(plan).Descendants(showplan + "RelOp").Select(step =>
        {
            var index = step.Elements().Elements(showplan + "Object").Attributes("Index").FirstOrDefault()?.Value;

            return $"{step.Attribute("PhysicalOp")?.Value} {index}".TrimEnd();
        })];
    }

    [GeneratedRegex("<button[^>]*class=\"rz-pager-page [^>]*>\\s*(?<number>[0-9]+)\\s*</button>")]
    private static partial Regex PageNumber();

    [GeneratedRegex("<button[^>]*class=\"rz-pager-next [^>]*>")]
    private static partial Regex NextPage();
}

/// <summary>12,000 products, 10,020 of them active, made once for the tests of this class and taken away after them.</summary>
public sealed class LargeCatalogue : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public LargeCatalogue(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();

        await using var context = _fixture.CreateDbContext();
        await context.Database.ExecuteSqlRawAsync(
            """
            DECLARE @unit uniqueidentifier = NEWID();

            INSERT INTO UnitOfMeasures (Id, Code, Name, ConversionFactor, IsActive) VALUES (@unit, 'ADT', 'adet', 1, 1);

            INSERT INTO Products (Id, Code, Name, UnitOfMeasureId, ReorderPoint, IsActive, ListPrice_Amount, ListPrice_Currency)
            SELECT NEWID(), CONCAT('VOL-', 100000 + value), CONCAT(N'Paslanmaz çelik cıvata, no ', 100000 + (value * 7919) % 12000), @unit, value % 50, IIF(value <= 10020, 1, 0), value % 997, 'TRY'
            FROM GENERATE_SERIES(1, 12000);

            -- What the server has kept from the tests before these does not fit so many products: how many rows and units
            -- there are, and the plans that it made for them.
            UPDATE STATISTICS UnitOfMeasures;
            UPDATE STATISTICS Products;
            EXEC sp_recompile N'Products';
            """);
    }

    public Task DisposeAsync() => _fixture.ResetAsync();
}
