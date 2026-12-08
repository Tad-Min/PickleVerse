using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map friendships, friend requests, player blocks, and match reports.</summary>
    static void ConfigureRelationships(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Blockeduser>(entity =>
        {
            entity.HasKey(e => new { e.Userid, e.Blockeduserid }).HasName("blockedusers_pkey");

            entity.ToTable("blockedusers");

            entity.Property(e => e.Userid).HasColumnName("userid");
            entity.Property(e => e.Blockeduserid).HasColumnName("blockeduserid");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");

            entity.HasOne(d => d.BlockeduserNavigation).WithMany(p => p.BlockeduserBlockeduserNavigations)
                .HasForeignKey(d => d.Blockeduserid)
                .HasConstraintName("fk_blockedusers_blocked");

            entity.HasOne(d => d.User).WithMany(p => p.BlockeduserUsers)
                .HasForeignKey(d => d.Userid)
                .HasConstraintName("fk_blockedusers_user");
        });

        modelBuilder.Entity<Friendrequest>(entity =>
        {
            entity.HasKey(e => e.Requestid).HasName("friendrequests_pkey");

            entity.ToTable("friendrequests");

            entity.HasIndex(e => new { e.Senderid, e.Receiverid }, "uq_sender_receiver").IsUnique();

            entity.Property(e => e.Requestid).HasColumnName("requestid");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");
            entity.Property(e => e.Receiverid).HasColumnName("receiverid");
            entity.Property(e => e.Respondedat).HasColumnName("respondedat");
            entity.Property(e => e.Senderid).HasColumnName("senderid");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasColumnName("status");

            entity.HasOne(d => d.Receiver).WithMany(p => p.FriendrequestReceivers)
                .HasForeignKey(d => d.Receiverid)
                .HasConstraintName("fk_friendrequests_receiver");

            entity.HasOne(d => d.Sender).WithMany(p => p.FriendrequestSenders)
                .HasForeignKey(d => d.Senderid)
                .HasConstraintName("fk_friendrequests_sender");
        });

        modelBuilder.Entity<Friendship>(entity =>
        {
            entity.HasKey(e => new { e.Userid1, e.Userid2 }).HasName("friendships_pkey");

            entity.ToTable("friendships");

            entity.Property(e => e.Userid1).HasColumnName("userid1");
            entity.Property(e => e.Userid2).HasColumnName("userid2");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");

            entity.HasOne(d => d.Userid1Navigation).WithMany(p => p.FriendshipUserid1Navigations)
                .HasForeignKey(d => d.Userid1)
                .HasConstraintName("fk_friendships_user1");

            entity.HasOne(d => d.Userid2Navigation).WithMany(p => p.FriendshipUserid2Navigations)
                .HasForeignKey(d => d.Userid2)
                .HasConstraintName("fk_friendships_user2");
        });

        modelBuilder.Entity<ReportCategory>(entity =>
        {
            entity.ToTable("reportcategories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(32);
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(80);
            entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(255);
            entity.Property(e => e.SortOrder).HasColumnName("sortorder");
            entity.Property(e => e.IsDelete).HasColumnName("isdelete").HasDefaultValue(false);
            entity.HasIndex(e => e.Code, "reportcategories_activecode_idx").IsUnique().HasFilter("NOT isdelete");
            entity.HasIndex(e => e.SortOrder, "reportcategories_activesortorder_idx").IsUnique().HasFilter("NOT isdelete");
        });

        modelBuilder.Entity<Reportplayerinmatch>(entity =>
        {
            entity.HasKey(e => new { e.Reporterid, e.Reportedplayerid, e.Matchid }).HasName("reportplayerinmatch_pkey");

            entity.ToTable("reportplayerinmatch");

            entity.Property(e => e.Reporterid).HasColumnName("reporterid");
            entity.Property(e => e.Reportedplayerid).HasColumnName("reportedplayerid");
            entity.Property(e => e.Matchid).HasColumnName("matchid");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");
            entity.Property(e => e.Reason)
                .HasMaxLength(254)
                .HasColumnName("reason");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'PENDING'::character varying")
                .HasColumnName("status");
            entity.Property(e => e.Updatedat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("updatedat");

            entity.HasOne(d => d.Match).WithMany(p => p.Reportplayerinmatches)
                .HasForeignKey(d => d.Matchid)
                .HasConstraintName("fk_report_gamematches");

            entity.HasOne(d => d.Reportedplayer).WithMany(p => p.ReportplayerinmatchReportedplayers)
                .HasForeignKey(d => d.Reportedplayerid)
                .HasConstraintName("fk_report_reportedplayer");

            entity.HasOne(d => d.Reporter).WithMany(p => p.ReportplayerinmatchReporters)
                .HasForeignKey(d => d.Reporterid)
                .HasConstraintName("fk_report_reporter");

            entity.HasMany(d => d.Categories).WithMany().UsingEntity(
                "reportplayerinmatchcategories",
                join => join.HasOne(typeof(ReportCategory)).WithMany().HasForeignKey("categoryid").OnDelete(DeleteBehavior.Restrict),
                join => join.HasOne(typeof(Reportplayerinmatch)).WithMany().HasForeignKey("reporterid", "reportedplayerid", "matchid"),
                join =>
                {
                    join.ToTable("reportplayerinmatchcategories");
                    join.HasKey("reporterid", "reportedplayerid", "matchid", "categoryid");
                });
        });
    }
}
