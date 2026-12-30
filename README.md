# ☕ Roast & Cream — CafePos

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF%20Desktop-0078D4?logo=windows&logoColor=white)
![SQL Server](https://img.shields.io/badge/Database-MSSQL%20Express-CC2927?logo=microsoftsqlserver&logoColor=white)
![Dapper](https://img.shields.io/badge/ORM-Dapper-4B5563)

**Roast & Cream (CafePos)**, kafe ve restoranlar için **.NET 8 WPF** ve **Microsoft SQL Server (Dapper)** kullanılarak geliştirilmiş, katmanlı mimariye sahip modern bir masaüstü POS (Adisyon, Mutfak Ekranı ve Ciro Takip) otomasyonudur.

---

## ✨ Özellikler

### 🪑 Masalar & Hızlı Sipariş
- **Bölge Bazlı Masa Takibi:** Salon, Bahçe ve Teras bölgelerindeki masaların anlık durumunu (**Boş**, **Dolu**, **Hesap İstendi**) görüntüleme.
- **Canlı Adisyon Yönetimi:** Masa açılış süresi, aktif adisyon tutarı, ürün bazlı not ekleme (ör. *"Yulaf sütlü"*, *"Çatal 2 adet"*) ve adet düzenleme.
- **Esnek Ödeme Ekranı:** **Nakit**, **Kredi Kartı** ve **Karma (Nakit + Kart)** ödeme seçenekleri ile indirim uygulayarak adisyon kapatma.

### 👨‍🍳 Mutfak Ekranı (KDS)
- **Sipariş Akışı:** Her ürün için `Bekliyor` → `Hazırlanıyor` → `Hazır` → `Servis Edildi` durum yönetimi.
- **Öncelik & Süre Takibi:** Siparişin bekleme süresini canlı takip etme ve 10 dakikayı geçen siparişleri acil olarak işaretleme.
- **Çift Ekran Desteği:** Sol menüdeki **"Mutfak Ekranını Ayrı Aç"** butonu ile mutfak ekranını ikinci monitöre taşınabilecek ayrı bir pencerede çalıştırma.
- **Canlı Bildirim Rozeti:** Aktif mutfak sipariş sayısını ana menü üzerinde anlık gösterme.

### 📊 Günlük Ciro & Raporlar
- **Özet Kartlar:** Günlük toplam ciro, nakit/kart dağılımı, toplam indirim, kapanan/açık sipariş sayısı ve ortalama sepet tutarı.
- **Satış Analizi:** Kategori bazlı satış yüzdeleri, en çok satan ürünler ve gün içinde kapanan adisyonların detaylı listesi.

### 📋 Menü Yönetimi
- Kategori ve ürünleri listeleme, yeni ürün ekleme, fiyat ve ikon güncelleme.
- Ürünleri aktif/pasif yapma ve mutfak ekranına gönderilip gönderilmeyeceğini belirleme.

### ⚙️ Sıfır Kurulumlu Veritabanı Başlatma
- Uygulama ilk açılışta `CafePosDb` veritabanını, tüm tabloları (`Categories`, `Products`, `DiningTables`, `Orders`, `OrderItems`, `Payments`), indeksleri ve demo için örnek başlangıç (seed) verilerini otomatik olarak oluşturur.

---

## 🏗️ Proje Mimarisi

Çözüm (`CafePos.slnx`), sorumlulukların ayrılması (Separation of Concerns) prensibine uygun 4 katmandan oluşur:

```text
CafePos/
├── CafePos.Entities/       # Varlık modelleri (Order, Product, DiningTable, Report DTO'ları) ve Enum'lar
├── CafePos.DataAccess/     # DbConnectionFactory, DatabaseInitializer ve Dapper Repository'leri
├── CafePos.Business/       # İş kuralları ve servisler (PosService, KitchenService, ReportService, MenuService)
├── CafePos.Desktop/        # WPF arayüzü, özel kahve teması (CafeTheme.xaml) ve görünümler (Views)
└── CafePos.slnx            # .NET çözüm dosyası
```

---

## 🛠️ Kullanılan Teknolojiler

| Katman | Teknoloji |
| :--- | :--- |
| **Platform** | .NET 8 (`net8.0-windows`) |
| **Masaüstü Arayüz** | WPF (XAML) + Özel Tema (`CafeTheme.xaml`) |
| **Veritabanı** | Microsoft SQL Server / SQL Server Express |
| **Veri Erişimi** | Dapper `2.1.100`, Microsoft.Data.SqlClient `5.2.2` |

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler
- **Windows 10 / 11**
- **[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)**
- **SQL Server Express** (varsayılan örnek: `.\SQLEXPRESS`, Windows Authentication açık)

### Adımlar

1. **Projeyi klonlayın:**
   ```bash
   git clone https://github.com/CanerKAHYA/CafePos.git
   cd CafePos
   ```

2. **Bağlantı ayarını kontrol edin (isteğe bağlı):**
   Varsayılan olarak uygulama `.\SQLEXPRESS` sunucusuna ve `CafePosDb` veritabanına bağlanır. Farklı bir SQL Server örneği kullanıyorsanız `CafePos.Desktop/App.xaml.cs` dosyasındaki satırı güncelleyebilirsiniz:
   ```csharp
   ConnectionFactory = new DbConnectionFactory(@".\SQLEXPRESS", "CafePosDb");
   ```

3. **Uygulamayı çalıştırın:**
   ```bash
   dotnet run --project CafePos.Desktop/CafePos.Desktop.csproj
   ```

İlk çalıştırmada veritabanı, tablolar ve örnek menü/masa/sipariş verileri otomatik olarak oluşturulacaktır.

---

## 📄 Lisans

Bu proje eğitim ve portföy amaçlı geliştirilmiştir.
