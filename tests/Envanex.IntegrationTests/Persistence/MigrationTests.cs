using Envanex.Infrastructure.Persistence;
using Envanex.IntegrationTests.Fixtures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shouldly;

namespace Envanex.IntegrationTests.Persistence;

[Collection(DatabaseCollection.Name)]
public sealed class MigrationTests
{
    private readonly SqlServerFixture _fixture;

    public MigrationTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Migrations_ShouldApplyToCleanDatabase()
    {
        await using var context = _fixture.CreateDbContext();
        var pending = await context.Database.GetPendingMigrationsAsync();
        pending.ShouldBeEmpty();
    }

    // The migrations change columns that already hold products, and that the server has made statistics of by itself.
    // On the empty database of the other tests nothing would show that such a column cannot be changed.
    [Fact]
    public async Task Migrations_OnADatabaseInUse_ShouldApplyAndGoBackWithoutChangingARow()
    {
        var connectionString = new SqlConnectionStringBuilder(_fixture.ConnectionString) { InitialCatalog = "EnvanexInUse" }.ConnectionString;
        await using var context = new EnvanexDbContext(new DbContextOptionsBuilder<EnvanexDbContext>().UseSqlServer(connectionString).Options);
        var migrator = context.GetService<IMigrator>();

        try
        {
            await migrator.MigrateAsync("InitialSchema");
            await context.Database.ExecuteSqlRawAsync(
                """
                DECLARE @unit uniqueidentifier = NEWID();
                INSERT INTO UnitOfMeasures (Id, Code, Name, ConversionFactor, IsActive) VALUES (@unit, N'ÇFT', N'çift', 1, 1);
                INSERT INTO Products (Id, Code, Name, UnitOfMeasureId, ReorderPoint, IsActive, ListPrice_Amount, ListPrice_Currency)
                SELECT NEWID(), CONCAT(N'İZO-', value), CONCAT(N'Işıklı şerit ğüö ', value), @unit, value, 1, value, 'TRY'
                FROM GENERATE_SERIES(1, 100);
                """);
            await context.Database.ExecuteSqlRawAsync(
                "DECLARE @count int; SELECT @count = COUNT(*) FROM Products WHERE Name = N'Işıklı şerit' AND ListPrice_Currency = 'TRY' OPTION (RECOMPILE)");

            var before = await RowsAsync();
            var ownCollation = await NameCollationAsync();
            before.Count.ShouldBe(100);
            (await context.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sys.stats WHERE object_id = OBJECT_ID('Products') AND auto_created = 1")
                .SingleAsync()).ShouldBeGreaterThan(0, "Control: the server has made statistics of its own.");

            await migrator.MigrateAsync();

            (await NameCollationAsync()).ShouldBe("Turkish_100_CI_AS");
            (await RowsAsync()).ShouldBe(before);

            await migrator.MigrateAsync("InitialSchema");

            (await NameCollationAsync()).ShouldBe(ownCollation);
            (await RowsAsync()).ShouldBe(before);
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }

        Task<string> NameCollationAsync() => context.Database
            .SqlQueryRaw<string>("SELECT collation_name AS Value FROM sys.columns WHERE object_id = OBJECT_ID('Products') AND name = 'Name'")
            .SingleAsync();

        // With the version of each row, which changes whenever anything is written to it.
        async Task<List<(string Code, string Name, string Version)>> RowsAsync()
        {
            var rows = await context.Products
                .AsNoTracking()
                .OrderBy(product => product.Id)
                .Select(product => new { product.Code, product.Name, Version = EF.Property<byte[]>(product, "RowVersion") })
                .ToListAsync();

            return [.. rows.Select(row => (row.Code, row.Name, Convert.ToHexString(row.Version)))];
        }
    }
}
