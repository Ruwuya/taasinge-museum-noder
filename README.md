# Tåsinge Museum – Sheet Music Catalogue

School project (Datatekniker, programmering, Syddansk Erhvervsskole) for Tåsinge Museum.

The museum is registering a large collection of sheet music (about 60 boxes) in a Microsoft Access
database. This project replaces it with a normalized relational database and a simple web application
for registering, editing and searching the collection. The project covers metadata only, not
digitising the music.

## Status

- **Done:** analysis of the Access database, normalized data model, ER diagrams, MySQL creation
  script ([src/db/CreationScript.sql](src/db/CreationScript.sql)), tested locally.
- **Next:** migration tool (Access → MySQL), then the web application.

## Technology

| Area | Choice |
| --- | --- |
| Database | MySQL 8.4, `utf8mb4` / `utf8mb4_da_0900_ai_ci`, InnoDB |
| Web app | ASP.NET Core Razor Pages + EF Core 10 (Oracle's MySql.EntityFrameworkCore), server-rendered HTML, no React |
| Hosting | Simply.com Basic web hotel, paid for by the museum, on `noder.taasingemusikmuseum.dk`. Two databases: production and test |
| Migration | C# console app in `migration/`, reusing the EF Core models |

Local development: MySQL 8.4, database `TaasingeTestDB`.

## Repository structure

| Folder | Contents |
| --- | --- |
| `docs/` | Project overview, open questions for the museum, report notes |
| `diagrams/` | ER and database diagrams (Mermaid and draw.io) |
| `migration/` | Tool for moving data from Access to the new database |
| `src/` | Database script (`src/db/`) and the web application (not started) |

## Data

The Access database (`.accdb`) is **not** committed to this repository, because it contains names of
private persons. Ask the team for a copy.

## Team

- René Hinrichsen
- Christian
