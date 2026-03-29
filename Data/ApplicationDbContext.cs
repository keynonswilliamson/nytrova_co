using Nytrova.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Nytrova.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<PlanRequest> PlanRequests => Set<PlanRequest>();
    public DbSet<MockItineraryStep> MockItinerarySteps => Set<MockItineraryStep>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(120);
            e.Property(x => x.City).HasMaxLength(120);
            e.Property(x => x.State).HasMaxLength(64);
            e.Property(x => x.Bio).HasMaxLength(2000);
            e.Property(x => x.Vibe).HasMaxLength(128);
            e.Property(x => x.Interests).HasMaxLength(512);
            e.Property(x => x.PhotoUrl).HasMaxLength(512);
        });

        builder.Entity<Plan>(e =>
        {
            e.ToTable("Plans");
            e.Property(x => x.OwnerUserId).HasMaxLength(450);
            e.Property(x => x.MaxParticipants).HasDefaultValue(1);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.City).HasMaxLength(120);
            e.Property(x => x.State).HasMaxLength(64);
            e.Property(x => x.Budget).HasMaxLength(64);
            e.Property(x => x.VenueType).HasMaxLength(64);
            e.Property(x => x.Vibe).HasMaxLength(64);
            e.Property(x => x.LookingFor).HasMaxLength(120);
            e.Property(x => x.PreferencesNotes).HasMaxLength(2000);
            e.Property(x => x.SuggestedPlanSummary).HasMaxLength(2000);
            e.Property(x => x.EstimatedCost).HasMaxLength(64);

            e.HasIndex(x => x.OwnerUserId).HasDatabaseName("IX_Plans_OwnerUserId");
            e.HasIndex(x => x.Status).HasDatabaseName("IX_Plans_Status");
            e.HasIndex(x => x.PlanDate).HasDatabaseName("IX_Plans_PlanDate");

            e.HasMany(x => x.ItinerarySteps)
                .WithOne(x => x.Plan!)
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.PlanRequests)
                .WithOne(x => x.Plan!)
                .HasForeignKey(x => x.PlanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PlanRequest>(e =>
        {
            e.ToTable("PlanRequests");
            e.Property(x => x.RequestingUserId).HasMaxLength(450);
            e.Property(x => x.Message).HasMaxLength(1000);
            e.HasIndex(x => new { x.PlanId, x.RequestingUserId })
                .IsUnique()
                .HasDatabaseName("IX_PlanRequests_PlanId_RequestingUserId");
        });

        builder.Entity<MockItineraryStep>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.TimeHint).HasMaxLength(64);
        });
    }
}
