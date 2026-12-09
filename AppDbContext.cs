using Microsoft.EntityFrameworkCore;

namespace AemEnersolSync;

public class AppDbContext : DbContext
{
    public const string DefaultConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=AemEnersolDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<Well> Wells => Set<Well>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(DefaultConnectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Platform>(entity =>
        {
            entity.ToTable("Platform");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedNever();
            entity.Property(p => p.PlatformName).HasMaxLength(200);
        });

        modelBuilder.Entity<Well>(entity =>
        {
            entity.ToTable("Well");
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Id).ValueGeneratedNever();
            entity.Property(w => w.UniqueName).HasMaxLength(200);

            entity.HasOne(w => w.Platform)
                .WithMany(p => p.Wells)
                .HasForeignKey(w => w.PlatformId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}