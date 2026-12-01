using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map matches, participant seats, per-game scores, ratings, and replay indexes.</summary>
    static void ConfigureMatches(ModelBuilder modelBuilder)
    {
        // Ánh xạ aggregate trận với participant, score, replay và rating ledger;
        // các quan hệ này là nguồn dữ liệu mà service/repository dùng để dựng lại roster và kết quả.
        modelBuilder.Entity<Gamematch>(entity =>
        {
            entity.HasKey(e => e.Matchid).HasName("gamematches_pkey");
            entity.ToTable("gamematches");
            entity.Property(e => e.Matchid).ValueGeneratedNever().HasColumnName("matchid");
            entity.Property(e => e.Kind).HasMaxLength(32).HasColumnName("kind");
            entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue(MatchStatus.Preparing).HasColumnName("status");
            entity.Property(e => e.Ratingpolicyversion).HasMaxLength(64).HasDefaultValue("legacy-v1").HasColumnName("ratingpolicyversion");
            entity.Property(e => e.Mode).HasDefaultValue((short)1).HasColumnName("mode");
            entity.Property(e => e.Photonsession).HasMaxLength(100).HasColumnName("photonsession");
            entity.Property(e => e.Searchid).HasColumnName("searchid");
            entity.Property(e => e.Region).HasMaxLength(30).HasColumnName("region");
            entity.Property(e => e.Night).HasColumnName("night");
            entity.Property(e => e.Venue).HasColumnName("venue");
            entity.Property(e => e.Createdat).HasDefaultValueSql("CURRENT_TIMESTAMP").HasColumnName("createdat");
            entity.Property(e => e.Updatedat).HasDefaultValueSql("CURRENT_TIMESTAMP").HasColumnName("updatedat");
            entity.Property(e => e.Startedat).HasColumnName("startedat");
            entity.Property(e => e.Endedat).HasColumnName("endedat");
            entity.Property(e => e.Sequence).HasColumnName("sequence");
        });

        modelBuilder.Entity<Ratingledger>(entity =>
        {
            entity.ToTable("ratingledger");
            entity.HasKey(e => new { e.Playerid, e.Matchid }).HasName("ratingledger_pkey");
            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Matchid).HasColumnName("matchid");
            entity.Property(e => e.Beforeelo).HasColumnName("beforeelo");
            entity.Property(e => e.Afterelo).HasColumnName("afterelo");
            entity.Property(e => e.Opponentelo).HasColumnName("opponentelo");
            entity.Property(e => e.Delta).HasColumnName("delta");
            entity.Property(e => e.Policyversion).HasColumnType("text").HasColumnName("policyversion");
            entity.Property(e => e.Createdat).HasDefaultValueSql("now()").HasColumnName("createdat");
            entity.HasOne(e => e.Match).WithMany(m => m.Ratingledgers).HasForeignKey(e => e.Matchid).HasConstraintName("ratingledger_matchid_fkey");
            entity.HasOne<Playerprofile>().WithMany().HasForeignKey(e => e.Playerid).HasConstraintName("ratingledger_playerid_fkey");
        });

        modelBuilder.Entity<Matchscore>(entity =>
        {
            entity.HasKey(e => new { e.Matchid, e.Gamenumber }).HasName("matchscore_pkey");
            entity.ToTable("matchscore");
            entity.Property(e => e.Matchid).HasColumnName("matchid");
            entity.Property(e => e.Gamenumber).HasColumnName("gamenumber");
            entity.Property(e => e.Teamascore).HasColumnName("teamascore");
            entity.Property(e => e.Teambscore).HasColumnName("teambscore");
            entity.Property(e => e.Teamastartside).HasColumnName("teamastartside");
            entity.Property(e => e.Completed).HasColumnName("completed");
            entity.HasOne(e => e.Match).WithMany(e => e.Matchscores).HasForeignKey(e => e.Matchid).HasConstraintName("matchscore_matchid_fkey");
        });

        modelBuilder.Entity<Matchhistoryreplay>(entity =>
        {
            entity.HasKey(e => e.Matchid).HasName("matchhistoryreplay_pkey");

            entity.ToTable("matchhistoryreplay");

            entity.Property(e => e.Matchid)
                .ValueGeneratedNever()
                .HasColumnName("matchid");
            entity.Property(e => e.Objectkey)
                .HasMaxLength(500)
                .HasColumnName("objectkey");

            entity.HasOne(d => d.Match).WithOne(p => p.Matchhistoryreplay)
                .HasForeignKey<Matchhistoryreplay>(d => d.Matchid)
                .HasConstraintName("fk_matchhistoryreplay_gamematches");
        });

        modelBuilder.Entity<Gamematchplayer>(entity =>
        {
            entity.HasKey(e => new { e.Matchid, e.Playerid }).HasName("gamematchplayers_pkey");
            entity.ToTable("gamematchplayers");
            entity.Property(e => e.Matchid).HasColumnName("matchid");
            entity.Property(e => e.Playerid).HasColumnName("playerid");
            entity.Property(e => e.Team).HasColumnName("team");
            entity.Property(e => e.Elobefore).HasColumnName("elobefore");
            entity.Property(e => e.Groupid).HasColumnName("groupid");
            entity.Property(e => e.Rosterindex).HasColumnName("rosterindex");
            entity.Property(e => e.Isreplaywriter).HasColumnName("isreplaywriter");
            entity.Property(e => e.Validreturns).HasColumnName("validreturns");
            entity.Property(e => e.Validserves).HasColumnName("validserves");
            entity.Property(e => e.Endreason).HasMaxLength(500).HasColumnName("endreason");
            entity.Property(e => e.Reportedat).HasColumnName("reportedat");
            entity.Property(e => e.Lastseenat).HasDefaultValueSql("CURRENT_TIMESTAMP").HasColumnName("lastseenat");
            entity.Property(e => e.Outcome).HasMaxLength(16).HasColumnName("outcome");
            entity.Property(e => e.Localforfeit).HasColumnName("localforfeit");
            entity.Property(e => e.Finalizedat).HasColumnName("finalizedat");
            entity.HasOne(e => e.Match).WithMany(e => e.Gamematchplayers).HasForeignKey(e => e.Matchid).HasConstraintName("gamematchplayers_matchid_fkey");
            entity.HasOne(e => e.Player).WithMany(e => e.Gamematchplayers).HasForeignKey(e => e.Playerid).HasConstraintName("gamematchplayers_playerid_fkey");
        });
    }
}
