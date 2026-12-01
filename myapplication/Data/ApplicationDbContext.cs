using Microsoft.EntityFrameworkCore;
using myapplication.Models;

namespace myapplication.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Country>(entity =>
        {
            entity.ToTable("Country");
            entity.HasKey(country => country.CountryId);
            entity.Property(country => country.Name).HasMaxLength(100).IsRequired();
            entity.Property(country => country.Iso2Code).HasMaxLength(2).IsRequired();
            entity.Property(country => country.Iso3Code).HasMaxLength(3).IsRequired();
            entity.HasIndex(country => country.Name).IsUnique();
            entity.HasIndex(country => country.Iso2Code).IsUnique();
            entity.HasIndex(country => country.Iso3Code).IsUnique();
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("User");
            entity.HasKey(user => user.UserId);
            entity.Property(user => user.Username).HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(255);
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.FullName).HasMaxLength(200);
            entity.Property(user => user.Roles).HasMaxLength(500);
            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique(false);
        });
    }
}
