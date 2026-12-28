using Envanex.Application.Products.Queries;
using Envanex.Domain.Aggregates.Products;
using Envanex.Domain.Aggregates.UnitOfMeasures;
using Envanex.Domain.ValueObjects;
using Envanex.Infrastructure.Persistence.Repositories;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace Envanex.IntegrationTests.Persistence;

/// <summary>
/// How the database compares texts (ADR 0011): names by the Turkish alphabet, codes as they are kept, and a
/// search that does not ask its reader for the right keyboard.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class TurkishTextTests : IAsyncLifetime
{
    private const string NamesCollation = "Turkish_100_CI_AS";
    private const string CodesCollation = "Latin1_General_100_CI_AS";

    // In the order that a Turkish dictionary has them. By Latin rules "Çelik" would stand before "Civata", and
    // "ısı" after "İğne".
    private static readonly string[] Names =
    [
        "Akü", "Bidon", "Cam", "Civata", "Çelik halat", "Dal", "Gres", "IRGAT", "ısı bandı", "İğne", "izole bant",
        "Jant", "Oluk", "Ön panel", "Öz", "Pul", "Somun", "Şerit", "Tel", "Uç", "Üstüpü", "Vana",
        "Yaga", "Yağ", "Yaha",
    ];

    private readonly SqlServerFixture _fixture;

    public TurkishTextTests(SqlServerFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();

        await using var context = _fixture.CreateDbContext();
        var piece = UnitOfMeasure.Create("ADT", "adet", null, 1m).Value;
        context.UnitOfMeasures.Add(piece);

        // The codes run the other way, so the order of the names cannot come from them.
        context.Products.AddRange(Names.Select((name, index) => Create($"NAME{Names.Length - index:00}", name, piece)));
        context.Products.AddRange(
            Create("VIDA-8", "Paslanmaz", piece),
            Create("KBL-KIRMIZI", "Kablo", piece),
            Create("CVT-M10X60", "Altıköşe cıvata M10×60", piece));

        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NamesInAnOrder_ShouldFollowTheTurkishAlphabet(bool descending)
    {
        var page = await ReadAsync(new GetProductListQuery { Search = "NAME", SortBy = ProductSortField.Name, Descending = descending, Skip = 0, Take = 100 });

        page.ShouldBe(descending ? Names.Reverse() : Names);
    }

    // The same word from a Turkish keyboard, from another one, and with the capitals locked on either of them.
    [Theory]
    [InlineData("çelik", "Çelik halat")]
    [InlineData("ÇELİK", "Çelik halat")]
    [InlineData("celik", "Çelik halat")]
    [InlineData("CELIK", "Çelik halat")]
    [InlineData("izole", "izole bant")]
    [InlineData("İZOLE", "izole bant")]
    [InlineData("IZOLE", "izole bant")]
    [InlineData("cıvata", "Altıköşe cıvata M10×60 | Civata")]
    [InlineData("civata", "Altıköşe cıvata M10×60 | Civata")]
    [InlineData("CIVATA", "Altıköşe cıvata M10×60 | Civata")]
    [InlineData("CİVATA", "Altıköşe cıvata M10×60 | Civata")]
    [InlineData("vida-8", "Paslanmaz")]
    [InlineData("VİDA-8", "Paslanmaz")]
    [InlineData("vıda-8", "Paslanmaz")]
    [InlineData("kırmızı", "Kablo")]
    [InlineData("kirmizi", "Kablo")]
    [InlineData("celık halad", "")]
    public async Task ASearch_ShouldFindAWordHoweverItsLettersWereTyped(string search, string names)
    {
        var page = await ReadAsync(new GetProductListQuery { Search = search, SortBy = ProductSortField.Name, Skip = 0, Take = 100 });

        string.Join(" | ", page).ShouldBe(names);
    }

    // A code is kept in capitals by the rules that every culture shares, where the capital of i is I. Turkish rules on
    // the column would hide it from anyone who asks for it in small letters, and only the codes that have an i in them.
    [Fact]
    public async Task ACode_ShouldBeFoundInSmallLetters()
    {
        await using var context = _fixture.CreateDbContext();

        (await context.Products.Where(product => product.Code == "vida-8").Select(product => product.Code).SingleAsync()).ShouldBe("VIDA-8");
    }

    // A column that names no collation takes the default of its database, which is not the same everywhere. A new column
    // fails this test until someone has decided which of the two it needs.
    [Fact]
    public async Task EveryTextColumn_ShouldNameItsCollation()
    {
        await using var context = _fixture.CreateDbContext();
        var tables = context.Model.GetEntityTypes().Select(type => type.GetTableName()).ToArray();

        var columns = await context.Database
            .SqlQueryRaw<string>(
                """
                -- COLLATE DATABASE_DEFAULT: the catalog's own texts need not have one collation, and joining two of them
                -- whose collations differ is an error.
                SELECT CONCAT(
                    OBJECT_NAME(object_id) COLLATE DATABASE_DEFAULT, '.',
                    name COLLATE DATABASE_DEFAULT, ' ',
                    collation_name COLLATE DATABASE_DEFAULT) AS Value
                FROM sys.columns
                WHERE collation_name IS NOT NULL AND OBJECT_SCHEMA_NAME(object_id) = 'dbo'
                """)
            .ToListAsync();

        columns.Where(column => tables.Contains(column.Split('.')[0])).ShouldBe(
            [
                $"Products.Code {CodesCollation}",
                $"Products.Name {NamesCollation}",
                $"Products.ListPrice_Currency {CodesCollation}",
                $"UnitOfMeasures.Code {CodesCollation}",
                $"UnitOfMeasures.Name {NamesCollation}",
                $"Warehouses.Code {CodesCollation}",
                $"Warehouses.Name {NamesCollation}",
            ],
            ignoreOrder: true);
    }

    private static Product Create(string code, string name, UnitOfMeasure unit)
        => Product.Create(code, name, unit.Id, Money.Of(1m, Currency.TRY).Value, Quantity.Of(1m).Value).Value;

    private async Task<IEnumerable<string>> ReadAsync(GetProductListQuery query)
    {
        await using var context = _fixture.CreateDbContext();
        var page = await new ProductReadRepository(context).GetPageAsync(query);
        page.TotalCount.ShouldBe(page.Items.Count);

        return page.Items.Select(product => product.Name);
    }
}
