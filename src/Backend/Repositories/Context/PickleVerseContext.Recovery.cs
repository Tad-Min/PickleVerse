using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext
{
    public DbSet<EmailChallenge> EmailChallenges { get; set; }
    /// <summary>Map the email challenge store and additional account and match fields.</summary>
    static void ConfigureRecovery(ModelBuilder model)
    {
        model.Entity<User>().Property(u => u.Authversion).HasColumnName("authversion").HasDefaultValue(0);
        model.Entity<Gamematch>().Property(m => m.Authoritymode).HasColumnName("authoritymode").HasMaxLength(16).HasDefaultValue(MatchAuthorityMode.Shared);
        model.Entity<Gamematch>().Property(m => m.Serverheartbeatat).HasColumnName("serverheartbeatat").HasColumnType("timestamp with time zone");
        model.Entity<EmailChallenge>(e =>
        {
            e.ToTable("verificationemail", table =>
            {
                table.HasCheckConstraint("verificationemail_purpose_check", "purpose IN ('VERIFY_EMAIL', 'RESET_PASSWORD')");
                table.HasCheckConstraint("verificationemail_failedattempts_check", "failedattempts >= 0");
            });
            e.HasKey(x => new { x.UserId, x.Purpose });
            e.Property(x => x.UserId).HasColumnName("userid");
            e.Property(x => x.Purpose).HasColumnName("purpose").HasMaxLength(16)
                .HasConversion(value => StatusWire.Format(value), value => StatusWire.Parse<EmailChallengePurpose>(value));
            e.Property(x => x.ChallengeId).HasColumnName("challengeid");
            e.Property(x => x.TokenHash).HasColumnName("tokenhash").HasMaxLength(64);
            e.Property(x => x.CreatedAt).HasColumnName("createdat");
            e.Property(x => x.ExpiresAt).HasColumnName("expiresat");
            e.Property(x => x.FailedAttempts).HasColumnName("failedattempts");
            e.Property(x => x.Consumed).HasColumnName("consumed");
            e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
