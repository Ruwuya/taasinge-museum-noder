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

The design is normalized to 3NF and also satisfies BCNF, because every table has a single key and there are no overlapping candidate keys. It is DBMS-independent: only data types and scripts depend on which database is chosen.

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

## 4. Data migration

All 1,176 rows will be migrated. Each becomes one item, and the original row is stored in legacy_record, so no historical data is lost.

1.  Export the Access tables to CSV.

2.  Clean the data with a script: trim and normalize case, merge spelling variants through a mapping list approved by the museum, split list fields into rows, and parse sizes and years.

3.  Flag values that cannot be parsed or look wrong for a person to check, instead of fixing them automatically.

4.  Load the cleaned data into the new database.

The boxes in samlingen.kasse (Tåsinge, Fyn, Jylland, Stentryk…) become rows in location, so every item points to the box it is stored in. The migration is written as a script that can be run again, because the museum may keep registering in Access while the new system is being built.

## 5. Technology choices (not decided yet)

| Area      | Options                                  | Deciding factor                                                                                |
|---------------|----------------------------------------------|----------------------------------------------------------------------------------------------------|
| Database      | PostgreSQL (e.g. Neon), SQL Server, MySQL    | Where the museum wants it hosted and who maintains it. All three handle many users at once.        |
| Backend / web | ASP.NET Core Razor Pages, or PHP             | The museum's existing hosting. Razor Pages fits our .NET experience; PHP fits a typical web hotel. |
| Frontend      | Server-rendered HTML with minimal JavaScript | Instructor recommends avoiding React so future maintainers don't need framework knowledge.         |
| Hosting       | Museum's web host or a cloud service         | Must be owned and paid for by the museum, not the students.                                        |

## 6. Open questions for the museum

- Where should the system be hosted, and who will maintain it after the project?

- Are the old Ids written on the physical items or boxes?

- Is "Udstilling" in samlingen.kasse a box, or items on display? What does "stor kasse" = "s" mean?

- How were width and height measured, and in which order?

- What does "nej" mean in the table-of-contents column? Should scanning be tracked?

- Should postal town names be stored (a separate postal code table)?

- Who approves merging people with similar names (e.g. R. Lakkendrup and Rasmus Lakkendrup)?

- Will volunteers keep using Access during the project?

## 7. Status and next steps

**Done:** analysis of the Access database, normalized logical model, ER diagrams (as-is and to-be) in Mermaid and draw.io.

**Next:** send the open questions to the museum, write the first product backlog and user stories, build the migration script up to a DBMS-independent format, and make a mockup of the data-entry form to show the volunteers.
