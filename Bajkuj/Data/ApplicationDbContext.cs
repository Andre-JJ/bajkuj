using Bajkuj.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Bajkuj.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Bicykel> Bicykle => Set<Bicykel>();
    public DbSet<Prenajom> Prenajmy => Set<Prenajom>();
    public DbSet<Zmluva> Zmluvy => Set<Zmluva>();
    public DbSet<Platba> Platby => Set<Platba>();
    public DbSet<Servis> Servisy => Set<Servis>();
    public DbSet<Konverzacia> Konverzacie => Set<Konverzacia>();
    public DbSet<SpravaKonverzacie> SpravyKonverzacie => Set<SpravaKonverzacie>();
    public DbSet<Hodnotenie> Hodnotenia => Set<Hodnotenie>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // required, configures the Identity tables

        b.Entity<Bicykel>(e =>
        {
            e.Property(x => x.CenaRocne).HasPrecision(10, 2);
            e.ToTable(t => t.HasCheckConstraint("CK_Bicykel_Cena", "CenaRocne >= 0"));
            
            e.HasIndex(x => x.CisloBicykla).IsUnique();
            e.HasIndex(x => x.CisloKluca);
            e.HasIndex(x => x.VyrobneCislo);

            e.Property(x => x.CisloKluca).HasMaxLength(20);
            e.Property(x => x.VyrobneCislo).HasMaxLength(20);
            e.Property(x => x.Poznamka).HasMaxLength(500);
        });

        b.Entity<Prenajom>(e =>
        {
            e.Property(x => x.CelkovaCena).HasPrecision(10, 2);
            e.ToTable(t => t.HasCheckConstraint("CK_Prenajom_Datum", "DatumDo IS NULL OR DatumDo > DatumOd"));
        });

        b.Entity<Zmluva>(e =>
        {
            e.HasIndex(x => x.CisloZmluvy).IsUnique();
            e.HasOne(x => x.Prenajom).WithOne(p => p.Zmluva)
                .HasForeignKey<Zmluva>(x => x.PrenajomId);
        });

        b.Entity<Platba>().Property(x => x.Suma).HasPrecision(10, 2);
        b.Entity<Servis>().Property(x => x.Naklady).HasPrecision(10, 2);

        b.Entity<Konverzacia>(e =>
        {
            e.Property(x => x.Nazov).HasMaxLength(160).IsRequired();
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.Pouzivatel).WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<SpravaKonverzacie>(e =>
        {
            e.Property(x => x.Text).IsRequired();
            e.HasIndex(x => new { x.KonverzaciaId, x.DatumOdoslania });
            e.HasOne(x => x.Konverzacia).WithMany(x => x.Spravy)
                .HasForeignKey(x => x.KonverzaciaId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Odosielatel).WithMany()
                .HasForeignKey(x => x.OdosielatelId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Hodnotenie>(e =>
        {
            e.Property(x => x.Tema).HasMaxLength(40).IsRequired();
            e.Property(x => x.Komentar).HasMaxLength(500).IsRequired();
            e.HasIndex(x => new { x.UserId, x.DatumOdoslania });
            e.HasOne(x => x.Pouzivatel).WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.ToTable("Hodnotenia", table =>
                table.HasCheckConstraint("CK_Hodnotenie_Rating", "Rating >= 1 AND Rating <= 5"));
        });
    }
}
