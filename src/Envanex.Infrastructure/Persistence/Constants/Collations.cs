namespace Envanex.Infrastructure.Persistence.Constants;

/// <summary>
/// The rules by which the database compares and sorts text. Every text column names its own, so an answer
/// does not depend on the server that the database was created on (ADR 0011).
/// </summary>
internal static class Collations
{
    /// <summary>Names are Turkish words: ç comes after c and ı before i, and the capital of i is İ.</summary>
    public const string Names = "Turkish_100_CI_AS";

    /// <summary>
    /// Codes are not words. The domain keeps each one in the capitals of the invariant culture, where the
    /// capital of i is I, and this collation pairs the two in the same way. Under the Turkish one "vida-8"
    /// would not be VIDA-8.
    /// </summary>
    public const string Codes = "Latin1_General_100_CI_AS";

    /// <summary>
    /// A search leaves out the marks on the letters as well: ç is c, and ı, i, I and İ are one letter.
    /// </summary>
    public const string Search = "Latin1_General_100_CI_AI";
}
