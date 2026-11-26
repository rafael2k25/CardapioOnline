using CardapioAdmin.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using CardapioAdmin.Security;

namespace CardapioAdmin.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Loja> Lojas => Set<Loja>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Loja>(entity =>
        {
            entity.HasKey(loja => loja.Id);
            entity.Property(loja => loja.Nome).HasMaxLength(120).IsRequired();
            entity.Property(loja => loja.Slug).HasMaxLength(100).IsRequired();
            entity.Property(loja => loja.LogoUrl).HasMaxLength(500);
            entity.Property(loja => loja.Ativa).HasDefaultValue(true);
            entity.Property(loja => loja.CriadaEmUtc)
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(loja => loja.Slug).IsUnique();
            entity.HasMany(loja => loja.Usuarios)
                .WithOne(usuario => usuario.Loja)
                .HasForeignKey(usuario => usuario.LojaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(usuario => usuario.Nome).HasMaxLength(120).IsRequired();
            entity.HasIndex(usuario => usuario.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("EmailIndex");
        });
    }
}
