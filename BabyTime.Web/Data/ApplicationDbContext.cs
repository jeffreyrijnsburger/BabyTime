using BabyTime.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<BabyProfile> BabyProfiles => Set<BabyProfile>();

    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();

    public DbSet<DashboardMemo> DashboardMemos => Set<DashboardMemo>();

    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public DbSet<PurchaseItem> PurchaseItems => Set<PurchaseItem>();

    public DbSet<BabyPhoto> BabyPhotos => Set<BabyPhoto>();

    public DbSet<UploadedFile> UploadedFiles => Set<UploadedFile>();

    public DbSet<RelatedLink> RelatedLinks => Set<RelatedLink>();

    public DbSet<FeedingSession> FeedingSessions => Set<FeedingSession>();

    public DbSet<PumpingSession> PumpingSessions => Set<PumpingSession>();
    public DbSet<SharedReminder> SharedReminders => Set<SharedReminder>();

    public DbSet<WeightMeasurement> WeightMeasurements => Set<WeightMeasurement>();

    public DbSet<HealthMeasurement> HealthMeasurements => Set<HealthMeasurement>();

    public DbSet<TrustedAndroidDevice> TrustedAndroidDevices => Set<TrustedAndroidDevice>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<FeedingSession>(feeding =>
        {
            feeding.Property(x => x.Revision).IsConcurrencyToken();
            feeding.Property(x => x.Notes).HasMaxLength(1000);
            feeding.Property(x => x.TemperatureCelsius).HasPrecision(4, 1);
            feeding.HasOne(x => x.BabyProfile).WithMany().HasForeignKey(x => x.BabyProfileId).OnDelete(DeleteBehavior.Restrict);
            feeding.HasOne(x => x.CreatedByUser).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            feeding.HasIndex(x => new { x.BabyProfileId, x.StartedAt });
            feeding.HasIndex(x => x.BabyProfileId).IsUnique().HasFilter("\"CompletedAt\" IS NULL");
            feeding.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Feeding_Durations", "\"LeftMilliseconds\" >= 0 AND \"RightMilliseconds\" >= 0");
                table.HasCheckConstraint("CK_Feeding_Timer", "(\"ActiveSide\" IS NULL AND \"SegmentStartedAt\" IS NULL) OR (\"ActiveSide\" IS NOT NULL AND \"SegmentStartedAt\" IS NOT NULL AND \"CompletedAt\" IS NULL)");
            });
        });

        builder.Entity<PumpingSession>(pumping =>
        {
            pumping.Property(x => x.Revision).IsConcurrencyToken();
            pumping.Property(x => x.DurationMinutes).HasPrecision(5, 1);
            pumping.Property(x => x.LeftMl).HasPrecision(5, 1);
            pumping.Property(x => x.RightMl).HasPrecision(5, 1);
            pumping.Property(x => x.Notes).HasMaxLength(1000);
            pumping.HasOne<BabyProfile>().WithMany().HasForeignKey(x => x.BabyProfileId).OnDelete(DeleteBehavior.Restrict);
            pumping.HasIndex(x => new { x.BabyProfileId, x.PumpedAt });
            pumping.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Pumping_Duration", "\"DurationMinutes\" IS NULL OR \"DurationMinutes\" BETWEEN 0 AND 1440");
                table.HasCheckConstraint("CK_Pumping_Volumes",
                    "(\"LeftMl\" IS NOT NULL OR \"RightMl\" IS NOT NULL) AND " +
                    "(\"LeftMl\" IS NULL OR \"LeftMl\" >= 0) AND (\"RightMl\" IS NULL OR \"RightMl\" >= 0)");
            });
        });

        builder.Entity<WeightMeasurement>(weight =>
        {
            weight.Property(x => x.Revision).IsConcurrencyToken();
            weight.HasOne(x => x.BabyProfile).WithMany().HasForeignKey(x => x.BabyProfileId).OnDelete(DeleteBehavior.Restrict);
            weight.HasIndex(x => new { x.BabyProfileId, x.MeasuredAt });
            weight.ToTable(table => table.HasCheckConstraint("CK_Weight_Grams", "\"Grams\" BETWEEN 1 AND 99999"));
        });

        builder.Entity<HealthMeasurement>(measurement =>
        {
            measurement.Property(x => x.Revision).IsConcurrencyToken();
            measurement.Property(x => x.Value).HasPrecision(4, 1);
            measurement.HasOne(x => x.BabyProfile).WithMany().HasForeignKey(x => x.BabyProfileId).OnDelete(DeleteBehavior.Restrict);
            measurement.HasIndex(x => new { x.BabyProfileId, x.Kind, x.MeasuredAt });
            measurement.ToTable(table => table.HasCheckConstraint("CK_HealthMeasurement_Value",
                "(\"Kind\" = 1 AND \"Value\" BETWEEN 0 AND 100) OR (\"Kind\" = 2 AND \"Value\" BETWEEN 0.1 AND 300)"));
        });

        builder.Entity<TrustedAndroidDevice>(device =>
        {
            device.Property(x => x.Name).HasMaxLength(96).IsRequired();
            device.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            device.HasIndex(x => new { x.UserId, x.TrustedAt });
        });

        builder.Entity<ApplicationUser>()
            .Property(user => user.DisplayName)
            .HasMaxLength(120)
            .IsRequired();

        builder.Entity<ApplicationUser>()
            .Property(user => user.LoginStartPage)
            .HasMaxLength(32);

        builder.Entity<ApplicationUser>()
            .Property(user => user.ThemeColor)
            .HasMaxLength(7);

        builder.Entity<BabyProfile>()
            .HasIndex(profile => profile.Nickname);

        builder.Entity<ChecklistItem>()
            .HasOne(item => item.AssignedUser)
            .WithMany()
            .HasForeignKey(item => item.AssignedUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ChecklistItem>()
            .HasOne(item => item.CreatedByUser)
            .WithMany()
            .HasForeignKey(item => item.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ChecklistItem>()
            .HasIndex(item => new { item.Status, item.Category, item.Priority, item.DueDate });

        builder.Entity<ChecklistItem>()
            .Property(item => item.PhotoPath)
            .HasMaxLength(260);

        builder.Entity<ChecklistItem>()
            .Property(item => item.PhotoFileName)
            .HasMaxLength(160);

        builder.Entity<DashboardMemo>()
            .Property(memo => memo.Text)
            .HasMaxLength(280)
            .IsRequired();

        builder.Entity<DashboardMemo>()
            .HasOne(memo => memo.CreatedByUser)
            .WithMany()
            .HasForeignKey(memo => memo.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ChatMessage>()
            .Property(message => message.Text)
            .HasMaxLength(1200)
            .IsRequired();

        builder.Entity<ChatMessage>()
            .HasOne(message => message.CreatedByUser)
            .WithMany()
            .HasForeignKey(message => message.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ChatMessage>()
            .HasIndex(message => message.CreatedAt);

        builder.Entity<PurchaseItem>()
            .Property(item => item.Title)
            .HasMaxLength(160)
            .IsRequired();

        builder.Entity<PurchaseItem>()
            .Property(item => item.Notes)
            .HasMaxLength(1000);

        builder.Entity<PurchaseItem>()
            .Property(item => item.EstimatedPrice)
            .HasPrecision(10, 2);

        builder.Entity<PurchaseItem>()
            .HasIndex(item => new { item.IsPurchased, item.Category, item.SortOrder });

        builder.Entity<BabyPhoto>()
            .Property(photo => photo.Path)
            .HasMaxLength(260)
            .IsRequired();

        builder.Entity<BabyPhoto>()
            .Property(photo => photo.OriginalFileName)
            .HasMaxLength(160)
            .IsRequired();

        builder.Entity<BabyPhoto>()
            .Property(photo => photo.Caption)
            .HasMaxLength(160);

        builder.Entity<BabyPhoto>()
            .HasIndex(photo => photo.CreatedAt);

        builder.Entity<UploadedFile>()
            .Property(file => file.Path)
            .HasMaxLength(260)
            .IsRequired();

        builder.Entity<UploadedFile>()
            .Property(file => file.OriginalFileName)
            .HasMaxLength(180)
            .IsRequired();

        builder.Entity<UploadedFile>()
            .Property(file => file.ContentType)
            .HasMaxLength(160)
            .IsRequired();

        builder.Entity<UploadedFile>()
            .HasIndex(file => file.CreatedAt);

        builder.Entity<RelatedLink>()
            .Property(link => link.Title)
            .HasMaxLength(160)
            .IsRequired();

        builder.Entity<RelatedLink>()
            .Property(link => link.Url)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Entity<RelatedLink>()
            .HasIndex(link => new { link.OwnerType, link.OwnerId, link.SortOrder });
    }
}
