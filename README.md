# Tåsinge Museum – Sheet Music Catalogue

School project (Datatekniker, programmering, Syddansk Erhvervsskole) for Tåsinge Museum.

The museum is registering a large collection of sheet music (about 60 boxes) in a Microsoft Access
database. This project replaces it with a normalized relational database and a simple web application
for registering, editing and searching the collection. The project covers metadata only, not
digitising the music.

## Status

Analysis and data modelling. Database, backend and hosting are not decided yet (see `docs/`).

## Repository structure

| Folder | Contents |
| --- | --- |
| `docs/` | Project overview, open questions for the museum, report notes |
| `diagrams/` | ER and database diagrams (Mermaid and draw.io) |
| `migration/` | Scripts for moving data from Access to the new database |
| `src/` | The web application (not started) |

## Data

The Access database (`.accdb`) is **not** committed to this repository, because it contains names of
private persons. Ask the team for a copy.

## Team

- Rene Hinrichsen
- (teammate)
