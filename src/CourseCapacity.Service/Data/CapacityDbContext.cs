using Microsoft.EntityFrameworkCore;
using CourseCapacity.Service.Models;

namespace CourseCapacity.Service.Data;

public class CapacityDbContext : DbContext
{
    public CapacityDbContext(
        DbContextOptions<CapacityDbContext> options)
        : base(options)
    {
    }

    public DbSet<Course> Courses => Set<Course>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Course>()
            .ToTable("Courses");

        modelBuilder.Entity<Course>()
            .Ignore(c => c.RemainingSeats);
    }
}