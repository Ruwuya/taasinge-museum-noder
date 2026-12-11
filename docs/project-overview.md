# Tåsinge Museum – Sheet Music Database

Project overview · Datatekniker, programmering · Syddansk Erhvervsskole · December 2026

## 1. Project overview

Tåsinge Museum has received musician Bent Nielsen's collection of about 60 cardboard boxes of sheet music. Volunteers are registering the collection in a Microsoft Access database (.accdb); only part of it has been registered so far.

The project replaces the Access database with a properly structured relational database and a simple web application. Museum employees and volunteers will use it to register, update and search information about the physical collection. The project covers metadata only (storage location, size, content, people, provenance). It does not cover digitising the music itself.

**Customer:** Tåsinge Museum (external customer). First meeting held with one of the volunteers, who also maintains a simple HTML website about the collection.

**Method:** Scrum-inspired: product backlog, user stories with acceptance criteria, sprints, sprint reviews with the customer.

**Key requirements:** easy to use for non-technical staff, fast data entry, several users at the same time, historical data preserved, and maintainable by others after the project ends.

## 2. Analysis of the current Access database

The database has 10 tables with 1,176 rows in total and no relationships defined between them.

| Table                 | Rows | Content                                                                                                       |
|---------------------------|----------|-------------------------------------------------------------------------------------------------------------------|
| samlingen                 | 402      | Handwritten and printed music books, stored in physical boxes ("kasse") labelled Tåsinge, Fyn, Jylland, Stentryk… |
| Sangbøger                 | 271      | Printed songbooks: size, edition, publisher, year, page and song counts                                           |
| boeger                    | 253      | Printed music books: title, author, publisher, provenance                                                         |
| lager                     | 83       | Loose music in numbered storage boxes 1–12                                                                        |
| korsange                  | 46       | Choir music, same columns as Sangbøger plus voice parts                                                           |
| Horne-hylden              | 39       | Books on one physical shelf                                                                                       |
| sml_id7 / 324 / 370 / 400 | 82       | Four tables, each holding the contents of one row in samlingen                                                    |

### Main problems

- **One kind of thing, many tables.** All tables describe physical items, each with different columns. A search across the collection means querying several tables.

- **A table per box.** The four sml\_ tables each describe the contents of a single box. Every new box would need a new table.

- **Colliding Ids.** Each table numbers its rows from 1, so the same Id means different books in different tables.

- **1NF violations.** Multi-valued fields ("Violin, mandolin, blæsere", several donors in one field) and a repeating group of 15 instrument "x" columns.

- **3NF violation.** In samlingen, the place (sted) determines postal code and topography number, which are repeated on every row and already inconsistent.

- **Data quality.** Spelling variants (Wilh. Hansen / Wilhelm Hansen, Kjøbenhavn / København), sizes and year ranges stored as text, placeholder values, and columns that mix different meanings.

## 3. Proposed database design

The design is normalized to 3NF and also satisfies BCNF, because every table has a single key and there are no overlapping candidate keys. It also satisfies 4NF: independent multi-valued facts (people and instruments) are kept in separate junction tables. The logical model is DBMS-independent; the physical schema for MySQL 8.4 is in src/db/CreationScript.sql.

Every physical object becomes one row in item. A box, the folders in it and the booklets in those are linked through parent_item_id, which replaces the per-box tables.

| Table       | Purpose                                                                                          |
|-----------------|------------------------------------------------------------------------------------------------------|
| item            | One physical object: title, description, remarks, measurements, years, edition, page and song counts |
| item_type       | Kind of item (songbook, choir work, music book, orchestra booklet…)                                  |
| location        | Where items are stored, as a tree (room → shelf → box)                                               |
| publisher       | Publishers, stored once                                                                              |
| place           | Places with postal code and topography number                                                        |
| person          | Composers, editors, musicians, owners, donors and organisations                                      |
| role            | How a person is linked to an item (composer, editor, owner, donor…)                                  |
| item_person     | Junction table: item, person and role                                                                |
| instrument      | Instruments and voice parts                                                                          |
| item_instrument | Junction table: which instruments an item contains                                                   |
| item_link       | Links to scans, table-of-contents files and web pages                                                |
| legacy_record   | The original Access row, kept unchanged for traceability                                             |

### Conventions

- Every table's primary key is called id. Foreign keys are named \<table\>\_id.

- Junction tables have no id; their primary key is the combination of their foreign keys.

- UQ marks unique columns in the diagrams.

- All measurements are stored in millimetres (width_mm, height_mm, thickness_mm). The app can show centimetres.

- Free-text descriptions stay as text. Only data that is searched or reused (people, places, instruments, locations, publishers) is split into tables.

- Values that cannot be parsed are kept as text next to the parsed value (e.g. date_note next to year_from / year_to), so nothing is lost.

### Integrity rules

- **Deleting an item** also deletes its person links, instrument links and item links (CASCADE). Its legacy_record rows are kept but no longer point to an item (SET NULL).

- **Deleting a location, publisher or place** leaves the items (and people) that used it without one (SET NULL).

- **Everything else is protected** (RESTRICT): for example, a person, role or instrument that is still in use cannot be deleted, and neither can a box that still contains items.

- **CHECK constraints:** sizes and counts must be greater than 0, years must be between 1500 and 2100 with year_to not before year_from, and names, titles and URLs may not be empty.

- That an item is not its own parent, and that there are no cycles in the box/folder tree, is checked by the application.

## 4. Data migration

All 1,176 rows will be migrated. Each becomes one item, and the original row is stored in legacy_record, so no historical data is lost.

1.  Export the Access tables to UTF-8 CSV.

2.  Clean the data: trim text, turn empty values into NULL, merge spelling variants through a mapping list approved by the museum, split list fields into rows, turn the 15 instrument columns into rows, and parse sizes (to mm) and years.

3.  Load the cleaned data: lookup tables first (without duplicates), then items, then the junction tables.

4.  Report values that cannot be parsed or look wrong for a person to check, instead of fixing them automatically.

The migration is a C# console application that reuses the web application's EF Core models. It runs against the test database first.

The boxes in samlingen.kasse (Tåsinge, Fyn, Jylland, Stentryk…) become rows in location, so every item points to the box it is stored in. The migration empties the tables and loads everything again each time it runs, because the museum may keep registering in Access while the new system is being built.

## 5. Technology choices

| Area          | Choice                                                                  | Reason                                                                                               |
|---------------|-------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------|
| Database      | MySQL 8.4 (utf8mb4, Danish collation, InnoDB)                           | Included in the museum's web hotel. Handles several users at once.                                   |
| Backend / web | ASP.NET Core Razor Pages with Entity Framework Core 10 (Oracle's MySql.EntityFrameworkCore) | Fits our .NET experience and is supported by the web hotel. EF Core 10 is an LTS release (supported until November 2028). Oracle's provider was chosen over Pomelo, which has had no release since August 2025 and does not support EF Core 10. |
| Frontend      | Server-rendered HTML with minimal JavaScript, styled like the museum's site | Instructor recommends avoiding React so future maintainers don't need framework knowledge.       |
| Hosting       | Simply.com Basic web hotel on noder.taasingemusikmuseum.dk              | Owned and paid for by the museum, not the students. Two databases: production and test.              |

The museum's web contact, John Pedersen, buys the web hotel, creates the subdomain, provides the database credentials and the site's font, and adds a "Nodedatabase" link to the museum's website menu.

## 6. Open questions for the museum

- Who will maintain the system after the project?

- Are the old Ids written on the physical items or boxes?

- Is "Udstilling" in samlingen.kasse a box, or items on display? What does "stor kasse" = "s" mean?

- How were width and height measured, and in which order?

- What does "nej" mean in the table-of-contents column? Should scanning be tracked?

- Should postal town names be stored (a separate postal code table)?

- Who approves merging people with similar names (e.g. R. Lakkendrup and Rasmus Lakkendrup)?

- Will volunteers keep using Access during the project?

- Who needs to change data, and should search be public?

## 7. Status and next steps

**Done:** analysis of the Access database, normalized logical model, ER diagrams (as-is and to-be) in Mermaid and draw.io, hosting and technology chosen, MySQL creation script written and tested locally.

**Next:** meeting with the museum on 17 December 2026 (Access analysis, ER design, hosting plan), build the migration tool and run it against the test database, write the first product backlog and user stories with estimates, and make a mockup of the data-entry form to show the volunteers.
