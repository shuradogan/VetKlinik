using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// IdentityDbContext: AspNetUsers, AspNetRoles gibi Identity tablolarını da oluşturur.
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tabloları için şart

        // Veteriner <-> Hizmet çoka çok: ara tablo adı VeterinerHizmetleri
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        // Hekim hesabı silinirse hekim kaydı kalır, bağlantı boşaltılır
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hekim veya hizmet yanlışlıkla silinemesin
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan).WithMany(h => h.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

        // Çakışma sorguları hızlı olsun
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });
    }
}