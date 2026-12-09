/*
=====================================================================
 Tåsinge Museum – sheet music catalogue (Bent Nielsen's collection)
 Physical schema for MySQL 8.4, based on the "DB Diagram" page in
 diagrams/Taasinge Project.drawio.

 Run against an existing, empty database:
   CREATE DATABASE taasinge
     CHARACTER SET utf8mb4 COLLATE utf8mb4_da_0900_ai_ci;
   USE taasinge;
   -- then run this script

 The script drops and recreates every table, so it is safe to re-run
 during development. It DELETES ALL DATA in these tables.
 =====================================================================
*/

SET NAMES utf8mb4 COLLATE utf8mb4_da_0900_ai_ci;
SET FOREIGN_KEY_CHECKS = 0;

DROP TABLE IF EXISTS legacy_record;
DROP TABLE IF EXISTS item_link;
DROP TABLE IF EXISTS item_instrument;
DROP TABLE IF EXISTS item_person;
DROP TABLE IF EXISTS item;
DROP TABLE IF EXISTS item_type;
DROP TABLE IF EXISTS location;
DROP TABLE IF EXISTS publisher;
DROP TABLE IF EXISTS person;
DROP TABLE IF EXISTS place;
DROP TABLE IF EXISTS role;
DROP TABLE IF EXISTS instrument;

SET FOREIGN_KEY_CHECKS = 1;
/*
   -------------------------------------------------------------------
 	Lookup tables
   -------------------------------------------------------------------
*/
-- Type of item: songbook, choir work, music book etc.
CREATE TABLE IF NOT EXISTS item_type(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(100) NOT NULL,
	CONSTRAINT uq_item_type_name UNIQUE(name),
	CONSTRAINT ck_item_type_name CHECK (TRIM(name) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

-- Where things are kept: room > shelf > ...
CREATE TABLE IF NOT EXISTS location(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	parent_location_id INT UNSIGNED NULL,
	name VARCHAR(255) NOT NULL,
	kind VARCHAR(50) NULL,
	CONSTRAINT fk_location_parent FOREIGN KEY(parent_location_id)
		REFERENCES location(id) ON DELETE RESTRICT,
	CONSTRAINT ck_location_name CHECK (TRIM(name) <> ''),
	CONSTRAINT ck_location_kind CHECK (kind IN ('room', 'shelf', 'box'))
)ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

CREATE TABLE IF NOT EXISTS publisher(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(255) NOT NULL,
	CONSTRAINT uq_publisher_name UNIQUE(name),
	CONSTRAINT ck_publisher_name CHECK (TRIM(name) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

-- Town / place postal_code stays a column for now (check ERD)
CREATE TABLE IF NOT EXISTS place(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(255) NOT NULL,
	postal_code VARCHAR(20) NULL,
	topography_no VARCHAR(50) NULL,
	CONSTRAINT ck_place_name CHECK (TRIM(name) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

-- A person or org (composer, lyricist, arranger ...)
CREATE TABLE IF NOT EXISTS person (
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(255) NOT NULL,
	kind VARCHAR(50) NULL,
	place_id INT UNSIGNED NULL,
	note TEXT NULL,
	CONSTRAINT fk_person_place FOREIGN KEY(place_id)
		REFERENCES place(id) ON DELETE SET NULL,
	CONSTRAINT ck_person_name CHECK (TRIM(name) <> ''),
	CONSTRAINT ck_person_kind CHECK (kind IN ('person', 'organisation')),
	INDEX ix_person_name(name)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

-- What a person did for the item: composer, arranger, donor ...
CREATE TABLE IF NOT EXISTS role(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(100) NOT NULL,
	CONSTRAINT uq_role_name UNIQUE(name),
	CONSTRAINT ck_role_name CHECK (TRIM(name) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

CREATE TABLE IF NOT EXISTS instrument(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	name VARCHAR(50) NOT NULL,
	category VARCHAR(100) NULL,
	CONSTRAINT uq_instrument_name UNIQUE(name),
	CONSTRAINT ck_instrument_name CHECK (TRIM(name) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

/*
 -------------------------------------------------------------------
 	item: one row per physical object. Boxes, folders and booklets are
 	linked through parent_item_id
 -------------------------------------------------------------------
*/
CREATE TABLE IF NOT EXISTS item (
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	parent_item_id INT UNSIGNED NULL,
	item_type_id INT UNSIGNED NOT NULL,
	location_id  INT UNSIGNED NULL,
	publisher_id INT UNSIGNED NULL,
	publication_place_id INT UNSIGNED NULL,
	title VARCHAR(500) NOT NULL,
	description TEXT NULL,
	remarks TEXT NULL,
	width_mm DECIMAL(8,2) NULL,
	height_mm DECIMAL(8,2) NULL,
	thickness_mm DECIMAL(8,2) NULL,
	year_from SMALLINT NULL,
	year_to SMALLINT NULL,
	date_note VARCHAR(255) NULL, -- original date text, e.g. "o.1920"
	edition VARCHAR(100) NULL,
	page_count INT UNSIGNED NULL,
	song_count INT UNSIGNED NULL,
	has_chord_symbols BOOLEAN NULL,
	notation VARCHAR(50) NULL,
	toc_status VARCHAR(50) NULL,
	catalogue_name VARCHAR(255) NULL, -- old samlingen.navn
	
	CONSTRAINT fk_item_parent FOREIGN KEY(parent_item_id)
		REFERENCES item(id) ON DELETE RESTRICT,
	CONSTRAINT fk_item_item_type FOREIGN KEY(item_type_id)
		REFERENCES item_type(id) ON DELETE RESTRICT,
	CONSTRAINT fk_item_location FOREIGN KEY(location_id)
		REFERENCES location(id) ON DELETE SET NULL,
	CONSTRAINT fk_item_publisher FOREIGN KEY(publisher_id)
		REFERENCES publisher(id) ON DELETE SET NULL,
	CONSTRAINT fk_item_publication_place FOREIGN KEY(publication_place_id)
		REFERENCES place(id) ON DELETE SET NULL,
		
	CONSTRAINT ck_item_title CHECK(TRIM(title) <> ''),
	-- NULL passes a check in MySQL so "> 0 or NULL" is just "> 0".
	CONSTRAINT ck_item_width_mm CHECK(width_mm > 0),
	CONSTRAINT ck_item_height_mm CHECK(height_mm > 0),
	CONSTRAINT ck_item_thickness_mm CHECK(thickness_mm > 0),
	CONSTRAINT ck_item_page_count CHECK(page_count > 0),
	CONSTRAINT ck_item_song_count CHECK(song_count > 0),
	
	CONSTRAINT ck_item_year_from CHECK(year_from BETWEEN 1500 AND 2100),
	CONSTRAINT ck_item_year_to CHECK(year_to BETWEEN 1500 AND 2100),
	CONSTRAINT ck_item_year_order CHECK(year_to >= year_from),
	
	INDEX ix_item_title (title)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;


/*
 -------------------------------------------------------------------
 	Junction Tables
 -------------------------------------------------------------------
*/
-- Who did what on which item. Deleting an item removes its rows
-- a person or role that is still in use cannot be deleted
CREATE TABLE IF NOT EXISTS item_person(
	item_id INT UNSIGNED NOT NULL,
	person_id INT UNSIGNED NOT NULL,
	role_id INT UNSIGNED NOT NULL,
	PRIMARY KEY(item_id, person_id, role_id),
	
	CONSTRAINT fk_item_person_item FOREIGN KEY(item_id)
		REFERENCES item(id) ON DELETE CASCADE,
	CONSTRAINT fk_item_person_person FOREIGN KEY(person_id)
		REFERENCES person(id) ON DELETE RESTRICT,
	CONSTRAINT fk_item_person_role FOREIGN KEY(role_id)
		REFERENCES role(id) ON DELETE RESTRICT,
	
	-- "all items by this person" lookups
	INDEX ix_item_person_person(person_id, role_id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

CREATE TABLE IF NOT EXISTS item_instrument(
	item_id INT UNSIGNED NOT NULL,
	instrument_id INT UNSIGNED NOT NULL,
	PRIMARY KEY(item_id, instrument_id),
	
	CONSTRAINT fk_item_instrument_item FOREIGN KEY(item_id)
		REFERENCES item(id) ON DELETE CASCADE,
	CONSTRAINT fk_item_instrument_instrument FOREIGN KEY(instrument_id)
		REFERENCES instrument(id) ON DELETE RESTRICT,
	
	INDEX ix_item_instrument_instrument(instrument_id)
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

/*
 ---------------------------------------------------------------------------
 	Links (scans, table of contents files, external pages)
 ---------------------------------------------------------------------------
 */
CREATE TABLE IF NOT EXISTS item_link(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	item_id INT UNSIGNED NOT NULL,
	url VARCHAR(2048) NOT NULL,
	kind VARCHAR(50) NOT NULL,
	
	CONSTRAINT fk_item_link_item FOREIGN KEY(item_id)
		REFERENCES item(id) ON DELETE CASCADE,
	CONSTRAINT ck_item_link_url CHECK(TRIM(url) <> ''),
	CONSTRAINT ck_item_link_kind CHECK(kind IN ('scan', 'toc', 'external'))
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;

/*
 ---------------------------------------------------------------------------
 	legacy_record: every original Access row, kept as a JSON so nothing is
 	lost. item_id is NULL for rows that were not (or no longer are)
 	mapped to an item. deleting an item keeps its legacy rows.
 ---------------------------------------------------------------------------
*/
CREATE TABLE IF NOT EXISTS legacy_record(
	id INT UNSIGNED PRIMARY KEY AUTO_INCREMENT,
	source_table VARCHAR(64) NOT NULL,
	source_id VARCHAR(255) NOT NULL,
	item_id INT UNSIGNED NULL,
	raw_row JSON NOT NULL,
	
	CONSTRAINT uq_legacy_record_source UNIQUE (source_table, source_id),
	
	CONSTRAINT fk_legacy_record_item FOREIGN KEY(item_id)
		REFERENCES item(id) ON DELETE SET NULL,
	
	CONSTRAINT ck_legacy_record_source_table CHECK (TRIM(source_table) <> ''),
	CONSTRAINT ck_legacy_record_source_id CHECK (TRIM(source_id) <> '')
) ENGINE = InnoDB DEFAULT CHARSET = utf8mb4 COLLATE = utf8mb4_da_0900_ai_ci;
