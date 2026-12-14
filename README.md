# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

**Öğrenci No:** B231210039  
**Ad Soyad:** Şura DOĞAN  
**Ders Grubu:** 1. Öğretim B Grubu  
**GitHub:** https://github.com/shuradogan/VetKlinik

## 1. Proje Tanıtımı

VetKlinik, tek bir veteriner kliniği (Pati Dostu Veteriner Kliniği) için geliştirilmiş bir randevu ve hasta takip sistemidir. Hayvan sahipleri sisteme üye olur, evcil hayvanlarını ve aşı kayıtlarını ekler, hekimin müsaitliğine göre randevu alır. Veteriner hekimler kendi randevularını onaylar ya da reddeder ve tamamlanan muayeneler için not girer. Admin; hizmetleri, hekimleri, klinik çalışma saatlerini ve raporları yönetir.

Uygulama ayrıca bir MCP (Model Context Protocol) sunucusu içerir. Böylece bir yapay zekâ asistanı, kullanıcının adına "Pamuk'un bir sonraki aşısı ne zaman?" gibi soruları doğrudan bu uygulamadan cevaplayabilir ya da randevu talebi oluşturabilir.

Öne çıkan özellikler:

- Hekim müsaitliği, klinik çalışma saatleri ve **hizmet süresi** dikkate alınarak çakışma kontrolü yapılan randevu sistemi
- Randevu onay mekanizması: Bekliyor → Onaylandı / Reddedildi → Tamamlandı (muayene notu ile)
- Aşı kayıtları, yaklaşan aşı takvimi ve evcil hayvan fotoğrafı yükleme
- LINQ sorguları kullanan, DTO döndüren REST API
- JWT token ile korunan, 5 araçlı MCP sunucusu
- MVC sayfaları, REST API ve MCP araçlarının ortak kullandığı servis katmanı (iş kuralları tek yerde)

## 2. Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10), C#, Entity Framework Core 10 (Code First, Migration), SQLite, LINQ, ASP.NET Core Identity, JWT Bearer, ModelContextProtocol.AspNetCore 2.4, Bootstrap 5, jQuery Validation, JavaScript (fetch).

## 3. Roller ve Giriş Bilgileri

| Rol | E-posta | Şifre | Yetkiler |
|---|---|---|---|
| Admin | b231210039@sakarya.edu.tr | sau | Tüm CRUD işlemleri, randevu onay/ret, raporlar, klinik ayarları |
| Veteriner | vet@klinik.com | vet123 | Kendi randevularını onaylar/reddeder, muayene notu girer |
| Üye (hayvan sahibi) | Kayıt sayfasından | — | Evcil hayvan ve aşı kaydı, randevu alma ve iptal |

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibi"
    AspNetUsers |o--o| Veteriner : "giris hesabi"
    Veteriner }o--o{ Hizmet : "verebildigi"
    Veteriner ||--o{ Musaitlik : "calisma saatleri"
    Veteriner ||--o{ Randevu : "hekim"
    Hizmet ||--o{ Randevu : "hizmet"
    EvcilHayvan ||--o{ Randevu : "hasta"
    EvcilHayvan ||--o{ AsiKaydi : "asilar"

    AspNetUsers {
        string Id PK
        string Email
        string AdSoyad
    }
    Klinik {
        int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlanlari
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

- **Veteriner – Hizmet:** çoka çok ilişki (ara tablo `VeterinerHizmetleri`).
- **Randevu:** evcil hayvan, hekim ve hizmete bağlıdır. Randevu anındaki süre ve ücret ayrıca saklanır; hizmetin fiyatı sonradan değişse de eski randevu bozulmaz.
- **Musaitlik:** hekimin haftalık çalışma aralıklarıdır. Randevu yalnızca bu aralıklar ve klinik çalışma saatleri içinde alınabilir.
- **Klinik:** tek kayıt; klinik bilgileri ve çalışma saatleri Admin panelinden değiştirilir.

## 5. Ekran Görüntüleri

| | |
|---|---|
| ![Ana sayfa](docs/ana-sayfa.png) | ![Üye ol](docs/uye-ol.png) |
| ![Evcil hayvan detayı](docs/evcil-hayvan-detay.png) | ![Randevu al](docs/randevu-al.png) |
| ![Çakışma uyarısı](docs/cakisma-uyarisi.png) | ![Hekim paneli](docs/hekim-paneli.png) |
| ![Admin paneli](docs/admin-paneli.png) | ![Yetki testi](docs/yetki-testi.png) |

## 6. REST API

| Metot | Adres | Kim erişebilir | Durum kodları |
|---|---|---|---|
| GET | `/api/veterinerler?hizmetId=` | Herkes | 200 |
| GET | `/api/veterinerler/{id}` | Herkes | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | 200, 400, 404 |
| GET | `/api/randevular/uygun-saatler?hizmetId=&tarih=` | Herkes | 200, 400, 404 |
| GET | `/api/randevular/{id}` | Giriş yapmış (çerez veya token) | 200, 401, 404 |
| POST | `/api/randevular` | Üye | 201, 400, 401, 403 |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Giriş yapmış | 200, 401, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | 200, 400, 401, 403 |

Tüm uçlar entity yerine DTO döndürür. Filtreleme ve raporlama LINQ ile yapılır (örneğin hizmet raporu `GroupBy` ile veritabanında gruplanır).

### Örnek istek ve cevap 1: belirli bir tarihte uygun hekimler

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-16
```

```http
HTTP/1.1 200 OK
Content-Type: application/json

[
  {
    "veterinerId": 1,
    "veterinerAdi": "Dr. Elif Kaya",
    "bosSaatSayisi": 25,
    "ilkBosSaat": "2026-12-16T09:00:00",
    "sonBosSaat": "2026-12-16T16:30:00"
  }
]
```

### Örnek istek ve cevap 2: randevu oluşturma

```http
POST /api/randevular
Authorization: Bearer <token>
Content-Type: application/json

{ "evcilHayvanId": 2, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-16T12:00:00" }
```

```http
HTTP/1.1 201 Created
Content-Type: application/json
Location: http://localhost:5150/api/randevular/2

{
  "id": 2,
  "evcilHayvan": "Pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Dr. Elif Kaya",
  "baslangic": "2026-12-16T12:00:00",
  "bitis": "2026-12-16T12:30:00",
  "sureDakika": 30,
  "ucret": 750.0,
  "durum": "Bekliyor"
}
```

Aynı saat için tekrar istek gönderilince `400 Bad Request` ve çakışmanın nedeni döner:

```http
HTTP/1.1 400 Bad Request
Content-Type: application/json

{ "mesaj": "Bu saat dolu: Dr. Elif Kaya hekimin 12:00-12:30 arasında başka bir randevusu var." }
```

![API cevabı](docs/api-cevap.png)

## 7. MCP Sunucusu

- **Adres:** `http://localhost:5150/mcp` (Streamable HTTP)
- **Kimlik doğrulama:** Kullanıcı siteye giriş yapıp "MCP Token" sayfasından bir JWT üretir. İstemci her istekte `Authorization: Bearer <token>` başlığını gönderir. Token olmadan uç `401` döner.
- **Veri güvenliği:** Araçlar token'daki kullanıcı kimliğini kullanır ve yalnızca o kullanıcının hayvanlarına ve randevularına erişir.
- **Ortak servis katmanı:** Araçlar MVC sayfaları ve REST API ile aynı servisleri (`IRandevuService`, `IAsiService`, `IEvcilHayvanService`) kullanır.

| Araç | Açıklama |
|---|---|
| `hizmetler_listesi` | Hizmetleri numara, süre ve ücretle listeler |
| `hayvanlarim` | Kullanıcının evcil hayvanlarını listeler |
| `uygun_saatler(hizmetId, tarih)` | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | "Bekliyor" durumunda randevu oluşturur (veri yazan araç); çakışma varsa nedenini açıklar |

MCP Inspector ile test:

![MCP araç listesi](docs/mcp-araclar.png)
![asi_takvimi çağrısı](docs/mcp-asi-takvimi.png)
![randevu_olustur çakışma cevabı](docs/mcp-cakisma.png)

## 8. Güvenlik ve Yetkilendirme

- Üç rol: Admin, Veteriner, Uye. Sayfalar `[Authorize(Roles = ...)]` ile korunur.
- Sahiplik kontrolü: Bir üye, adres çubuğunda id değiştirerek başka bir üyenin hayvanını, aşı kaydını veya randevusunu göremez; bu durumda 404 döner.
- CSRF koruması (`[ValidateAntiForgeryToken]`) ve overposting koruması (`[Bind]`, sahip bilgisinin formdan alınmaması).
- İstemci ve sunucu taraflı doğrulama (Data Annotations + jQuery Validation).
- JWT imza anahtarı depoda değil, `dotnet user-secrets` ile saklanır.

## 9. Kurulum

```bash
git clone https://github.com/shuradogan/VetKlinik.git
cd VetKlinik/VetKlinik
dotnet user-secrets set "Jwt:Key" "<en az 32 karakterlik rastgele bir metin>"   # isteğe bağlı
dotnet run --launch-profile http
```

Veritabanı (SQLite) ilk çalıştırmada otomatik oluşturulur; roller, admin hesabı, örnek hizmetler ve örnek hekim eklenir. Uygulama `http://localhost:5150` adresinde açılır.
