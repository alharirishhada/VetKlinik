# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | G221210574 |
| **Ad Soyad** | SHHADA AL HARIRI |
| **Ders Grubu** | 2. Öğretim A Grubu |
| **GitHub** | https://github.com/alharirishhada/VetKlinik |

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) kapsamında geliştirilen,
ASP.NET Core MVC tabanlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistemin temel özellikleri:

- Klinik hizmetlerinin (muayene, aşı, kısırlaştırma vb.) süre ve ücretleriyle yönetimi
- Veteriner hekimlerin uzmanlık alanları ve müsaitlik saatlerinin tanımlanması
- Hayvan sahiplerinin üye olup birden fazla evcil hayvan kaydedebilmesi
- Aşı kayıtları ve muayene notlarının tutulması
- Çakışma kontrolü yapan, onay mekanizmalı randevu sistemi
- LINQ ile filtreleme yapan REST API
- Yapay zekâ asistanlarının çağırabileceği araçlar sunan MCP sunucusu

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (Admin / Veteriner / Üye rolleri)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Kurulum

```bash
git clone https://github.com/alharirishhada/VetKlinik.git
cd VetKlinik
dotnet ef database update
dotnet run
```

## Rapor

> Bu bölüm proje geliştikçe doldurulacaktır.

- Veritabanı Modeli (ER Diyagramı)
- Ekran Görüntüleri
- REST API Uçları ve Örnek İstek/Cevap
- MCP Araçları ve MCP İstemcisinden Çağrı Ekran Görüntüleri
