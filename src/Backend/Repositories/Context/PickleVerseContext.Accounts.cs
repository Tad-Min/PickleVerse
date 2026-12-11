using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    /// <summary>Map accounts, profiles, roles, email verification, and refresh tokens to PostgreSQL.</summary>
    static void ConfigureAccounts(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdminProfile>(entity =>
        {
            entity.ToTable("adminprofiles");
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.UserId).HasColumnName("userid").ValueGeneratedNever();
            entity.Property(e => e.FullName).HasColumnName("fullname").HasMaxLength(160);
            entity.Property(e => e.DateOfBirth).HasColumnName("dateofbirth");
            entity.Property(e => e.Gender).HasColumnName("gender").HasMaxLength(16);
            entity.Property(e => e.Address).HasColumnName("address").HasMaxLength(500);
            entity.Property(e => e.PhoneNumber).HasColumnName("phonenumber").HasMaxLength(32);
            entity.HasOne<User>().WithOne().HasForeignKey<AdminProfile>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_adminprofiles_users");
        });

        modelBuilder.Entity<Playerprofile>(entity =>
        {
            entity.HasKey(e => e.Userid).HasName("playerprofiles_pkey");

            entity.ToTable("playerprofiles");

            entity.HasIndex(e => e.Playername, "playerprofiles_playername_key").IsUnique();

            entity.Property(e => e.Userid)
                .ValueGeneratedNever()
                .HasColumnName("userid");
            entity.Property(e => e.Avatar)
                .HasMaxLength(80)
                .HasDefaultValueSql("'initial'::character varying")
                .HasColumnName("avatar");
            entity.Property(e => e.Revision).HasColumnName("revision");
            entity.Property(e => e.TutorialCompleted).HasColumnName("tutorialcompleted");
            entity.Property(e => e.TutorialSkipped).HasColumnName("tutorialskipped");
            entity.Property(e => e.DailyStreakEnabledAt).HasColumnName("dailystreakenabledat");
            entity.Property(e => e.RankWinStreak).HasColumnName("rankwinstreak");
            entity.Property(e => e.RankLossStreak).HasColumnName("ranklossstreak");
            entity.Property(e => e.BestWinStreak).HasColumnName("bestwinstreak");
            entity.Property(e => e.LifetimeMatches).HasColumnName("lifetimematches");
            entity.Property(e => e.LifetimePoints).HasColumnName("lifetimepoints");
            entity.Property(e => e.LifetimeReturns).HasColumnName("lifetimereturns");
            entity.Property(e => e.LifetimeServes).HasColumnName("lifetimeserves");
            entity.Property(e => e.LifetimeBotMatches).HasColumnName("lifetimebotmatches");
            entity.Property(e => e.LifetimeHumanMatches).HasColumnName("lifetimehumanmatches");
            entity.Property(e => e.LifetimeHumanWins).HasColumnName("lifetimehumanwins");
            entity.Property(e => e.LifetimeRankedWins).HasColumnName("lifetimerankedwins");
            entity.Property(e => e.LifetimeDoublesWins).HasColumnName("lifetimedoubleswins");
            entity.Property(e => e.LifetimeHigherRatedWins).HasColumnName("lifetimehigherratedwins");
            entity.Property(e => e.Daystreak).HasColumnName("daystreak");
            entity.Property(e => e.Elo)
                .HasDefaultValue(100)
                .HasColumnName("elo");
            entity.Property(e => e.Exp).HasColumnName("exp");
            entity.Property(e => e.Ismale)
                .HasDefaultValue(true)
                .HasColumnName("ismale");
            entity.Property(e => e.Level)
                .HasDefaultValue(1)
                .HasColumnName("level");
            entity.Property(e => e.Losecount).HasColumnName("losecount");
            entity.Property(e => e.Playername)
                .HasMaxLength(18)
                .HasColumnName("playername");
            entity.Property(e => e.Timeplayedseconds).HasColumnName("timeplayedseconds");
            entity.Property(e => e.Wincount).HasColumnName("wincount");
            entity.Property(e => e.Winstreak).HasColumnName("winstreak");

            entity.HasOne(d => d.User).WithOne(p => p.Playerprofile)
                .HasForeignKey<Playerprofile>(d => d.Userid)
                .HasConstraintName("fk_playerprofiles_users");
        });

        modelBuilder.Entity<Refreshtoken>(entity =>
        {
            entity.HasKey(e => e.Tokenid).HasName("refreshtokens_pkey");

            entity.ToTable("refreshtokens");

            entity.HasIndex(e => e.Tokenhash, "refreshtokens_tokenhash_key").IsUnique();

            entity.Property(e => e.Tokenid).HasColumnName("tokenid");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");
            entity.Property(e => e.Expiresat).HasColumnName("expiresat");
            entity.Property(e => e.Isrevoked).HasColumnName("isrevoked");
            entity.Property(e => e.Tokenhash)
                .HasMaxLength(254)
                .HasColumnName("tokenhash");
            entity.Property(e => e.Userid).HasColumnName("userid");

            entity.HasOne(d => d.User).WithMany(p => p.Refreshtokens)
                .HasForeignKey(d => d.Userid)
                .HasConstraintName("fk_refreshtokens_users");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Roleid).HasName("roles_pkey");

            entity.ToTable("roles");

            entity.HasIndex(e => e.Rolename, "roles_rolename_key").IsUnique();

            entity.Property(e => e.Roleid).HasColumnName("roleid");
            entity.Property(e => e.Description)
                .HasMaxLength(254)
                .HasColumnName("description");
            entity.Property(e => e.Rolename)
                .HasMaxLength(32)
                .HasColumnName("rolename");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Userid).HasName("users_pkey");

            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "users_email_key").IsUnique();

            entity.Property(e => e.Userid)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("userid");
            entity.Property(e => e.Createdat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("createdat");
            entity.Property(e => e.Email)
                .HasMaxLength(254)
                .HasColumnName("email");
            entity.Property(e => e.IsVerified)
                .HasDefaultValue(false)
                .HasColumnName("isverified");
            entity.Property(e => e.Passwordhash)
                .HasMaxLength(254)
                .HasColumnName("passwordhash");
            entity.Property(e => e.Roleid).HasColumnName("roleid");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'ACTIVE'::character varying")
                .HasColumnName("status");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .HasForeignKey(d => d.Roleid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_users_roles");
        });
    }
}
