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

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
    }
}