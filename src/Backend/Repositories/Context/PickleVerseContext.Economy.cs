using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map currencies, balances, cosmetics, and player ownership.</summary>
    static void ConfigureEconomy(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cosmetic>(entity =>
        {
            entity.HasKey(e => e.Cosmeticid).HasName("cosmetics_pkey");

            entity.ToTable("cosmetics");

            entity.HasIndex(e => e.Itemcode, "cosmetics_itemcode_key").IsUnique();

            entity.Property(e => e.Cosmeticid).HasColumnName("cosmeticid");
            entity.Property(e => e.Cosmeticname)
                .HasMaxLength(254)
                .HasColumnName("cosmeticname");
            entity.Property(e => e.Currencyid).HasColumnName("currencyid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Itemcode)
                .HasMaxLength(50)
                .HasColumnName("itemcode");
            entity.Property(e => e.Price)
                .HasDefaultValue(99999)
                .HasColumnName("price");
            entity.Property(e => e.Type)
                .HasMaxLength(25)
                .HasColumnName("type");

            entity.HasOne(d => d.Currency).WithMany(p => p.Cosmetics)
                .HasForeignKey(d => d.Currencyid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_cosmetics_currencies");
        });

        modelBuilder.Entity<Currency>(entity =>
        {
            entity.HasKey(e => e.Currencyid).HasName("currencies_pkey");

            entity.ToTable("currencies");

            entity.HasIndex(e => e.Currencyname, "currencies_currencyname_key").IsUnique();

            entity.Property(e => e.Currencyid).HasColumnName("currencyid");
            entity.Property(e => e.Currencyname)
                .HasMaxLength(254)
                .HasColumnName("currencyname");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
        });

        modelBuilder.Entity<Playercosmetic>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Cosmeticid }).HasName("playercosmetics_pkey");

            entity.ToTable("playercosmetics");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Cosmeticid).HasColumnName("cosmeticid");
            entity.Property(e => e.Equipped).HasColumnName("equipped");

            entity.HasOne(d => d.Cosmetic).WithMany(p => p.Playercosmetics)
                .HasForeignKey(d => d.Cosmeticid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_playercosmetics_cosmetics");

            entity.HasOne(d => d.Player).WithMany(p => p.Playercosmetics)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playercosmetics_playerprofiles");
        });

        modelBuilder.Entity<Playercurrency>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Currencyid }).HasName("playercurrencies_pkey");

            entity.ToTable("playercurrencies");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Currencyid).HasColumnName("currencyid");
            entity.Property(e => e.Amount).HasColumnName("amount");

            entity.HasOne(d => d.Currency).WithMany(p => p.Playercurrencies)
                .HasForeignKey(d => d.Currencyid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_playercurrencies_currencies");

            entity.HasOne(d => d.Player).WithMany(p => p.Playercurrencies)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playercurrencies_playerprofiles");
        });
    }
}
