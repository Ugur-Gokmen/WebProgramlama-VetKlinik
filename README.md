# Pati Ev — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

> **Web Programlama Dersi Proje Ödevi (2026-2027 Güz)**

| Bilgi | Değer |
|---|---|
| **Öğrenci Numarası** | `B241210053` |
| **Adı Soyadı** | `Uğur Gökmen` |
| **Ders Grubu** | `1.Öğretim B` |
| **GitHub Bağlantısı** | https://github.com/Ugur-Gokmen/WebProgramlama-VetKlinik |

---

## Proje Tanıtımı

**Pati Ev**, ASP.NET Core MVC (.NET 10) kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Uygulama; kliniklerin ve veteriner hekimlerin yönetimini, evcil hayvanların aşı ve muayene geçmişinin takibini, hizmet süresi ve hekim müsaitliği tabanlı çakışma kontrollü randevu oluşturmayı sağlar.

Sistem üç kanal üzerinden çalışır ve tüm kanallar **`Services/`** altındaki aynı iş mantığı katmanını kullanır:
1. **MVC Web Arayüzü** (Bootstrap 5 + jQuery Unobtrusive Validation)
2. **REST API** (DTO tabanlı, LINQ filtrelemeli, Swagger/OpenAPI destekli)
3. **MCP Sunucusu** (`/mcp`, `ModelContextProtocol.AspNetCore` ile yapay zekâ asistanı entegrasyonu)

### Roller ve Yetkilendirme
- **Admin:** Klinik, çalışma saatleri, hizmetler, veteriner hekimler (Identity hesabı, uzmanlık, hizmet ve haftalık müsaitlik dahil) ve tüm randevular ile ciro raporlarını yönetir.
- **Veteriner:** Yalnızca kendisine ait randevuları görüntüler, onaylar/reddeder ve onaylı randevulara muayene notu girerek randevuyu tamamlar.
- **Üye (`Uye`):** Kayıt olur, birden fazla evcil hayvan ve aşı kaydı yönetir, uygun slotlardan randevu alır ve geçmiş muayene notlarını inceler. Servis katmanındaki `SahipId` filtresi sayesinde başka üyelerin kayıtlarına erişemez (`404 NotFound`).

---

## Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı ve ORM:** SQLite (SQL Server'a geçilebilir yapıda), Entity Framework Core (Code First + Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye`) + Kullanıcı bazlı SHA-256 hash'li API Anahtarı (`Authorization: Bearer`)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (HTTP transport)
- **API Dokümantasyonu:** `Swashbuckle.AspNetCore` (Swagger UI)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery & jQuery Unobtrusive Validation
- **Test:** xUnit (`VetKlinik.Tests`, 20 otomatik test)

---

## Klasör Yapısı

```text
WebProje/
├── VetKlinik.sln
├── README.md
├── .gitignore
├── VetKlinik/
│   ├── Api/             # REST API controller'ları (Veterinerler, Hayvanlar, Randevular, Raporlar)
│   ├── Areas/Admin/     # Admin yönetim paneli (Klinik, Hizmet, Veteriner, Randevu)
│   ├── Auth/            # ApiKeyAuthenticationHandler ve ClaimsPrincipal yardımcıları
│   ├── Controllers/     # MVC controller'ları (Hesap, Hayvanlar, Asilar, Randevular, VeterinerPanel, Profil, Hata)
│   ├── Data/            # UygulamaDbContext ve VeriTohumu (seed)
│   ├── Dtos/            # REST API DTO sınıfları
│   ├── Mcp/             # MCP sunucusu araçları (KlinikMcpAraclari)
│   ├── Migrations/      # EF Core Code First migration dosyaları
│   ├── Models/          # Veritabanı entity sınıfları
│   ├── Services/        # Ortak iş kuralları (RandevuServisi, HayvanServisi, AsiServisi, RaporServisi vb.)
│   ├── ViewModels/      # Form ve görünüm modelleri
│   └── Views/           # Razor görünümleri
└── VetKlinik.Tests/     # xUnit birim, entegrasyon ve IDOR güvenlik testleri
```

---

## Kurulum ve Çalıştırma

### Ön Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`dotnet --version` ile kontrol edebilirsiniz)

### Gizli Ayarlar (`user-secrets`)
Veritabanı parolası veya harici anahtar gibi gizli bilgiler depoya **eklenmez**. Geliştirme ortamında gizli ayar tanımlamak için:

```bash
dotnet user-secrets set "AnahtarAdi" "Deger" --project VetKlinik
```

### Çalıştırma ve Test
```bash
dotnet build
dotnet test
dotnet run --project VetKlinik
```

Uygulama açılışta otomatik olarak migration (`IlkKurulum`) ve başlangıç verilerini oluşturur:
- **Admin:** `B241210053@sakarya.edu.tr` / `sau`
- **Örnek Üye:** `uye@patiev.local` / `uye123` (2 evcil hayvan ve aşı kayıtlarıyla)
- **Örnek Veterinerler:** `elif.kaya@patiev.local` / `vet123`, `mert.yilmaz@patiev.local` / `vet123`

---

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    UygulamaKullanicisi ||--o| ApiAnahtari : "sahiptir"
    UygulamaKullanicisi ||--o{ EvcilHayvan : "sahibidir"
    UygulamaKullanicisi ||--o{ Veteriner : "hesabidir"

    Klinik ||--o{ KlinikCalismaSaati : "calisma saatleri"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calistirir"

    Veteriner ||--o{ VeterinerMusaitlik : "haftalik musaitlik"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "sunulur"
    Veteriner ||--o{ VeterinerUzmanlik : "sahiptir"
    Uzmanlik ||--o{ VeterinerUzmanlik : "atanir"

    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    EvcilHayvan ||--o{ Randevu : "alir"
    Hizmet ||--o{ Randevu : "kapsar"
    Veteriner ||--o{ Randevu : "bakar"
    Randevu ||--o| MuayeneNotu : "tamamlaninca"

    UygulamaKullanicisi {
        string Id PK
        string Email
        string AdSoyad
    }
    ApiAnahtari {
        int Id PK
        string KullaniciId FK
        string AnahtarHash
        datetime OlusturulmaTarihi
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    KlinikCalismaSaati {
        int Id PK
        int KlinikId FK
        int Gun
        bool Acik
        timespan Acilis
        timespan Kapanis
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        bool Musait
        timespan Baslangic
        timespan Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        decimal Kilo
        string FotoYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        int Durum
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string NotMetni
        datetime YazilmaTarihi
    }
```

---

## Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](docs/screenshots/ana-sayfa.jpg)

### Kayıt ve Giriş Sayfaları
![Kayıt Sayfası](docs/screenshots/kayit.png)
![Giriş Sayfası](docs/screenshots/giris.png)

### Evcil Hayvan ve Aşı Takibi
![Hayvanlarım](docs/screenshots/hayvanlarim.png)
![Hayvan Ekleme](docs/screenshots/hayvan-ekle.png)
![Hayvan ve Aşı Kayıtları](docs/screenshots/hayvan-asi.png)

### Randevu Alma, Çakışma Uyarısı ve Randevularım
![Randevu Alma](docs/screenshots/randevu-alma.png)
![Çakışma Uyarısı](docs/screenshots/cakisma-uyarisi.png)
![Randevu Detay](docs/screenshots/randevu-detay.png)
![Randevularım](docs/screenshots/randevularim.png)

### Veteriner Onay ve Muayene Notu Paneli
![Veteriner Randevular Listesi](docs/screenshots/veteriner-randevular.png)
![Veteriner Onay](docs/screenshots/veteriner-onay.png)

### Admin Paneli (Klinik, Hizmet, Veteriner ve Raporlar)
![Admin Klinikler](docs/screenshots/admin-klinikler.png)
![Admin Hizmetler](docs/screenshots/admin-hizmetler.png)
![Admin Veterinerler](docs/screenshots/admin-veterinerler.png)
![Admin Veteriner Ekleme Formu](docs/screenshots/admin-veteriner-ekle-1.png)
![Admin Veteriner Uzmanlık ve Müsaitlik](docs/screenshots/admin-veteriner-ekle-2.png)
![Admin Randevular ve Hizmet Özeti Raporu](docs/screenshots/admin-crud.png)

### Profilim ve API Anahtarı Üretimi
![API Anahtarı Yönetimi](docs/screenshots/profil-api-anahtari.png)

### Swagger UI (REST API)
![Swagger UI](docs/screenshots/swagger.png)
![Swagger DTO Şemaları](docs/screenshots/swagger-schemas.png)

### MCP Inspector Araç Çağrısı
![MCP Inspector Araç Çağrısı](docs/screenshots/mcp-inspector-cagri.png)
![MCP Inspector Sonuç](docs/screenshots/mcp-inspector.png)

---

## REST API Uçları ve Örnek İstek/Cevap

Tüm API uçları DTO döner (veritabanı entity'leri asla dışarı verilmez). İstekler `Identity.Application` cookie veya **Profilim** (`/Profil`) sayfasından üretilen `Authorization: Bearer <API_ANAHTARI>` başlığıyla yetkilendirilir.

| Metot | Uç Nokta | Açıklama | Durum Kodları | Yetki |
|---|---|---|---|---|
| `GET` | `/api/veterinerler?uzmanlik=&hizmetId=` | Tüm hekimleri LINQ filtresiyle listeler | `200`, `401` | Giriş yapmış |
| `GET` | `/api/veterinerler/uygun?hizmetId=&tarih=` | Belirli tarihte hizmet için uygun hekimleri döner | `200`, `400`, `401` | Giriş yapmış |
| `GET` | `/api/hayvanlar/{id}/asi-gecmisi` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner | `200`, `401`, `404` | Yalnızca sahibi |
| `GET` | `/api/randevular` | Kullanıcının randevularını listeler | `200`, `401` | `Uye`, `Admin` |
| `GET` | `/api/randevular/{id}` | Tekil randevu detayını döner | `200`, `401`, `404` | Yalnızca sahibi / `Admin` |
| `POST` | `/api/randevular` | `Bekliyor` durumunda yeni randevu oluşturur | `201`, `400`, `401` | `Uye`, `Admin` |
| `GET` | `/api/raporlar/hizmet-ozeti?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro raporu | `200`, `400`, `401`, `403` | Yalnızca `Admin` |

### Örnek İstek 1 — Uygun Hekimleri Getirme
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-02 HTTP/1.1
Host: localhost:5052
Authorization: Bearer <API_ANAHTARI>
```

**Örnek Cevap (`200 OK`):**
```json
[
  {
    "id": 1,
    "adSoyad": "Vet. Hek. Elif Kaya",
    "klinikAdi": "Pati Ev Veteriner Kliniği",
    "uzmanliklar": ["Küçük hayvan", "Dermatoloji"],
    "hizmetler": ["Muayene", "Aşı", "Tıraş ve bakım"]
  }
]
```

### Örnek İstek 2 — Randevu Oluşturma
```http
POST /api/randevular HTTP/1.1
Host: localhost:5052
Authorization: Bearer <API_ANAHTARI>
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-02T10:00:00"
}
```

**Örnek Cevap (`201 Created`):**
```json
{
  "id": 1,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Vet. Hek. Elif Kaya",
  "baslangic": "2026-12-02T10:00:00",
  "bitis": "2026-12-02T10:30:00",
  "sureDakika": 30,
  "ucret": 500,
  "durum": "Bekliyor"
}
```

### Örnek İstek 3 — Hizmet Özeti Raporu (Admin)
```http
GET /api/raporlar/hizmet-ozeti HTTP/1.1
Host: localhost:5052
Authorization: Bearer <ADMIN_API_ANAHTARI>
```

**Örnek Cevap (`200 OK`):**
```json
[
  {
    "hizmetId": 1,
    "hizmetAdi": "Muayene",
    "randevuSayisi": 1,
    "ciro": 500
  }
]
```

---

## MCP Sunucusu ve Araçları

Uygulama `ModelContextProtocol.AspNetCore` kullanarak **`/mcp`** uç noktasında HTTP transport üzerinden MCP sunucusu sunar. Uç nokta `RequireAuthorization()` ile korunur ve isteklerde `Authorization: Bearer <API_ANAHTARI>` başlığı bekler. Tüm araçlar `Services/` katmanını kullanır ve yalnızca çağıran kullanıcının kendi verilerine erişir.

| Araç | Tür | Parametreler | Açıklama |
|---|---|---|---|
| `hizmetleri_listele` | Okuma | - | Kliniğin sunduğu hizmetleri id, süre ve ücretle listeler |
| `evcil_hayvanlarim` | Okuma | - | Çağıran kullanıcının kayıtlı evcil hayvanlarını listeler |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` | Seçilen hizmet ve günde boş hekim/saat slotlarını döner |
| `asi_takvimi` | Okuma | `hayvanAdi` | Geçmiş ve yaklaşan aşıları döner (aynı isimde birden fazla hayvan varsa seçenekleri listeler) |
| `randevu_olustur` | **Yazma** | `hayvanAdi`, `hizmetId`, `hekimId`, `baslangic` | `Bekliyor` durumunda randevu oluşturur; çakışmada nedenini Türkçe açıklar |

### MCP Inspector ile Test Adımları

1. Uygulamayı başlatın:
   ```bash
   dotnet run --project VetKlinik
   ```
2. Tarayıcıdan `http://localhost:5052/Hesap/Giris` adresine gidip örnek üye (`uye@patiev.local` / `uye123`) veya kendi hesabınızla giriş yapın.
3. Üst menüden **Profilim** (`/Profil`) sayfasına geçip **Anahtar üret** butonuna tıklayın ve üretilen API anahtarını kopyalayın.
4. Yeni bir terminalde MCP Inspector'ı başlatın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
5. Inspector arayüzünde bağlantı ayarlarını yapın:
   - **Transport Type:** `Streamable HTTP`
   - **URL:** `http://localhost:5052/mcp`
   - **Authentication / Custom Headers:** `Authorization` = `Bearer <URETILEN_API_ANAHTARI>`
6. **Connect** butonuna basıp **Tools → List Tools** ile 5 aracın listelendiğini doğrulayın.
7. Örnek araç çağrıları deneyin:
   - `asi_takvimi` → `hayvanAdi`: `"Pamuk"`
   - `uygun_saatler` → `hizmetId`: `1`, `tarih`: `"2026-12-02"`
   - `randevu_olustur` → `hayvanAdi`: `"Pamuk"`, `hizmetId`: `1`, `hekimId`: `1`, `baslangic`: `"2026-12-02 10:00"`

---

## Teslim Kontrol Listesi

- [x] Repo herkese açık, ilk commit'te `README.md` mevcut
- [x] En az 10 farklı günde 10 farklı commit
- [x] Depoda parola / API anahtarı yok
- [x] `README.md` başında öğrenci bilgileri ve GitHub bağlantısı eksiksiz
- [x] ER diyagramı, REST API örnekleri ve MCP Inspector adımları eklendi
- [x] Ekran görüntüleri eklendi (`docs/screenshots/`)
- [x] Üç rol (`Admin`, `Veteriner`, `Uye`) ve IDOR koruması doğrulandı (`dotnet test` → 20/20 geçti)
- [x] Hem istemci hem sunucu tarafında doğrulama mevcut
- [ ] SABİS'e 3 satırlık `.txt` dosyası yüklendi
