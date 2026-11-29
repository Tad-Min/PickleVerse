using System;
using Entities.Models;
using Microsoft.EntityFrameworkCore;

namespace Repositories.Context;

public partial class PickleVerseContext : DbContext
{
    /// <summary>Create the context using its fallback PostgreSQL configuration.</summary>
    public PickleVerseContext()
    {
    }

    /// <summary>Create the context with the injected PostgreSQL options.</summary>
    public PickleVerseContext(DbContextOptions<PickleVerseContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Achievement> Achievements { get; set; }

    public virtual DbSet<Blockeduser> Blockedusers { get; set; }

    public virtual DbSet<Cosmetic> Cosmetics { get; set; }

    public virtual DbSet<Currency> Currencies { get; set; }

    public virtual DbSet<Drill> Drills { get; set; }

    public virtual DbSet<Friendrequest> Friendrequests { get; set; }

    public virtual DbSet<Friendship> Friendships { get; set; }

    public virtual DbSet<Lesson> Lessons { get; set; }

    public virtual DbSet<Lessondrill> Lessondrills { get; set; }

    public virtual DbSet<Gamematch> Gamematches { get; set; }
    public virtual DbSet<Matchscore> Matchscores { get; set; }
    public virtual DbSet<Ratingledger> Ratingledgers { get; set; }

    public virtual DbSet<Matchhistoryreplay> Matchhistoryreplays { get; set; }

    public virtual DbSet<Mission> Missions { get; set; }

    public virtual DbSet<Playerachievement> Playerachievements { get; set; }

    public virtual DbSet<Playercosmetic> Playercosmetics { get; set; }

    public virtual DbSet<Playercurrency> Playercurrencies { get; set; }

    public virtual DbSet<Playerlessondrill> Playerlessondrills { get; set; }

    public virtual DbSet<Gamematchplayer> Gamematchplayers { get; set; }

    public virtual DbSet<Playermission> Playermissions { get; set; }

    public virtual DbSet<Playerprofile> Playerprofiles { get; set; }

    public virtual DbSet<Playertechniquemastery> Playertechniquemasteries { get; set; }

    public virtual DbSet<Playertechniqueserror> Playertechniqueserrors { get; set; }

    public virtual DbSet<Refreshtoken> Refreshtokens { get; set; }

    public virtual DbSet<Reportplayerinmatch> Reportplayerinmatches { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Technique> Techniques { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Verificationemail> Verificationemails { get; set; }

    /// <summary>Use the fallback PostgreSQL connection environment variable when DI has supplied no DbContext options.</summary>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? throw new InvalidOperationException("Configure the PostgreSQL connection through dependency injection or ConnectionStrings__DefaultConnection.");
            optionsBuilder.UseNpgsql(connection);
        }
    }

    /// <summary>Assemble the PostgreSQL extensions and EF Core mappings for the backend model.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("pgcrypto");
        ConfigureRecovery(modelBuilder);

        ConfigureAccounts(modelBuilder);
        ConfigureRelationships(modelBuilder);
        ConfigureEconomy(modelBuilder);
        ConfigureProgression(modelBuilder);
        ConfigureTraining(modelBuilder);
        ConfigureMatches(modelBuilder);

        OnModelCreatingPartial(modelBuilder);
    }

    /// <summary>Add operational and extended mappings to the base EF Core model.</summary>
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
