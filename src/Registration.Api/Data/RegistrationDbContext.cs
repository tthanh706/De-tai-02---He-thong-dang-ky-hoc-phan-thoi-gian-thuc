using Microsoft.EntityFrameworkCore;
using Registration.Api.Models;

namespace Registration.Api.Data;

public class RegistrationDbContext : DbContext
{
    public RegistrationDbContext(
        DbContextOptions<RegistrationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Models.Registration> Registrations
        => Set<Models.Registration>();

    public DbSet<User> Users => Set<User>();

    public DbSet<OutboxMessage> OutboxMessages
    => Set<OutboxMessage>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cau hinh bang OutboxMessages
        modelBuilder.Entity<OutboxMessage>()
            .HasIndex(x => x.EventId)
            .IsUnique();

        modelBuilder.Entity<OutboxMessage>()
            .HasIndex(x => new
            {
                x.PublishedAt,
                x.Id
            });

        modelBuilder.Entity<OutboxMessage>()
            .Property(x => x.EventType)
            .HasMaxLength(50)
            .IsRequired();

        modelBuilder.Entity<OutboxMessage>()
            .Property(x => x.Payload)
            .IsRequired();

        modelBuilder.Entity<Student>()
            .HasIndex(s => s.StudentCode)
            .IsUnique();

        modelBuilder.Entity<Course>()
            .HasIndex(c => c.CourseCode)
            .IsUnique();

        modelBuilder.Entity<Course>()
            .Ignore(c => c.RemainingSeats);

        modelBuilder.Entity<Models.Registration>()
            .HasIndex(r => new
            {
                r.StudentId,
                r.CourseId
            })
            .IsUnique()
            .HasFilter("\"Status\" = 'Registered'");

        modelBuilder.Entity<Models.Registration>()
            .HasOne(r => r.Student)
            .WithMany()
            .HasForeignKey(r => r.StudentId);

        modelBuilder.Entity<Models.Registration>()
            .HasOne(r => r.Course)
            .WithMany()
            .HasForeignKey(r => r.CourseId);

        // Cau hinh bang Users
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<User>()
            .Property(u => u.Username)
            .HasMaxLength(100)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.PasswordHash)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasMaxLength(20)
            .IsRequired();

        // Moi sinh vien co toi da mot tai khoan
        modelBuilder.Entity<User>()
            .HasOne(u => u.Student)
            .WithOne()
            .HasForeignKey<User>(u => u.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Kiem tra vai tro tai khoan
        modelBuilder.Entity<User>()
            .ToTable("Users", table =>
            {
                table.HasCheckConstraint(
                    "CK_Users_Role",
                    "(\"Role\" = 'Admin' AND \"StudentId\" IS NULL) OR " +
                    "(\"Role\" = 'Student' AND \"StudentId\" IS NOT NULL)");
            });
    }
}