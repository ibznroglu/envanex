using System.Globalization;
using Envanex.Web.Components.Products;
using Shouldly;

namespace Envanex.IntegrationTests.Blazor;

/// <summary>How the pages write a product's numbers, on a host of any culture.</summary>
public sealed class ProductTextTests
{
    [Theory]
    [InlineData("3290", "3.290,00")]
    [InlineData("0.0185", "0,0185")]
    [InlineData("1.125", "1,125")]
    [InlineData("0", "0,00")]
    [InlineData("99999999999999.9999", "99.999.999.999.999,9999")]
    public void Amount_ShouldHaveTwoDecimalPlacesOrAsManyAsItNeeds(string amount, string text)
        => InEveryCulture(() => ProductText.Amount(Parse(amount)).ShouldBe(text));

    [Theory]
    [InlineData("40.000000", "40")]
    [InlineData("75.5", "75,5")]
    [InlineData("1500", "1.500")]
    [InlineData("0.000001", "0,000001")]
    public void Quantity_ShouldHaveOnlyTheDecimalPlacesThatItNeeds(string quantity, string text)
        => InEveryCulture(() => ProductText.Quantity(Parse(quantity)).ShouldBe(text));

    [Theory]
    [InlineData("TRY", "6,85\u00a0TL")]
    [InlineData("USD", "6,85\u00a0$")]
    [InlineData("EUR", "6,85\u00a0€")]
    public void Price_ShouldKeepItsCurrencyOnItsLine(string currency, string text)
        => ProductText.Price(6.85m, currency).ShouldBe(text);

    private static decimal Parse(string number) => decimal.Parse(number, CultureInfo.InvariantCulture);

    private static void InEveryCulture(Action check)
    {
        var before = CultureInfo.CurrentCulture;

        try
        {
            foreach (var name in new[] { "tr-TR", "en-US", "" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                check();
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
