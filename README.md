# Webteriner — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** `[ÖĞRENCİ NUMARANIZ]`
* **Adı Soyadı:** `[ADINIZ SOYADINIZ]`
* **Ders Grubu:** `[DERS GRUBUNUZ, örn: 1-A]`
* **GitHub Deposu:** https://github.com/alperendgn14/webteriner

---

## 1. Proje Hakkında

**Webteriner**, ASP.NET Core MVC (.NET 10) ile geliştirilmiş; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık ve müsaitlik çizelgelerini, evcil hayvanların aşı ve muayene geçmişini ve çakışma kontrollü randevu süreçlerini yöneten tam kapsamlı bir web uygulamasıdır.

Proje aynı servis katmanını paylaşan **üç farklı erişim kanalına** sahiptir:

1. **MVC Web Arayüzü:** Koyu/açık tema destekli, modern glassmorphism Bootstrap 5 arayüzü, hareketli aurora arka planı ve Admin panelinde Chart.js canlı rapor grafikleri.
2. **REST API:** Entity yerine DTO döndüren, LINQ tabanlı filtreleme/gruplama yapan ve doğru HTTP durum kodları (`200`, `400`, `401`, `403`, `404`) kullanan servis uçları.
3. **MCP (Model Context Protocol) Sunucusu:** Resmi `ModelContextProtocol.AspNetCore` SDK'sı ile Bearer Token korumalı, kullanıcı izolasyonlu ve 4 özel araç sunan yapay zekâ entegrasyonu.

---

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
| :--- | :--- |
| **Backend & Web** | ASP.NET Core MVC (.NET 10 LTS), C# |
| **Veritabanı & ORM** | Entity Framework Core (Code First, Migration), SQLite, LINQ |
| **Kimlik & Yetkilendirme** | ASP.NET Core Identity (Cookie + Bearer Token), Rol Bazlı Yetkilendirme, IDOR Koruması |
| **Yapay Zekâ Entegrasyonu** | `ModelContextProtocol.AspNetCore` (Streamable HTTP MCP Server) |
| **Front-end & Görselleştirme** | Bootstrap 5, HTML5, CSS3 (Glassmorphism + Dark/Light Mode), JavaScript, jQuery, Chart.js |

---

## 3. Roller ve Güvenlik Mimarisi

Sistemde 3 temel rol ve katı veri izolasyonu uygulanmıştır:

* **Admin:** Klinik, Hizmet, Veteriner Hekim, Müsaitlik yönetimi; tüm randevuları görüntüleme/onaylama/reddetme ve ciro raporlarına erişim.
* **Veteriner:** Yalnızca kendisine atanan randevuları görüntüleme, onaylama/reddetme, tamamlanan randevulara muayene notu girme ve hasta aşı kayıtlarını inceleme.
* **Üye (Hayvan Sahibi):** Kendi evcil hayvanlarını ve aşı kayıtlarını yönetme, uygun hekim ve saatlere çakışma kontrollü randevu alma.

**IDOR Koruması:** Tüm MVC controller'ları, REST API uçları ve MCP araçları `ClaimTypes.NameIdentifier` üzerinden oturum sahibi kullanıcı kimliğini servis katmanında doğrular. Bir üye adres çubuğundan veya MCP parametresinden ID değiştirerek başka bir üyenin hayvanını, aşısını veya randevusunu görüntüleyemez/değiştiremez.

---

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    UygulamaKullanicisi ||--o{ EvcilHayvan : "sahiptir"
    UygulamaKullanicisi ||--o| Veteriner : "hesabi_olabilir"
    Klinik ||--o{ Veteriner : "calistirir"
    Veteriner ||--o{ VeterinerHizmet : "verir"
    Hizmet ||--o{ VeterinerHizmet : "sunulur"
    Veteriner ||--o{ VeterinerMusaitlik : "mesai_tanimlar"
    EvcilHayvan ||--o{ AsiKaydi : "asi_gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu_alir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "uygulanir"

    UygulamaKullanicisi {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string CalismaSaatleri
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
        string UzmanlikAlani
        int KlinikId FK
        string KullaniciId FK
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

---

## 5. Ekran Görüntüleri

### Ana Sayfa (Açık ve Koyu Tema)
Hareketli aurora arka planı, glassmorphism kart yapısı ve `localStorage` destekli koyu/açık tema geçişi.

![Webteriner Ana Sayfa Açık Tema](docs/screenshots/01-anasayfa-acik.png)
![Webteriner Ana Sayfa Koyu Tema](docs/screenshots/02-anasayfa-koyu.png)

### Evcil Hayvan & Aşı Karnesi
Hayvan sahiplerinin kendi evcil hayvanlarının profilini, aşı takvimini ve geçmiş muayene notlarını takip ettiği ekran.

![Evcil Hayvan ve Aşı Karnesi](docs/screenshots/03-evcil-hayvan-asi.png)

### Randevu Sistemi (Saat Kontrolü, Çakışma Engelleme & Detay)
Seçilen hizmetin süresi ve hekimin müsaitlik çizelgesine göre boş saatlerin listelenmesi, mesai dışı/çakışan randevuların engellenmesi ve onay/detay akışı.

* **Yeni Randevu Alma ve Müsait Saatler:**
![Yeni Randevu Alma](docs/screenshots/04-randevu-alma.png)

* **Randevu Çakışma Kontrolü:**
![Randevu Çakışma Uyarısı](docs/screenshots/04-randevu-cakısma.png)

* **Mesai / Saat Kontrolü:**
![Mesai ve Saat Kontrolü](docs/screenshots/04-saat-kontrol.png)

* **Randevu Detay ve İşlem Ekranı:**
![Randevu Detay](docs/screenshots/04-randevu-detay.png)

### Yönetim Paneli & Canlı REST API Grafikleri (Chart.js)
`/api/raporlar/hizmet-ciro` REST API ucundan canlı çekilen verilerle oluşturulan ciro ve randevu dağılım grafikleri.

![Admin Paneli ve Grafikler](docs/screenshots/05-admin-grafikler.png)


### MCP Inspector Test Ekran Görüntüleri

#### `evcil_hayvanlarim` Aracı — Kullanıcıya Ait Evcil Hayvanları Listeleme
![MCP Inspector Evcil Hayvanlarım](docs/screenshots/07-mcp-evcil-hayvanlarim.png)

#### `asi_takvimi` Aracı — Geçmiş ve Yaklaşan Aşı Sorgulama
![MCP Inspector Aşı Takvimi](docs/screenshots/06-mcp-asi-takvimi.png)

#### `uygun_saatler` Aracı — Boş Hekim ve Saat Aralıklarını Listeleme
![MCP Inspector Uygun Saatler](docs/screenshots/09-mcp-uygun-saatler.png)

#### `randevu_olustur` Aracı — Yeni Randevu Oluşturma (Veri Yazma)
![MCP Inspector Randevu Oluşturma](docs/screenshots/08-mcp-randevu-olustur.png)

#### `randevu_olustur` Aracı — Çakışma Kontrolü Uyarısı
![MCP Inspector Randevu Çakışma Kontrolü](docs/screenshots/08-mcp-randevu-cakisma.png)

---

## 6. REST API Uçları ve Örnek İstek/Cevap

Tüm uçlar entity yerine DTO döner ve LINQ ile veritabanı tarafında filtreleme/gruplama gerçekleştirir.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/token` | Herkese Açık | E-posta ve şifre doğrulayarak MCP/API için imzalı Bearer Token üretir. |
| `GET` | `/api/veterinerler` | Herkese Açık | Tüm veteriner hekimleri uzmanlık veya hizmet filtresiyle listeler. |
| `GET` | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-16` | Herkese Açık | Seçilen tarih ve hizmet süresine göre boş olan hekim ve saatleri getirir. |
| `GET` | `/api/hayvanlar/{id}/asilar` | Giriş Gerekli | İlgili evcil hayvanın geçmiş ve yaklaşan aşılarını döner (IDOR korumalı). |
| `GET` | `/api/raporlar/hizmet-ciro?baslangic=...&bitis=...` | Admin | Hizmet türüne göre randevu adedi ve toplam ciro raporunu döner. |

### Örnek İstek

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-16 HTTP/1.1
Host: localhost:5075
Accept: application/json
```

### Örnek Cevap (`200 OK`)

```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan",
    "baslangicSaati": "09:00",
    "bitisSaati": "09:30"
  },
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan",
    "baslangicSaati": "09:30",
    "bitisSaati": "10:00"
  }
]
```

---

## 7. Yapay Zekâ Entegrasyonu — MCP Sunucusu

Uygulama `/mcp` adresinde Streamable HTTP taşıması kullanan bir MCP sunucusu barındırır. Sunucu `McpYetki` politikası ile **Bearer Token** doğrulaması zorunlu kılar; token olmadan yapılan istekler `401 Unauthorized` ile reddedilir. Tüm araçlar MVC ve REST API ile birebir aynı servis katmanını (`IEvcilHayvanServisi`, `IRandevuServisi`, `IRaporlamaServisi`) kullanır.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `evcil_hayvanlarim` | Okuma | — | Token sahibi kullanıcının evcil hayvanlarını ID ve özet bilgileriyle listeler. |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` | Verilen tarih ve hizmet için müsait hekim ve boş saat aralıklarını döner. |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını getirir. |
| `randevu_olustur` | **Veri Yazma** | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat` | `Bekliyor` durumunda randevu oluşturur; çakışma, mesai dışı saat veya yetki ihlali varsa nedenini açıklar. |

---

## 8. Kurulum ve Çalıştırma

### Gereksinimler

* .NET 10 SDK
* (MCP testi için isteğe bağlı) Node.js 20+

### Adımlar

```bash
git clone https://github.com/alperendgn14/webteriner.git
cd webteriner
dotnet restore
dotnet ef database update --project VetKlinik.Web
dotnet run --project VetKlinik.Web
```

### MCP Inspector ile Bağlanma

1. `/api/auth/token` ucuna e-posta ve şifre göndererek `accessToken` alın.
2. Terminalde `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. Transport olarak **Streamable HTTP**, URL olarak `http://localhost:5075/mcp`, Custom Header olarak `Authorization: Bearer <accessToken>` girip bağlanın.

### Varsayılan Test Hesapları

* **Admin:** `[ogrencinumarasi]@sakarya.edu.tr` / `sau`
* **Veteriner:** `vet@vet.com` / `sau`
* **Üye (Hayvan Sahibi):** `user@user.com` / `sau`