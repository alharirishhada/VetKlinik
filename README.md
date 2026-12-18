# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VetKlinik)
 
| | |
|---|---|
| **Öğrenci No** | G221210574 |
| **Ad Soyad** | Shhada Al Hariri |
| **Ders** | Web Programlama |
| **Ders Grubu** | 2. Öğretim A Grubu |
| **GitHub** | https://github.com/alharirishhada/VetKlinik |
 
---
 
## 1. Proje Tanıtımı
 
VetKlinik, bir veteriner kliniğinin randevu ve hasta takibini yöneten bir web uygulamasıdır.
 
- **Üyeler (evcil hayvan sahipleri)** hayvanlarını kaydeder, aşı geçmişini görür ve uygun hekim/saat seçerek online randevu alır.
- **Veterinerler** sadece kendilerine ait randevuları görür, randevuyu onaylar/reddeder ve tamamlanan randevuya muayene notu yazar.
- **Admin** kliniği, hizmetleri, veterinerleri, çalışma saatlerini ve tüm randevuları yönetir; yönetim panelinde özet bilgiler ve hizmet raporu bulunur.
 
Randevu kuralları (çalışma saati, hekimin o hizmeti verip vermediği, çakışma kontrolü vb.) tek bir servis katmanında (`RandevuServisi`) yazılmıştır. **MVC, REST API ve MCP sunucusu aynı servisi kullanır.**
 
## 2. Kullanılan Teknolojiler
 
- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First + Migration), SQLite
- LINQ
- ASP.NET Core Identity (3 rol: Admin, Veteriner, Uye)
- Bootstrap 5 (yeşil tema, özel `site.css`)
- REST API (DTO, Swagger)
- MCP sunucusu: `ModelContextProtocol.AspNetCore`
 
## 3. Kurulum
 
```bash
git clone https://github.com/alharirishhada/VetKlinik.git
cd VetKlinik
dotnet run
```
 
- Veritabanı uygulama açılırken otomatik oluşturulur (`Database.MigrateAsync()`).
- Roller, admin hesabı ve örnek veriler (klinik, hizmetler, veterinerler, hayvanlar, randevular) otomatik eklenir.
- Uygulama adresi: `https://localhost:7079`
 
## 4. Test Hesapları
 
| Rol | E-posta | Şifre |
|---|---|---|
| Admin | g221210574@sakarya.edu.tr | sau |
| Veteriner | ayse@vetklinik.com | 123 |
| Veteriner | mehmet@vetklinik.com | 123 |
| Veteriner | zeynep@vetklinik.com | 123 |
| Üye | uye1@test.com | 123 |
| Üye | uye2@test.com | 123 |
 
## 5. Veritabanı (ER Diyagramı)
 
Veritabanı EF Core **Code First** ile oluşturulmuştur. Kullanıcılar ASP.NET Core Identity tablosunda (`AspNetUsers`) tutulur. Veteriner ile Hizmet arasındaki çoka-çok ilişki için EF Core ara tabloyu (`HizmetVeteriner`) otomatik oluşturur.
 
```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : "sunar"
    KLINIK ||--o{ VETERINER : "çalıştırır"
    VETERINER ||--o{ HIZMET_VETERINER : ""
    HIZMET ||--o{ HIZMET_VETERINER : ""
    VETERINER ||--o{ MUSAITLIK_SAATI : "çalışma saatleri"
    VETERINER ||--o{ RANDEVU : "muayene eder"
    HIZMET ||--o{ RANDEVU : "için"
    EVCIL_HAYVAN ||--o{ RANDEVU : "alır"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    ASPNET_USERS ||--o{ EVCIL_HAYVAN : "sahibi"
    ASPNET_USERS |o--o| VETERINER : "giriş hesabı"
 
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
    }
    HIZMET {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string Telefon
        string KullaniciId FK
        int KlinikId FK
    }
    HIZMET_VETERINER {
        int HizmetlerId PK, FK
        int VeterinerlerId PK, FK
    }
    MUSAITLIK_SAATI {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
        string SahipId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string MuayeneNotu
        DateTime OlusturmaTarihi
    }
    ASPNET_USERS {
        string Id PK
        string Email
        string PasswordHash
    }
```
 
**Randevu durumları:** Bekliyor → Onaylandı / Reddedildi → Tamamlandı (veya İptal Edildi).
 
Randevudaki `SureDakika` ve `Ucret` randevu anında kopyalanır; hizmetin ücreti sonradan değişse bile eski randevunun bilgisi korunur.
 
## 6. Ekran Görüntüleri
 
### Ana Sayfa (Ziyaretçi)
![Ana Sayfa Ziyaretçi](docs/images/anasayfa-ziyaretci.png)
 
### Üye Ol
![Kayıt](docs/images/kayit.png)
 
### Ana Sayfa (Üye)
![Ana Sayfa](docs/images/anasayfa.png)
 
### Evcil Hayvan Detayı ve Aşı Geçmişi
![Hayvan Detay](docs/images/hayvan-detay.png)
 
### Randevu Al
![Randevu Al](docs/images/randevu-al.png)
 
### Ana Sayfa (Admin)
![Ana Sayfa Admin](docs/images/anasayfa-admin.png)
 
### Yönetim Paneli
![Admin Panel](docs/images/admin-panel.png)
 
### Veterinerler
![Veterinerler](docs/images/veterinerler.png)
 
### Tüm Randevular (Admin)
![Randevular](docs/images/randevular.png)
 
### Yetkisiz Erişim
Başka bir kullanıcının verisine URL'deki id değiştirilerek erişilemez; yetkisiz sayfalarda "Erişim Engellendi" sayfası gösterilir.
 
![Erişim Engellendi](docs/images/erisim-engellendi.png)
 
## 7. REST API
 
| Metot | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/veterinerler` | Tüm veterinerleri listeler |
| GET | `/api/veterinerler/{id}` | Tek bir veterinerin bilgisi (bulunamazsa 404) |
| GET | `/api/hizmetler` | Klinik hizmetlerini süre ve ücretleriyle listeler |
| GET | `/api/uygun-hekimler` | Seçilen hizmet ve tarih için uygun hekim ve saatler |
| GET | `/api/hayvanlar/{id}/asilar` | Hayvanın aşı kayıtları (sadece hayvanın sahibi görebilir) |
| GET | `/api/raporlar/hizmetler` | Hizmet bazında randevu sayısı ve ciro raporu |
| GET | `/api/randevular/{id}` | Tek bir randevunun bilgisi |
| POST | `/api/randevular` | Yeni randevu oluşturur (başarılı: 201, kural ihlali: 400) |
 
### Örnek İstek ve Yanıt: Randevu Oluşturma
 
API, MVC ve MCP ile aynı `RandevuServisi`'ni kullanır. Giriş yapmış üye sadece **kendi hayvanı** için randevu oluşturabilir.
 
**İstek**
 
```http
POST /api/randevular
Content-Type: application/json
 
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-28T10:00:00"
}
```
 
**Yanıt: `201 Created`**
 
```http
Location: https://localhost:7079/api/randevular/6
Content-Type: application/json; charset=utf-8
```
 
```json
{
  "id": 6,
  "hayvan": "Pamuk",
  "hizmet": "Genel Muayene",
  "veteriner": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-28T10:00:00",
  "bitis": "2026-12-28T10:30:00",
  "sureDakika": 30,
  "ucret": 500,
  "durum": "Bekliyor"
}
```
 
**Aynı istek tekrar gönderilirse: `400 Bad Request`** (saat dolu)
 
```json
{
  "mesaj": "Seçilen saat dolu: Dr. Ayşe Yılmaz, 10:00-10:30 arasında başka bir randevuda."
}
```
 
Kayıt bulunamazsa **`404 Not Found`**, giriş yapılmamışsa **`401 Unauthorized`** döner.
 
Swagger arayüzü: `https://localhost:7079/swagger`
 
![Swagger](docs/images/swagger.png)
 
## 8. MCP Sunucusu
 
- **Adres:** `https://localhost:7079/mcp` (Streamable HTTP)
- **Kimlik doğrulama:** Üye, "MCP Anahtarım" sayfasından kendi anahtarını oluşturur. İstemci bu anahtarı `Authorization: Bearer <anahtar>` başlığıyla gönderir. Anahtarsız istekler reddedilir.
- **Güvenlik:** Her araç sadece anahtarın sahibi olan kullanıcının verisini döndürür. Başka bir üyenin hayvanı istenirse araç hata mesajı verir.
- Araçlar MVC ve REST API ile **aynı servis katmanını** (`RandevuServisi`) kullanır; böylece kurallar tek yerdedir.
 
### Araçlar
 
| Araç | Parametreler | Açıklama | Tür |
|---|---|---|---|
| `uygun_saatler` | `hizmet`, `tarih` | O gün boş olan hekim ve saatleri listeler | Okuma |
| `asi_takvimi` | `hayvanAdi` | Kullanıcının hayvanının geçmiş ve yaklaşan aşıları | Okuma |
| `randevu_olustur` | `hayvanAdi`, `hizmet`, `veterinerId`, `tarih`, `saat` | "Bekliyor" durumunda randevu oluşturur | **Yazma** |
 
### MCP Inspector ile Test
 
```bash
set NODE_TLS_REJECT_UNAUTHORIZED=0
npx @modelcontextprotocol/inspector
```
 
1. Transport: `streamable-http`, URL: `https://localhost:7079/mcp`
2. Custom Headers: `Authorization` = `Bearer <anahtar>`
3. Bağlan → **Tools** sekmesinden araçları çalıştır.
 
**Araç listesi**
 
![MCP Araçlar](docs/images/mcp-araclar.png)
 
**uygun_saatler çağrısı**
 
![MCP Uygun Saatler](docs/images/mcp-uygun-saatler.png)
 
**randevu_olustur çağrısı (veri yazan araç)**
 
![MCP Randevu Oluştur](docs/images/mcp-randevu-olustur.png)
 