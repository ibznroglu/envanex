using System.Globalization;

namespace Envanex.Web.Components.Products;

/// <summary>How the pages write a product's numbers: in Turkish, whatever the host's culture is.</summary>
/// <remarks>
/// The separators are written here rather than read from a culture. The thread's culture depends on the
/// host, and a host in invariant globalization mode has no Turkish one to ask for.
/// </remarks>
public static class ProductText
{
    private const char NoBreakSpace = '\u00a0';

    private static readonly NumberFormatInfo Turkish = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
    };

    /// <summary>An amount of money without its currency: two decimal places, and up to four when it has them.</summary>
    public static string Amount(decimal amount) => amount.ToString("#,##0.00##", Turkish);

    /// <summary>A quantity, with the decimal places that it has.</summary>
    public static string Quantity(decimal quantity) => quantity.ToString("#,##0.######", Turkish);

    /// <summary>A number of things.</summary>
    public static string Count(int count) => count.ToString("#,##0", Turkish);

    /// <summary>What stands after an amount in this currency.</summary>
    public static string CurrencySign(string currencyCode) => currencyCode switch
    {
        "TRY" => "TL",
        "USD" => "$",
        "EUR" => "€",
        _ => currencyCode,
    };

    /// <summary>A currency's name, where it stands on its own.</summary>
    public static string CurrencyName(string currencyCode) => currencyCode switch
    {
        "TRY" => "Türk lirası",
        "USD" => "Dolar",
        "EUR" => "Euro",
        _ => currencyCode,
    };

    /// <summary>An amount with its currency, never split over two lines.</summary>
    public static string Price(decimal amount, string currencyCode)
        => $"{Amount(amount)}{NoBreakSpace}{CurrencySign(currencyCode)}";
}
