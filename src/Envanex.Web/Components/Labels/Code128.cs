using System.Globalization;
using System.Text;

namespace Envanex.Web.Components.Labels;

/// <summary>
/// A text as a Code 128 barcode, in code set B: the printable ASCII characters, and among them the digits,
/// capitals and hyphens that product codes are made of.
/// </summary>
/// <param name="Path">The bars as SVG path data, one unit wide for each module and one unit high.</param>
/// <param name="Width">The width of the whole barcode in modules, without the quiet zones beside it.</param>
public sealed record Code128(string Path, int Width)
{
    private const int StartB = 104;
    private const int Stop = 106;

    /// <summary>The widths of each symbol's bars and spaces in turn, a bar first, by the symbol's value.</summary>
    private static readonly string[] Symbols =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
        "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
        "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
        "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
        "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
        "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
        "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
        "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    /// <summary>
    /// The barcode of <paramref name="text"/>, or null when the text is empty or holds a character that
    /// code set B does not have, such as Ç.
    /// </summary>
    public static Code128? TryCreate(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length == 0 || text.Any(character => character is < ' ' or > '~'))
        {
            return null;
        }

        var values = text.Select(character => character - ' ').ToArray();
        var check = (StartB + values.Select((value, index) => value * (index + 1)).Sum()) % 103;

        var path = new StringBuilder();
        var position = 0;

        foreach (var symbol in values.Prepend(StartB).Append(check).Append(Stop).Select(value => Symbols[value]))
        {
            for (var i = 0; i < symbol.Length; i++)
            {
                var width = symbol[i] - '0';

                if (i % 2 == 0)
                {
                    path.Append(CultureInfo.InvariantCulture, $"M{position} 0h{width}v1h-{width}z");
                }

                position += width;
            }
        }

        return new Code128(path.ToString(), position);
    }
}
