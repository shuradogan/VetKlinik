using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbSeeder
{
    // ÖNEMLİ: OGRENCINO yerine kendi öğrenci numaranı yaz. Ödevde istenen şifre: sau
    private const string AdminEposta = "b231210039@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync(); // bekleyen migration'ları uygular

        // 1) Roller
        var rolYonetici = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
        {
            if (!await rolYonetici.RoleExistsAsync(rol))
                await rolYonetici.CreateAsync(new IdentityRole(rol));
        }

        // 2) Admin kullanıcısı
        var kullaniciYonetici = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await kullaniciYonetici.FindByEmailAsync(AdminEposta) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = AdminEposta, Email = AdminEposta,
                AdSoyad = "Sistem Yöneticisi", EmailConfirmed = true
            };
            var sonuc = await kullaniciYonetici.CreateAsync(admin, AdminSifre);
            if (sonuc.Succeeded)
                await kullaniciYonetici.AddToRoleAsync(admin, Roller.Admin);
        }

        // 3) Klinik ve hizmetler (kendi örneklerinle değiştirebilirsin)
        if (!await db.Klinikler.AnyAsync())
            db.Klinikler.Add(new Klinik { Ad = "Pati Dostu Veteriner Kliniği", Adres = "Serdivan / Sakarya", Telefon = "0264 000 00 00" });

        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 750 },
                new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 15, Ucret = 500 },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 6000 },
                new Hizmet { Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2500 },
                new Hizmet { Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900 });
        }
        await db.SaveChangesAsync();

        // 4) Örnek veteriner hesabı (giriş: vet@klinik.com / vet123)
        const string vetEposta = "vet@klinik.com";
        if (await kullaniciYonetici.FindByEmailAsync(vetEposta) is null)
        {
            var vetKullanici = new ApplicationUser
            {
                UserName = vetEposta, Email = vetEposta,
                AdSoyad = "Dr. Elif Kaya", EmailConfirmed = true
            };
            var sonuc = await kullaniciYonetici.CreateAsync(vetKullanici, "vet123");
            if (sonuc.Succeeded)
            {
                await kullaniciYonetici.AddToRoleAsync(vetKullanici, Roller.Veteriner);
                var vet = new Veteriner
                {
                    AdSoyad = vetKullanici.AdSoyad,
                    UzmanlikAlanlari = "Küçük hayvan, Cerrahi",
                    KullaniciId = vetKullanici.Id,
                    Hizmetler = await db.Hizmetler.ToListAsync()
                };
                // Hafta içi 09:00-17:00
                foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
                    vet.Musaitlikler.Add(new Musaitlik { Gun = gun, BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });

                db.Veterinerler.Add(vet);
                await db.SaveChangesAsync();
            }
        }
    }
}