# 0011 — Names in Turkish order, codes as they are kept

## Context

Until PR 7b3 no column named a collation. Every text was compared and sorted by
the default of its database, and a database takes over the default of its server
if nobody names one. On a new Azure SQL database that is
`SQL_Latin1_General_CP1_CI_AS`, and elsewhere it can be anything.

By those rules an order by name puts "Çelik" before "Civata", because ç counts
as a kind of c. A search for "izole" does not find "İzole bant", because i and İ
are different letters, and one for "celik" does not find "Çelik halat".

Turkish rules for every column are not the answer. In them the capital of i is İ,
and I is the capital of ı. The domain keeps a code in the capitals of the
invariant culture (ADR 0004), where the capital of i is I. By Turkish rules
"vida-8" is not VIDA-8. Whoever types a code in small letters would not find it if
there is an i in it.

It is decided before the first deploy, while there is no database that has to
stay in use. Later the same change would lock a filled table until its indexes
are built again.

## Decision

**Names are compared as Turkish words.** The names of products, units and
warehouses have the collation `Turkish_100_CI_AS`: ç after c, ı before i, and i
the same letter as İ.

**Codes are compared by the rules that they are written by.** Codes and
currencies have `Latin1_General_100_CI_AS`, where i and I are the same letter, as
they are for the domain.

**Every text column names its collation.** The database does not, so nothing
depends on the server that it was created on. A column that names none fails
`TurkishTextTests.EveryTextColumn_ShouldNameItsCollation`.

**The list's search passes over marks and capitals.** It compares both columns by
`Latin1_General_100_CI_AI`, in the query and not in the column. There "celik"
finds "Çelik", and ı, i, I and İ are one letter. Whoever searches may stand in a
warehouse with a hand terminal that has no Turkish letters.

## Alternatives

- **A Turkish collation for the whole database.** One line instead of seven, and
  a trap: in SQL Server the names of tables and columns follow the database's
  collation too, so `id` would no longer be `Id`. It would not change a column that
  exists. On Azure SQL it cannot be changed at all once the database is there.
- **A Turkish collation for the codes as well.** See Context.
- **A binary collation for the codes.** It compares fastest, and it sorts a hyphen
  like any other character. But a REST client that filters by "vida-8" finds
  VIDA-8 today, and would find nothing then.
- **A search by Turkish rules.** It would tell i from ı rightly, and find nothing
  for a reader who writes "civata" or "celik".
- **A full-text index for the search.** It finds words and their beginnings, not a
  part of a code. It is the next step if a catalogue grows far beyond the sizes
  that PR 7b3's plan measured.

## Consequences

- A search finds more than was typed: "on" finds "ön". For a search box that is
  the better mistake.
- A search reads every product, because a text is looked for in the middle of
  another one. No index leads there, under any collation.
- SQL Server refuses to compare two columns whose collations differ. A query that
  compares a name with a code, or puts the two into one text, has to name a
  collation for it. None does today.
- An order uses the collation of its column, the one that the column's index has.
  An order that named another one would lose the index, and two codes could tie
  that the unique index keeps apart.
- Only the list's search passes over marks. A filter of the REST datasource uses
  the collation of its column, so there "celik" does not find "Çelik halat".
- Two codes that differ only in İ and I, like VİDA-8 and VIDA-8, stay two codes,
  as they were before. The search finds both.
- The tables of ASP.NET Core Identity live in a context of their own and keep the
  default of their database. No reader searches or sorts them.

This ADR approves no deploy.
