using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map lessons, drills, their links, and recorded player technique data.</summary>
    static void ConfigureTraining(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Drill>(entity =>
        {
            entity.HasKey(e => e.Drillid).HasName("drills_pkey");

            entity.ToTable("drills");

            entity.Property(e => e.Drillid).HasColumnName("drillid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Drillname)
                .HasMaxLength(254)
                .HasColumnName("drillname");
            entity.Property(e => e.Techniqueid).HasColumnName("techniqueid");

            entity.HasOne(d => d.Technique).WithMany(p => p.Drills)
                .HasForeignKey(d => d.Techniqueid)
                .HasConstraintName("fk_drills_techniques");
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.HasKey(e => e.Lessonid).HasName("lessons_pkey");

            entity.ToTable("lessons");

            entity.Property(e => e.Lessonid).HasColumnName("lessonid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Lessonname)
                .HasMaxLength(254)
                .HasColumnName("lessonname");
        });

        modelBuilder.Entity<Lessondrill>(entity =>
        {
            entity.HasKey(e => new { e.Lessonid, e.Drillid }).HasName("lessondrills_pkey");

            entity.ToTable("lessondrills");

            entity.Property(e => e.Lessonid).HasColumnName("lessonid");
            entity.Property(e => e.Drillid).HasColumnName("drillid");
            entity.Property(e => e.Target).HasColumnName("target");

            entity.HasOne(d => d.Drill).WithMany(p => p.Lessondrills)
                .HasForeignKey(d => d.Drillid)
                .HasConstraintName("fk_lessondrills_drills");

            entity.HasOne(d => d.Lesson).WithMany(p => p.Lessondrills)
                .HasForeignKey(d => d.Lessonid)
                .HasConstraintName("fk_lessondrills_lessons");
        });

        modelBuilder.Entity<Playerlessondrill>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Lessonid, e.Drillid }).HasName("playerlessondrills_pkey");

            entity.ToTable("playerlessondrills");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Lessonid).HasColumnName("lessonid");
            entity.Property(e => e.Drillid).HasColumnName("drillid");
            entity.Property(e => e.Isclaimedreward).HasColumnName("isclaimedreward");
            entity.Property(e => e.Score).HasColumnName("score");

            entity.HasOne(d => d.LessonDrill).WithMany(p => p.Playerlessondrills)
                .HasForeignKey(d => new { d.Lessonid, d.Drillid })
                .HasConstraintName("fk_playerlessondrills_lessondrills");

            entity.HasOne(d => d.Player).WithMany(p => p.Playerlessondrills)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playerlessondrills_playerprofiles");
        });

        modelBuilder.Entity<Playertechniquemastery>(entity =>
        {
            entity.HasKey(e => new { e.Playerid, e.Techniqueid }).HasName("playertechniquemastery_pkey");

            entity.ToTable("playertechniquemastery");

            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Techniqueid).HasColumnName("techniqueid");
            entity.Property(e => e.Lastupdatedat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("lastupdatedat");
            entity.Property(e => e.Masteryscore)
                .HasComputedColumnSql("\nCASE\n    WHEN (totalattempts = 0) THEN 0\n    ELSE (((((totalattempts - totalerrors) * 100) / totalattempts))::smallint)::integer\nEND", true)
                .HasColumnName("masteryscore");
            entity.Property(e => e.Totalattempts).HasColumnName("totalattempts");
            entity.Property(e => e.Totalerrors).HasColumnName("totalerrors");

            entity.HasOne(d => d.Player).WithMany(p => p.Playertechniquemasteries)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playertechniquemastery_playerprofiles");

            entity.HasOne(d => d.Technique).WithMany(p => p.Playertechniquemasteries)
                .HasForeignKey(d => d.Techniqueid)
                .HasConstraintName("fk_playertechniquemastery_techniques");
        });

        modelBuilder.Entity<Playertechniqueserror>(entity =>
        {
            entity.HasKey(e => e.Errorlogid).HasName("playertechniqueserrors_pkey");

            entity.ToTable("playertechniqueserrors");

            entity.Property(e => e.Errorlogid).HasColumnName("errorlogid");
            entity.Property(e => e.Coachingtip).HasColumnName("coachingtip");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");
            entity.Property(e => e.Errortype)
                .HasMaxLength(50)
                .HasColumnName("errortype");
            entity.Property(e => e.Lessonid).HasColumnName("lessonid");
            entity.Property(e => e.Matchid).HasColumnName("matchid");
            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Techniqueid).HasColumnName("techniqueid");

            entity.HasOne(d => d.Lesson).WithMany(p => p.Playertechniqueserrors)
                .HasForeignKey(d => d.Lessonid)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_playertechniqueserrors_lessons");

            entity.HasOne(d => d.Match).WithMany(p => p.Playertechniqueserrors)
                .HasForeignKey(d => d.Matchid)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_playertechniqueserrors_gamematches");

            entity.HasOne(d => d.Player).WithMany(p => p.Playertechniqueserrors)
                .HasForeignKey(d => d.Playerid)
                .HasConstraintName("fk_playertechniqueserrors_playerprofiles");

            entity.HasOne(d => d.Technique).WithMany(p => p.Playertechniqueserrors)
                .HasForeignKey(d => d.Techniqueid)
                .HasConstraintName("fk_playertechniqueserrors_techniques");
        });

        modelBuilder.Entity<Technique>(entity =>
        {
            entity.HasKey(e => e.Techniqueid).HasName("techniques_pkey");

            entity.ToTable("techniques");

            entity.HasIndex(e => e.Techniquename, "techniques_techniquename_key").IsUnique();

            entity.Property(e => e.Techniqueid).HasColumnName("techniqueid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Techniquename)
                .HasMaxLength(254)
                .HasColumnName("techniquename");
        });
    }
}
