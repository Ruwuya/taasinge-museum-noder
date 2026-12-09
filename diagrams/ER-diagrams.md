# Tåsinge Museum – ER diagrams

Two diagrams: the current Access database (as-is) and the proposed normalized model (to-be).
Both are DBMS-independent and use generic data types. The physical schema for MySQL 8.4 is in
`src/db/CreationScript.sql`.

## Legend

### Keys

| Mark | Meaning |
| --- | --- |
| PK | Primary key. Every table's own key is called `id`. |
| FK | Foreign key. Named `<table>_id`, e.g. `instrument_id` points to `instrument.id`. |
| PK, FK | Part of a composite primary key and a foreign key at the same time (junction tables). |
| UK | Unique: no two rows may have the same value. Written UQ in the draw.io diagrams; Mermaid only accepts UK. |

### Lines (crow's foot)

| End | Meaning |
| --- | --- |
| Two bars | Exactly one |
| Bar and circle | Zero or one |
| Circle and crow's foot | Zero or many |
| Bar and crow's foot | One or many |

Solid line = real relationship, enforced with a foreign key.
Dashed line = link that only exists as text (as-is diagram only).

Example: `item_type ||--o{ item` reads "one item type has zero or many items; each item has exactly one type".

### Data types

| Generic | PostgreSQL | SQL Server | MySQL |
| --- | --- | --- | --- |
| int | integer | int | int |
| text | text / varchar | nvarchar | varchar (utf8mb4) |
| decimal | numeric | decimal | decimal |
| bool | boolean | bit | boolean |
| json | jsonb | nvarchar(max) | json |

### Conventions

- All measurements are stored in millimetres (`width_mm`, `height_mm`, `thickness_mm`). The app may show and accept centimetres.
- Junction tables (`item_person`, `item_instrument`) have no `id`; their primary key is the combination of their foreign keys.
- Self-references: `item.parent_item_id` (an item inside a box) and `location.parent_location_id` (a box on a shelf).

### Open decisions (to confirm with the museum)

- `place.postal_code` stays a column for now. A separate `postal_code (code PK, city)` table is added if the museum wants postal town names or validation.
- Order of width and height in the old `Størrelse` values is inconsistent; how the museum measures must be confirmed.

## 1. As-is: the current Access database

No relationships are defined in Access. Dashed lines show links that exist only as text
("se tabel: sml_id400_...").

```mermaid
erDiagram
    samlingen {
        int Id
        text kasse "region or category"
        text stor_kasse
        text navn
        text tykkelse_i_mm
        int efter
        int foer
        text indhold
        text instrument "multi-valued"
        text person
        text sted
        int topografinummer "depends on sted"
        text Postnummer "depends on sted"
        text Bemaerkninger
        text donator "multi-valued"
    }
    Sangboeger {
        int Id
        text Bogtitel
        text Stoerrelse "width x height in cm, as text"
        int Udgave
        text Udgivere
        text Ved
        text Forlag_trykkeri
        text By
        int Aarstal
        int Antal_sider
        text Antal_sange
        text Indholdsfortegnelse "status, URL or file"
        text becifringer
        text Noder
        text Bemaerkninger
        text Andet_indhold
        text Donator
        text Placering
    }
    korsange {
        int Id "collides with Sangboeger.Id"
        text Bogtitel
        text Stoerrelse
        text Udgave
        text Udgivere
        text Ved
        text Forlag_trykkeri
        text By
        int Aarstal
        int Antal_sider
        int Antal_sange
        text stemmer "multi-valued"
        text Bemaerkninger
        text Andet_indhold
        text Donator
    }
    boeger {
        int Id
        text Bogtitel
        text forfatter
        text Forlag_trykkeri
        int udgivet
        text fra
        text person
        text sted "owner town or publisher city"
        text Bemaerkninger
    }
    lager {
        int Id
        text udseende
        text musiker
        text indhold "sometimes starts with thickness in cm"
        text instrument
        text aarstal "ranges as text"
        text kasse
    }
    Horne_hylden {
        int Id
        text Bogtitel
        text Foerste_nummer
        text Bemaerkninger
    }
    sml_id7_samling_01_i_kuvert_02 {
        int Id
        text Felt1
        text Felt2
        text Felt3
        int Felt4
        text Felt5
    }
    sml_id324_hps_kasse {
        int Id
        text Felt1
        text Felt2
        decimal Aargang
        text Hefte
        text Aarstal
        text Felt3
        text Nr_1
        text Violino_1mo_to_Clarinet "15 x-columns, repeating group"
    }
    sml_id370_holmskovs_kasse_1 {
        int Id
        text Felt1
        text Felt2
        text Felt3
        int Felt4
    }
    sml_id400_herman_jensens_kasse {
        int Id
        text Felt1
        text Felt2
        text Felt3
        int tykkelse_i_mm
    }

    samlingen ||..o{ sml_id7_samling_01_i_kuvert_02 : "row 7"
    samlingen ||..o{ sml_id324_hps_kasse : "row 324"
    samlingen ||..o{ sml_id370_holmskovs_kasse_1 : "row 370"
    samlingen ||..o{ sml_id400_herman_jensens_kasse : "row 400"
```

## 2. To-be: normalized logical model (3NF / BCNF)

```mermaid
erDiagram
    item {
        int id PK
        int parent_item_id FK
        int item_type_id FK
        int location_id FK
        int publisher_id FK
        int publication_place_id FK
        text title
        text description
        text remarks
        int width_mm
        int height_mm
        int thickness_mm
        int year_from
        int year_to
        text date_note
        text edition
        int page_count
        int song_count
        bool has_chord_symbols
        text notation
        text toc_status
        text catalogue_name
    }
    item_type {
        int id PK
        text name UK
    }
    location {
        int id PK
        int parent_location_id FK
        text name
        text kind
    }
    publisher {
        int id PK
        text name UK
    }
    place {
        int id PK
        text name
        text postal_code
        int topography_no
    }
    person {
        int id PK
        int place_id FK
        text name
        text kind
        text note
    }
    role {
        int id PK
        text name UK
    }
    item_person {
        int item_id PK, FK
        int person_id PK, FK
        int role_id PK, FK
    }
    instrument {
        int id PK
        text name UK
        text category
    }
    item_instrument {
        int item_id PK, FK
        int instrument_id PK, FK
    }
    item_link {
        int id PK
        int item_id FK
        text url
        text kind
    }
    legacy_record {
        int id PK
        text source_table UK "unique together with source_id"
        int source_id UK "unique together with source_table"
        int item_id FK
        json raw_row
    }

    item_type ||--o{ item : "classifies"
    location ||--o{ item : "stores"
    publisher |o--o{ item : "publishes"
    place |o--o{ item : "place of publication"
    item |o--o{ item : "parent_item_id"
    location |o--o{ location : "parent_location_id"
    item ||--o{ item_person : ""
    person ||--o{ item_person : ""
    role ||--o{ item_person : ""
    place |o--o{ person : "lives in"
    item ||--o{ item_instrument : ""
    instrument ||--o{ item_instrument : ""
    item ||--o{ item_link : "has"
    item ||--o{ legacy_record : "migrated from"
```

### Column notes for `item`

| Column | Meaning |
| --- | --- |
| `parent_item_id` | The box or folder this item is in (empty for top-level items) |
| `date_note` | The original date text, e.g. "o. 1920", kept when it can't be parsed into `year_from`/`year_to` |
| `notation` | What kind of notation the book has (melody line, piano, choir parts…) |
| `toc_status` | Table-of-contents status, e.g. "to be scanned" |
| `catalogue_name` | The old `navn` value from `samlingen`, e.g. `bog_med_groen_ryg` |

`location.kind`: room, shelf, box. `person.kind`: person or organisation. `item_link.kind`: scan, table of contents, external page.
