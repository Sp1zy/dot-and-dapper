using DotDapper.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DotDapper.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barber> Barbers => Set<Barber>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<BarberService> BarberServices => Set<BarberService>();
    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();
    public DbSet<TimeOff> TimeOff => Set<TimeOff>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingSlot> BookingSlots => Set<BookingSlot>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // All DateTimes are stored as UTC; make sure they come back with Kind = Utc.
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Barber>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(40);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Initial).HasMaxLength(2);
            e.Property(x => x.Color).HasMaxLength(32);
            e.Property(x => x.TaglineEn).HasMaxLength(80);
            e.Property(x => x.TaglineSv).HasMaxLength(80);
        });

        b.Entity<Service>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Slug).HasMaxLength(40);
            e.Property(x => x.NameEn).HasMaxLength(80);
            e.Property(x => x.NameSv).HasMaxLength(80);
            e.Property(x => x.DescriptionEn).HasMaxLength(200);
            e.Property(x => x.DescriptionSv).HasMaxLength(200);
            e.ToTable(t => t.HasCheckConstraint("CK_Service_Duration", "[DurationMinutes] > 0 AND [DurationMinutes] <= 240"));
        });

        b.Entity<BarberService>(e =>
        {
            e.HasKey(x => new { x.BarberId, x.ServiceId });
            e.HasOne(x => x.Barber).WithMany(x => x.Services).HasForeignKey(x => x.BarberId);
            e.HasOne(x => x.Service).WithMany(x => x.Barbers).HasForeignKey(x => x.ServiceId);
        });

        b.Entity<WorkingHours>(e =>
        {
            e.HasOne<Barber>().WithMany(x => x.WorkingHours).HasForeignKey(x => x.BarberId);
            e.HasIndex(x => new { x.BarberId, x.DayOfWeek });
            e.ToTable(t => t.HasCheckConstraint("CK_WorkingHours_Range", "[Start] < [End]"));
        });

        b.Entity<TimeOff>(e =>
        {
            e.HasOne<Barber>().WithMany().HasForeignKey(x => x.BarberId);
            e.HasIndex(x => new { x.BarberId, x.StartUtc });
            e.Property(x => x.Reason).HasMaxLength(200);
            e.HasMany(x => x.Slots).WithOne().HasForeignKey(x => x.TimeOffId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_TimeOff_Range", "[StartUtc] < [EndUtc]"));
        });

        b.Entity<Booking>(e =>
        {
            e.HasIndex(x => x.PublicCode).IsUnique();
            e.HasIndex(x => new { x.BarberId, x.StartUtc });
            e.Property(x => x.PublicCode).HasMaxLength(16);
            e.Property(x => x.CustomerName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Language).HasMaxLength(2);
            e.Property(x => x.CancelTokenHash).HasMaxLength(64);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Barber).WithMany().HasForeignKey(x => x.BarberId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Slots).WithOne().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
            e.ToTable(t => t.HasCheckConstraint("CK_Booking_Range", "[StartUtc] < [EndUtc]"));
        });

        b.Entity<BookingSlot>(e =>
        {
            // The double-booking guarantee: one barber can only hold a given 15-min slot once,
            // whether it's claimed by a booking or by time off.
            e.HasKey(x => new { x.BarberId, x.SlotStartUtc });
            e.HasIndex(x => x.BookingId);
            e.HasIndex(x => x.TimeOffId);
            e.HasOne<Barber>().WithMany().HasForeignKey(x => x.BarberId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_BookingSlot_Owner",
                "([BookingId] IS NOT NULL AND [TimeOffId] IS NULL) OR ([BookingId] IS NULL AND [TimeOffId] IS NOT NULL)"));
        });

        b.Entity<StaffUser>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.DisplayName).HasMaxLength(80);
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Barber).WithMany().HasForeignKey(x => x.BarberId).OnDelete(DeleteBehavior.Restrict);
            // A barber login must point at a barber; the owner's must not.
            e.ToTable(t => t.HasCheckConstraint("CK_StaffUser_Barber",
                "([Role] = 'Barber' AND [BarberId] IS NOT NULL) OR ([Role] = 'Owner' AND [BarberId] IS NULL)"));
        });

        SeedData.Apply(b);
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
