# Migration

Tool for moving data from the Access database to the new MySQL database.

It is a C# console app that reuses the EF Core models from the web application. It is always run
against the test database first, and it can be run again at any time: it empties the tables and
loads everything from scratch. This matters because volunteers may keep registering in Access
while the new system is being built.

## Steps

1. **Export** all Access tables to UTF-8 CSV (e.g. with `mdb-export` from mdbtools).
2. **Clean:** trim text, turn empty values into NULL, merge spelling variants through a mapping
   file approved by the museum (Wilh. Hansen → Wilhelm Hansen, Kjøbenhavn → København), parse
   sizes to millimetres and years to numbers, split multi-valued fields into rows, and turn the 15
   instrument "x" columns into `item_instrument` rows.
3. **Load:** lookup tables first (without duplicates), then items, then junction tables. Every
   original Access row is also stored in `legacy_record`, so no historical data is lost.
4. **Report** values that could not be parsed, so volunteers can check and fix them.

## Data

Put the `.accdb` file locally in this folder; it is ignored by git because it contains names of
private persons.
