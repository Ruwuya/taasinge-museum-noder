# Migration

Plan for moving data from the Access database to the new database:

1. Export all Access tables to CSV (e.g. with `mdb-export` from mdbtools).
2. Clean the data with a script: trim, normalize case, merge spelling variants via an approved
   mapping list, split multi-valued fields, parse sizes (to mm) and years.
3. Flag values that can't be parsed for manual review.
4. Load into the new database. Every original row is kept in `legacy_record`.

The script must be re-runnable on a fresh copy of the `.accdb` file.
Put the `.accdb` file locally in this folder; it is ignored by git.
