using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map achievement and mission definitions, player progress, and claims.</summary>
    static void ConfigureProgression(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Achievement>(entity =>
        {
            entity.HasKey(e => e.Achievementid).HasName("achievements_pkey");

            entity.ToTable("achievements");

            entity.HasIndex(e => e.Achievementcode, "achievements_achievementcode_key").IsUnique();

            entity.Property(e => e.Achievementid).HasColumnName("achievementid");
            entity.Property(e => e.Achievementcode)
                .HasMaxLength(50)
                .HasColumnName("achievementcode");
            entity.Property(e => e.Achievementname)
                .HasMaxLength(254)
                .HasColumnName("achievementname");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Reward)
                .HasDefaultValueSql("'{\"Exp\": 0, \"Currency\": 0}'::jsonb")
                .HasColumnType("jsonb")
                .HasColumnName("reward");
            entity.Property(e => e.Target).HasColumnName("target");
            entity.Property(e => e.Type)
                .HasMaxLength(25)
                .HasColumnName("type");
        });

        modelBuilder.Entity<Mission>(entity =>
        {
            entity.HasKey(e => e.Missionid).HasName("missions_pkey");

            entity.ToTable("missions");

            entity.Property(e => e.Missionid).HasColumnName("missionid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Missionname)
                .HasMaxLength(254)
                .HasColumnName("missionname");
            entity.Property(e => e.Reward)
                .HasDefaultValueSql("'{\"Exp\": 0, \"Currency\": 0}'::jsonb")
                .HasColumnType("jsonb")
                .HasColumnName("reward");
            entity.Property(e => e.Target).HasColumnName("target");
            entity.Property(e => e.Type)
                .HasMaxLength(25)
                .HasColumnName("type");
        });

        modelBuilder.Entity<Playerachievement>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Achievementid }).HasName("playerachievements_pkey");

            entity.ToTable("playerachievements");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Achievementid).HasColumnName("achievementid");
            entity.Property(e => e.Claimedat).HasColumnName("claimedat");
            entity.Property(e => e.Isclaimed).HasColumnName("isclaimed");
            entity.Property(e => e.Progress).HasColumnName("progress");

            entity.HasOne(d => d.Achievement).WithMany(p => p.Playerachievements)
                .HasForeignKey(d => d.Achievementid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_playerachievements_achievements");

            entity.HasOne(d => d.Player).WithMany(p => p.Playerachievements)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playerachievements_playerprofiles");
        });

        modelBuilder.Entity<Playermission>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Missionid, e.Periodkey }).HasName("playermissions_pkey");

            entity.ToTable("playermissions");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Missionid).HasColumnName("missionid");
            entity.Property(e => e.Claimedat).HasColumnName("claimedat");
            entity.Property(e => e.Isclaimed).HasColumnName("isclaimed");
            entity.Property(e => e.Periodkey).HasMaxLength(8).HasDefaultValue("").HasColumnName("periodkey");
            entity.Property(e => e.CurrentStreak).HasColumnName("currentstreak");
            entity.Property(e => e.Progress).HasColumnName("progress");

            entity.HasOne(d => d.Mission).WithMany(p => p.Playermissions)
                .HasForeignKey(d => d.Missionid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_playermissions_missions");

            entity.HasOne(d => d.Player).WithMany(p => p.Playermissions)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playermissions_playerprofiles");
        });
    }
}
