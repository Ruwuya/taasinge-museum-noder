using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Taasinge.Data.Models;

public partial class TaasingeContext : DbContext
{
    public TaasingeContext(DbContextOptions<TaasingeContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Instrument> Instruments { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<ItemLink> ItemLinks { get; set; }

    public virtual DbSet<ItemPerson> ItemPeople { get; set; }

    public virtual DbSet<ItemType> ItemTypes { get; set; }

    public virtual DbSet<LegacyRecord> LegacyRecords { get; set; }

    public virtual DbSet<Location> Locations { get; set; }

    public virtual DbSet<Person> People { get; set; }

    public virtual DbSet<Place> Places { get; set; }

    public virtual DbSet<Publisher> Publishers { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Instrument>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("instrument");

            entity.HasIndex(e => e.Name, "uq_instrument_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Category)
                .HasMaxLength(100)
                .HasColumnName("category");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("item");

            entity.HasIndex(e => e.ItemTypeId, "fk_item_item_type");

            entity.HasIndex(e => e.LocationId, "fk_item_location");

            entity.HasIndex(e => e.ParentItemId, "fk_item_parent");

            entity.HasIndex(e => e.PublicationPlaceId, "fk_item_publication_place");

            entity.HasIndex(e => e.PublisherId, "fk_item_publisher");

            entity.HasIndex(e => e.Title, "ix_item_title");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CatalogueName)
                .HasMaxLength(255)
                .HasColumnName("catalogue_name");
            entity.Property(e => e.DateNote)
                .HasMaxLength(255)
                .HasColumnName("date_note");
            entity.Property(e => e.Description)
                .HasColumnType("text")
                .HasColumnName("description");
            entity.Property(e => e.Edition)
                .HasMaxLength(100)
                .HasColumnName("edition");
            entity.Property(e => e.HasChordSymbols).HasColumnName("has_chord_symbols");
            entity.Property(e => e.HeightMm)
                .HasPrecision(8)
                .HasColumnName("height_mm");
            entity.Property(e => e.ItemTypeId).HasColumnName("item_type_id");
            entity.Property(e => e.LocationId).HasColumnName("location_id");
            entity.Property(e => e.Notation)
                .HasMaxLength(50)
                .HasColumnName("notation");
            entity.Property(e => e.PageCount).HasColumnName("page_count");
            entity.Property(e => e.ParentItemId).HasColumnName("parent_item_id");
            entity.Property(e => e.PublicationPlaceId).HasColumnName("publication_place_id");
            entity.Property(e => e.PublisherId).HasColumnName("publisher_id");
            entity.Property(e => e.Remarks)
                .HasColumnType("text")
                .HasColumnName("remarks");
            entity.Property(e => e.SongCount).HasColumnName("song_count");
            entity.Property(e => e.ThicknessMm)
                .HasPrecision(8)
                .HasColumnName("thickness_mm");
            entity.Property(e => e.Title)
                .HasMaxLength(500)
                .HasColumnName("title");
            entity.Property(e => e.TocStatus)
                .HasMaxLength(50)
                .HasColumnName("toc_status");
            entity.Property(e => e.WidthMm)
                .HasPrecision(8)
                .HasColumnName("width_mm");
            entity.Property(e => e.YearFrom).HasColumnName("year_from");
            entity.Property(e => e.YearTo).HasColumnName("year_to");

            entity.HasOne(d => d.ItemType).WithMany(p => p.Items)
                .HasForeignKey(d => d.ItemTypeId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_item_item_type");

            entity.HasOne(d => d.Location).WithMany(p => p.Items)
                .HasForeignKey(d => d.LocationId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_item_location");

            entity.HasOne(d => d.ParentItem).WithMany(p => p.InverseParentItem)
                .HasForeignKey(d => d.ParentItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_item_parent");

            entity.HasOne(d => d.PublicationPlace).WithMany(p => p.Items)
                .HasForeignKey(d => d.PublicationPlaceId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_item_publication_place");

            entity.HasOne(d => d.Publisher).WithMany(p => p.Items)
                .HasForeignKey(d => d.PublisherId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_item_publisher");

            entity.HasMany(d => d.Instruments).WithMany(p => p.Items)
                .UsingEntity<Dictionary<string, object>>(
                    "ItemInstrument",
                    r => r.HasOne<Instrument>().WithMany()
                        .HasForeignKey("InstrumentId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .HasConstraintName("fk_item_instrument_instrument"),
                    l => l.HasOne<Item>().WithMany()
                        .HasForeignKey("ItemId")
                        .HasConstraintName("fk_item_instrument_item"),
                    j =>
                    {
                        j.HasKey("ItemId", "InstrumentId").HasName("PRIMARY");
                        j.ToTable("item_instrument");
                        j.HasIndex(new[] { "InstrumentId" }, "ix_item_instrument_instrument");
                        j.IndexerProperty<uint>("ItemId").HasColumnName("item_id");
                        j.IndexerProperty<uint>("InstrumentId").HasColumnName("instrument_id");
                    });
        });

        modelBuilder.Entity<ItemLink>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("item_link");

            entity.HasIndex(e => e.ItemId, "fk_item_link_item");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ItemId).HasColumnName("item_id");
            entity.Property(e => e.Kind)
                .HasMaxLength(50)
                .HasColumnName("kind");
            entity.Property(e => e.Url)
                .HasMaxLength(2048)
                .HasColumnName("url");

            entity.HasOne(d => d.Item).WithMany(p => p.ItemLinks)
                .HasForeignKey(d => d.ItemId)
                .HasConstraintName("fk_item_link_item");
        });

        modelBuilder.Entity<ItemPerson>(entity =>
        {
            entity.HasKey(e => new { e.ItemId, e.PersonId, e.RoleId }).HasName("PRIMARY");

            entity.ToTable("item_person");

            entity.HasIndex(e => e.RoleId, "fk_item_person_role");

            entity.HasIndex(e => new { e.PersonId, e.RoleId }, "ix_item_person_person");

            entity.Property(e => e.ItemId).HasColumnName("item_id");
            entity.Property(e => e.PersonId).HasColumnName("person_id");
            entity.Property(e => e.RoleId).HasColumnName("role_id");

            entity.HasOne(d => d.Item).WithMany(p => p.ItemPeople)
                .HasForeignKey(d => d.ItemId)
                .HasConstraintName("fk_item_person_item");

            entity.HasOne(d => d.Person).WithMany(p => p.ItemPeople)
                .HasForeignKey(d => d.PersonId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_item_person_person");

            entity.HasOne(d => d.Role).WithMany(p => p.ItemPeople)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_item_person_role");
        });

        modelBuilder.Entity<ItemType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("item_type");

            entity.HasIndex(e => e.Name, "uq_item_type_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        modelBuilder.Entity<LegacyRecord>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("legacy_record");

            entity.HasIndex(e => e.ItemId, "fk_legacy_record_item");

            entity.HasIndex(e => new { e.SourceTable, e.SourceId }, "uq_legacy_record_source").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ItemId).HasColumnName("item_id");
            entity.Property(e => e.RawRow)
                .HasColumnType("json")
                .HasColumnName("raw_row");
            entity.Property(e => e.SourceId).HasColumnName("source_id");
            entity.Property(e => e.SourceTable)
                .HasMaxLength(64)
                .HasColumnName("source_table");

            entity.HasOne(d => d.Item).WithMany(p => p.LegacyRecords)
                .HasForeignKey(d => d.ItemId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_legacy_record_item");
        });

        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("location");

            entity.HasIndex(e => e.ParentLocationId, "fk_location_parent");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Kind)
                .HasMaxLength(50)
                .HasColumnName("kind");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
            entity.Property(e => e.ParentLocationId).HasColumnName("parent_location_id");

            entity.HasOne(d => d.ParentLocation).WithMany(p => p.InverseParentLocation)
                .HasForeignKey(d => d.ParentLocationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_location_parent");
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("person");

            entity.HasIndex(e => e.PlaceId, "fk_person_place");

            entity.HasIndex(e => e.Name, "ix_person_name");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Kind)
                .HasMaxLength(50)
                .HasColumnName("kind");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.Note)
                .HasColumnType("text")
                .HasColumnName("note");
            entity.Property(e => e.PlaceId).HasColumnName("place_id");

            entity.HasOne(d => d.Place).WithMany(p => p.People)
                .HasForeignKey(d => d.PlaceId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_person_place");
        });

        modelBuilder.Entity<Place>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("place");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(255)
                .HasColumnName("name");
            entity.Property(e => e.PostalCode)
                .HasMaxLength(20)
                .HasColumnName("postal_code");
            entity.Property(e => e.TopographyNo)
                .HasMaxLength(50)
                .HasColumnName("topography_no");
        });

        modelBuilder.Entity<Publisher>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("publisher");

            entity.HasIndex(e => e.Name, "uq_publisher_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.ToTable("role");

            entity.HasIndex(e => e.Name, "uq_role_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
