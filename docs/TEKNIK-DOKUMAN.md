# Kurumsal Web: Teknik Doküman ve İşlev Listesi

Son güncelleme: 25 Aralık 2026 · Kaynak: `master` dalı, `bb9b07c`

Bu belge projenin nasıl çalıştığını ve neler yapabildiğini anlatır. Kurulum ve yayın adımları komut komut [README](../README.md) dosyasındadır; burada yalnızca özetlenir.

## İçindekiler

1. [Genel bakış](#1-genel-bakış)
2. [Teknolojiler](#2-teknolojiler)
3. [Mimari ve klasör yapısı](#3-mimari-ve-klasör-yapısı)
4. [Ziyaretçi sitesinin işlevleri](#4-ziyaretçi-sitesinin-işlevleri)
5. [Yönetim panelinin işlevleri](#5-yönetim-panelinin-işlevleri)
6. [Yetkiler](#6-yetkiler)
7. [Adres listesi](#7-adres-listesi)
8. [Veri modeli](#8-veri-modeli)
9. [Güvenlik](#9-güvenlik)
10. [SEO ve yapay zekâ aramaları](#10-seo-ve-yapay-zekâ-aramaları)
11. [Resim, e-posta ve günlük](#11-resim-e-posta-ve-günlük)
12. [Ön yüz ve temalar](#12-ön-yüz-ve-temalar)
13. [Ayarlar](#13-ayarlar)
14. [Komutlar ve araçlar](#14-komutlar-ve-araçlar)
15. [Yayın](#15-yayın)
16. [Testler ve sürekli entegrasyon](#16-testler-ve-sürekli-entegrasyon)
17. [Bilinen sınırlar](#17-bilinen-sınırlar)

---

## 1. Genel bakış

Proje tek bir ASP.NET Core uygulamasıdır ve iki bölümden oluşur:

- **Ziyaretçi sitesi:** ana sayfa, hakkımızda, hizmetler, blog, iletişim ve çerez politikası.
- **Yönetim paneli** (`/yonetimpaneli`): sitedeki içeriğin, ayarların, yorumların ve yöneticilerin yönetildiği, girişle korunan bölüm.

Sayfalar sunucuda üretilir. JavaScript kapalıyken de içerik okunur ve iletişim formu çalışır. Arayüz dili Türkçedir; çoklu dil desteği yoktur.

## 2. Teknolojiler

| Alan | Kullanılan |
|---|---|
| Çalışma ortamı | .NET 10 (`net10.0`), ASP.NET Core MVC, Razor |
| Veritabanı | PostgreSQL (`citext` eklentisiyle), Entity Framework Core 10, Npgsql 10.0.4 |
| Kimlik doğrulama | Çerez tabanlı oturum; ASP.NET Core Identity kullanılmaz |
| HTML temizleme | HtmlSanitizer 10.0.1120 |
| Resim işleme | SkiaSharp 3.119.4 |
| Sayfalama | X.PagedList.Mvc.Core 10.6.0 |
| Ziyaretçi arayüzü | Bootstrap 5 (kırpılmış), Bootstrap Icons, `tema.css`, kütüphanesiz JavaScript |
| Panel arayüzü | Bootstrap 3.4.1, jQuery 3.7.1, DataTables 1.13.11, Jodit 4.18.6, Font Awesome |
| Test | MSTest 3.11.1 |
| Yayın | Docker, Vercel Container + Neon + Vercel Blob ya da IIS |

## 3. Mimari ve klasör yapısı

```mermaid
flowchart LR
    Z[Ziyaretçi] --> V[Ters vekil: Vercel / Caddy / IIS]
    Y[Yönetici] --> V
    V --> C[Controllers]
    C --> S[Services: iş kuralları]
    S --> DB[(PostgreSQL)]
    S --> R[Resim deposu: disk ya da Vercel Blob]
    C --> M[SMTP sunucusu]
    S --> K[E-posta kuyruğu] --> M
```

| Yol | İçerik |
|---|---|
| `CorporateWebsite/Program.cs` | Ayarların okunması, servisler, istek hattı, komut satırı komutları |
| `CorporateWebsite/Controllers/` | 13 denetleyici; `HomeController` ziyaretçi sitesi, `HataController` hata sayfaları, kalanı panel |
| `CorporateWebsite/Services/` | Kayıt, doğrulama ve silme kuralları |
| `CorporateWebsite/Models/Model/` | Veritabanı varlıkları |
| `CorporateWebsite/Models/ViewModel/` | Panel form modelleri ve yetki adları |
| `CorporateWebsite/Models/DataContext/` | EF Core bağlamı, bağlantı adresinin çözülmesi |
| `CorporateWebsite/Migrations/` | Şema değişiklikleri |
| `CorporateWebsite/Filters/` | Panel yetki kontrolü, Content-Security-Policy |
| `CorporateWebsite/Helper/` | Şifre, oturum, resim, e-posta, SEO, tema, günlük ve komut sınıfları |
| `CorporateWebsite/ViewComponents/` | Blog kenar çubuğu ve bekleyen yorum rozeti |
| `CorporateWebsite/Views/` | Razor görünümleri; ortak şablonlar `Shared` altında |
| `CorporateWebsite/wwwroot/` | CSS, JavaScript, yazı tipleri, yüklenen resimler |
| `CorporateWebsite.Tests/` | Birim ve veritabanı testleri |
| `design-system/kurumsal-web/MASTER.md` | Tasarım kuralları |
| `deploy/`, `Dockerfile`, `docker-compose.yml` | Yayın dosyaları |
| `tools/` | Site simgesi ve CSS kırpma araçları |

**Çalışma ilkeleri**

- Denetleyiciler ince tutulur; iş kuralları `Services` altındadır. Servisler sonucu `IslemSonucu` ile döner: alan bazında hata mesajları taşır, `null` "kayıt bulunamadı" demektir.
- `KurumsalDBContext` denetleyicilerde doğrudan oluşturulur ve istek bitince kapatılır.
- Bağlantı kopmalarında EF Core işlemi en fazla 3 kez yeniden dener.

**İstek hattının sırası:** ters vekil başlıkları (açıksa) → hata yakalama, HSTS ve HTTPS yönlendirmesi (canlıda) → durum kodu sayfaları → güvenlik başlıkları → statik dosyalar → yönlendirme → çıktı önbelleği → kimlik doğrulama → yetkilendirme → denetleyici.

## 4. Ziyaretçi sitesinin işlevleri

### 4.1 Ana sayfa (`/`)

- Panelden girilen slaytlar. Birden fazlaysa ok ve nokta düğmeleriyle geçilir, kendiliğinden dönmez. Slayt yoksa site ünvanı ve açıklamasıyla sabit bir karşılama alanı çıkar.
- Son eklenen 6 hizmet, kısa özetleriyle.
- Hakkımızda metninden yaklaşık 320 karakterlik özet.
- Yayındaki son 3 blog yazısı.

### 4.2 Kurumsal sayfalar

- **Hakkımızda:** panelden düzenlenen biçimli metin.
- **Hizmetlerimiz:** hizmet listesi. Her hizmetin kendi sayfası vardır; sayfada resim, açıklama, diğer hizmetler ve iletişim çağrısı bulunur.
- **Çerez politikası:** ayrı bir sayfa; alt bilgiden ulaşılır.

### 4.3 Blog

- Liste, sayfa başına 5 yazı.
- **Kategori** ve **etiket** sayfaları.
- **Arama:** başlık, içerik ve etiketlerde, büyük/küçük harf ayırmadan. Arama metni en fazla 100 karakterdir. `%` ve `_` sıradan karakter sayılır.
- **Kenar çubuğu:** arama kutusu, kategoriler ve yazı sayıları, son 5 yazı, RSS bağlantısı.
- **Yazı sayfası:** kapak resmi, tarih, yazar, kategori, içerik, etiketler ve onaylı yorumlar.
- **Planlı yayın:** ileri tarihli yazı ziyaretçiye 404 döner. Giriş yapmış yönetici aynı adreste "Planlı" uyarısıyla ön izler.
- **RSS** (`/rss.xml`): son 20 yazı.

### 4.4 Yorum formu

- Ad soyad (en fazla 50), e-posta (en fazla 100) ve yorum (en fazla 2000 karakter) alınır.
- Yorum **onaysız** kaydedilir; bir yönetici onaylayana kadar sitede görünmez. E-posta adresi yayınlanmaz.
- Aynı IP'den 10 dakikada en fazla 5 yorum kabul edilir.
- Sayfa yenilenmeden gönderilir.

### 4.5 İletişim

- Panelde girilen e-posta, telefon ve adres; adres varsa Google Haritalar.
- Mesaj formu: ad ve e-posta (en fazla 100), konu (en fazla 200), mesaj (en fazla 5000 karakter).
- Mesaj `Site:IletisimAliciMail` adresine düz metin olarak gönderilir; yanıt adresi ziyaretçinin e-postasıdır. **Mesaj veritabanına kaydedilmez.**
- Aynı IP'den 10 dakikada en fazla 3 mesaj kabul edilir.
- JavaScript kapalıysa form normal gönderimle çalışır.

### 4.6 Her sayfada

- Üst menü, konum çubuğu, iletişim çağrısı ve alt bilgi (sosyal hesaplar, son yazılar, iletişim bilgileri).
- Açık/koyu görünüm düğmesi. Varsayılan açıktır; seçim tarayıcıda saklanır ve açık sekmeler arasında eşitlenir.
- Mobil menü, "içeriğe geç" bağlantısı ve yukarı çık düğmesi.
- **Çerez onayı:** yalnızca Google Analytics kimliği tanımlıysa görünür. Ziyaretçi "Kabul et" demeden Google'a istek gitmez; tercih alt bilgiden değiştirilebilir. Reklam izinleri her zaman kapalıdır.
- 403, 404 ve sunucu hatası sayfaları site tasarımındadır ve gerçek HTTP durum kodunu korur.

## 5. Yönetim panelinin işlevleri

### 5.1 Giriş ve hesap

- E-posta ve şifreyle giriş. Oturum 120 dakika hareketsizlikte kapanır; "Beni hatırla" seçilirse 14 gün sürer.
- **Şifremi unuttum:** e-postayla 1 saat geçerli bağlantı gönderilir. Hesabın kayıtlı olup olmadığı belli edilmez.
- Çıkış düğmesi üst çubuktaki kullanıcı menüsündedir.

### 5.2 Özet ekranı

Yazı, kategori, hizmet ve yorum sayıları; onay bekleyen son 5 yorum ve tek tıkla onay; hızlı işlem bağlantıları.

### 5.3 İçerik

| Bölüm | Yapılabilenler | Kurallar |
|---|---|---|
| **Blog yazıları** | Listeleme, ekleme, düzenleme, silme | Başlık zorunlu, en fazla 200 karakter. Yayın tarihi zorunlu; ileri tarih planlı yayındır. En fazla 10 etiket, etiket başına 30 karakter, küçük harfe çevrilir. Kapak 600×400 kutuya sığdırılır. Silinince yorumları ve resmi de silinir. |
| **Hizmetler** | Listeleme, ekleme, düzenleme, silme | Başlık zorunlu, en fazla 150 karakter. Resim 500×500 kutuya sığdırılır. |
| **Kategoriler** | Listeleme, ayrıntı, ekleme, düzenleme, silme | Ad zorunlu, en fazla 50 karakter, büyük/küçük harf farkı gözetilmeden benzersiz. Silinince yazıları kategorisiz kalır. |
| **Yorumlar** | Listeleme, ayrıntı, ekleme, düzenleme, silme, tek tıkla onaylama ya da onayı kaldırma | Onay bekleyenler listede önce gelir. Bekleyen sayısı menüde ve üst çubukta görünür. |

### 5.4 Site ayarları

| Bölüm | Yapılabilenler | Kurallar |
|---|---|---|
| **Site kimliği** | Site başlığı, ünvan, açıklama, anahtar kelimeler, logo | Başlık 100, anahtar kelimeler 200, açıklama 300 karakter. Logo 300×300 kutuya sığdırılır. |
| **Site teması** | Beş hazır renk temasından seçim | Önizleme açık ve koyu görünümü birlikte gösterir. |
| **Hakkımızda** | Metni düzenleme | Metin zorunlu. |
| **Slider** | Listeleme, ayrıntı, ekleme, düzenleme, silme | Başlık en fazla 30, açıklama en fazla 150 karakter. Görsel 1920×700 kutuya sığdırılır. |
| **İletişim bilgileri** | Adres, telefon, e-posta, WhatsApp, Facebook, X, Instagram | Sitede ilk kayıt kullanılır. |
| **Yöneticiler** | Listeleme, ekleme, düzenleme, silme | Şifre 8-100 karakter. Kimse kendi hesabını silemez ya da kendi Admin yetkisini kaldıramaz; son Admin silinemez. |

### 5.5 Panelin ortak özellikleri

- **Zengin metin editörü (Jodit):** başlık, liste, bağlantı, tablo, hizalama, kaynak görünümü ve resim yükleme. Resimlerin uzun kenarı en fazla 1600 pikseldir.
- **Türkçe arama:** tablolarda "ışık", "IŞIK" ve "isik" aynı kaydı bulur.
- Kaydedilmemiş değişiklikle sayfadan çıkarken uyarı.
- Alan yanında hata mesajları, karakter sayaçları ve işlem sonrası başarı bildirimi.
- Açık/koyu görünüm ve mobilde kart biçimine dönen tablolar.

## 6. Yetkiler

İki rol vardır: **Admin** ve **Editör** (`Editor`).

| Bölüm | Editör | Admin |
|---|:---:|:---:|
| Özet, blog, hizmet, kategori, yorum, editöre resim yükleme | ✓ | ✓ |
| Site kimliği, tema, hakkımızda, slider, iletişim bilgileri | — | ✓ |
| Yöneticiler | — | ✓ |

Yetki çerezden değil, her istekte veritabanından okunur. Rolü değişen ya da silinen hesap bir sonraki istekte etkilenir. Yetkisi yetmeyen kullanıcı 403 alır.

## 7. Adres listesi

### 7.1 Ziyaretçi sitesi

| Yöntem ve adres | İşlev |
|---|---|
| `GET /` | Ana sayfa (`/Anasayfa` buraya 301 ile yönlenir) |
| `GET /Hakkimizda` | Hakkımızda |
| `GET /Hizmetlerimiz` | Hizmet listesi |
| `GET /Hizmetlerimiz/{baslik}-{id}` | Hizmet ayrıntısı |
| `GET /BlogPost?Page=&q=` | Blog listesi ve arama |
| `GET /BlogPost/{kategoriad}/{id}` | Kategori sayfası |
| `GET /BlogPost/etiket/{etiket}` | Etiket sayfası |
| `GET /BlogPost/{baslik}-{id}` | Blog yazısı |
| `GET /Iletisim` | İletişim sayfası |
| `POST /Home/Iletisim` | İletişim mesajı. AJAX yanıtı: `{ "basarili": bool, "mesaj": string }` |
| `POST /Home/YorumYap` | Yorum gönderimi. Yanıt: `false` = başarılı, `true` = hata |
| `GET /cerez-politikasi` | Çerez politikası |
| `GET /rss.xml` | RSS (15 dakika önbellek) |
| `GET /sitemap.xml` | Site haritası (1 saat önbellek) |
| `GET /robots.txt` | Tarama kuralları |
| `GET /llms.txt` | Yapay zekâ asistanları için site özeti (1 saat önbellek) |
| `GET /favicon.ico` | Site simgesine 301 |
| `/Hata/Durum/{kod}`, `/Hata/Bulunamadi`, `/Hata/Sunucu` | Hata sayfaları |

Büyük/küçük harfi, sondaki eğik çizgisi ya da başlık kısmı farklı olan adresler kalıcı adrese 301 ile yönlenir.

### 7.2 Yönetim paneli

| Adres | İşlev | Yetki |
|---|---|---|
| `/yonetimpaneli` | Özet | Editör, Admin |
| `/yonetimpaneli/giris` | Giriş formu (gönderim: `POST /Admin/Login`) | Herkes |
| `POST /Admin/Logout` | Çıkış | Herkes |
| `/Admin/ResetPassword` | Sıfırlama bağlantısı isteme | Herkes |
| `/Admin/YeniSifre?token=` | Yeni şifre belirleme | Geçerli bağlantı |
| `/Blog/Index`, `Create`, `Edit/{id}`, `Delete/{id}` | Blog yazıları | Editör, Admin |
| `/Hizmet/Index`, `Create`, `Edit/{id}`; `POST Delete/{id}` | Hizmetler | Editör, Admin |
| `/Kategori/Index`, `Details/{id}`, `Create`, `Edit/{id}`, `Delete/{id}` | Kategoriler | Editör, Admin |
| `/Yorum/Index`, `Details/{id}`, `Create`, `Edit/{id}`, `Delete/{id}`; `POST OnayDegistir/{id}` | Yorumlar | Editör, Admin |
| `POST /Medya/Yukle` | Editörden resim yükleme | Editör, Admin |
| `/Kimlik/Index`, `Edit/{id}` | Site kimliği | Admin |
| `/Tema/Index` | Site teması | Admin |
| `/Hakkimizda/Index`, `Edit/{id}` | Hakkımızda metni | Admin |
| `/Slider/Index`, `Details/{id}`, `Create`, `Edit/{id}`, `Delete/{id}` | Slaytlar | Admin |
| `/Iletisim/Index`, `Details/{id}`, `Create`, `Edit/{id}`, `Delete/{id}` | İletişim bilgileri | Admin |
| `/Admin/Adminler`, `Create`, `Edit/{id}`; `POST Delete/{id}` | Yöneticiler | Admin |

Dışarıya açık bir REST API yoktur.

## 8. Veri modeli

```mermaid
erDiagram
    Kategori |o--o{ Blog : "kategori silinince boş kalır"
    Blog |o--o{ Yorum : "yazıyla birlikte silinir"
```

Diğer tablolar birbirine bağlı değildir.

| Tablo | Sütunlar |
|---|---|
| **Blog** | `BlogId`, `Baslik`, `Icerik`, `ResimURL`, `KategoriId` (boş olabilir), `YayinTarihi`, `GuncellemeTarihi`, `Yazar` (100), `Etiketler` (250) |
| **Kategori** | `KategoriId`, `KategoriAd` (50, `citext`), `Aciklama` |
| **Yorum** | `YorumId`, `AdSoyad` (50), `Icerik`, `Eposta`, `Onayli`, `BlogId` (boş olabilir) |
| **Hizmet** | `HizmetId`, `Baslik` (150), `Aciklama`, `ResimUrl` |
| **Slider** | `SliderId`, `Baslik` (30), `Aciklama` (150), `ResimURL` (250) |
| **Kimlik** | `KimlikId`, `Title` (100), `Keywords` (200), `Description` (300), `LogoUrl`, `Unvan`, `SiteTemasi` (30) |
| **Hakkimizda** | `HakkimizdaId`, `Aciklama` |
| **Iletisim** | `IletisimId`, `Adres` (250), `Telefon` (250), `Eposta`, `Whatsapp`, `Facebook`, `Twitter`, `Instagram` |
| **Admin** | `AdminId`, `Eposta` (50, `citext`, benzersiz), `Sifre` (100), `Yetki`, `SifreSifirlamaToken` (64), `SifreSifirlamaSonTarih`, `HataliGirisSayisi`, `KilitBitis` |
| **DataProtectionKeys** | `Id`, `FriendlyName`, `Xml` |

- `citext` sütunları büyük/küçük harf farkı gözetmeden karşılaştırılır. Kategori adının benzersizliğini uygulama denetler; veritabanında benzersiz dizin yalnızca `Admin.Eposta` üzerindedir.
- Tarihler saat dilimsiz tutulur. Yayın ve şifre sıfırlama tarihleri sunucunun yerel saatiyle, `KilitBitis` UTC ile yazılır. Docker imajı `Europe/Istanbul` saatini kullanır.
- `Kimlik`, `Hakkimizda` ve `Iletisim` tek kayıtlık ayar tablolarıdır. İlk ikisi boşsa güncelleme sırasında varsayılan içerikle doldurulur.
- Şema yalnızca migration ile değişir. Şu an tek migration vardır: `20261218220719_Baslangic`.

## 9. Güvenlik

**Şifre ve oturum**

- Şifreler tuzlu PBKDF2-HMAC-SHA256 (600.000 tur) ile saklanır. Eski MD5 ve PBKDF2-SHA1 kayıtları başarılı girişte yükseltilir.
- Oturum çerezi (`.KurumsalPanel`) şifreli ve HttpOnly'dir, canlıda yalnızca HTTPS ile gider. Çerezdeki damga şifreden türetilir; şifre değişince eski oturumlar düşer.
- Çerez ve form anahtarları veritabanındaki `DataProtectionKeys` tablosundadır; böylece birden fazla kopya aynı anahtarı kullanır.

**Kaba kuvvet ve kötüye kullanım sınırları**

| İşlem | Sınır | Nerede tutulur |
|---|---|---|
| Hatalı giriş, kayıtlı hesap | Art arda 5 hatada 10 dakika kilit | Veritabanı |
| Hatalı giriş, IP ya da kayıtsız e-posta | 10 dakikada 5 | Bellek |
| Şifre sıfırlama isteği, IP ve e-posta başına | 15 dakikada 3 | Bellek |
| İletişim mesajı, IP başına | 10 dakikada 3 | Bellek |
| Yorum, IP başına | 10 dakikada 5 | Bellek |

Kayıtsız e-postayla girişte de aynı süre harcanır; yanıt süresinden hesabın varlığı anlaşılmaz. Sıfırlama anahtarının kendisi değil SHA-256 özeti saklanır.

**Form ve içerik**

- Bütün `POST` işlemlerinde CSRF belirteci zorunludur.
- İletişim ve yorum formlarında botlara karşı gizli tuzak alan vardır.
- Biçimli metinler hem kaydederken hem gösterirken temizlenir; betikler ve olay öznitelikleri silinir.
- Girişten sonraki dönüş adresi yalnızca site içi olabilir.

**Yanıt başlıkları**

- Content-Security-Policy satır içi betikleri sitede ve panelde engeller. Google Analytics adresleri yalnızca kimlik tanımlıysa eklenir.
- `X-Frame-Options: SAMEORIGIN`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`; canlıda HSTS. `Server` başlığı gönderilmez.

**Veritabanı yetkisi:** Docker kurulumunda site, yalnızca veri okuyup yazabilen `kurumsal_web` rolüyle bağlanır; şemayı değiştiremez. Vercel'de aynı düzen isteğe bağlı kurulur.

## 10. SEO ve yapay zekâ aramaları

- Sayfaya özel başlık ve açıklama, kalıcı adres (canonical), Open Graph ve X kartı.
- schema.org verisi (JSON-LD): kurum, web sitesi ve site içi arama, hakkımızda ve iletişim sayfası, hizmet listesi, hizmet, blog yazısı, konum çubuğu.
- Başlıktan üretilen Türkçe karaktersiz adresler.
- Arama sonuçları, ikiden az yazılı etiket sayfaları, planlı yazı ön izlemesi ve panel `noindex` taşır.
- Site haritasında sabit sayfalar, hizmetler, kategoriler ve yayındaki yazılar bulunur; etiket sayfaları bulunmaz.
- `/llms.txt` sayfaları, hizmetleri ve son 20 yazıyı özetleriyle listeler.
- Mutlak adresler `Site:SiteAdresi` ayarından üretilir. Boşsa isteğin alan adı kullanılır ve canlıda açılışta günlüğe uyarı yazılır.

## 11. Resim, e-posta ve günlük

**Resimler**

- `.jpg`, `.jpeg`, `.png`; en fazla 4 MB ve 40 megapiksel. Uzantının yanında dosyanın gerçekten resim olduğu da denetlenir.
- Oran korunarak küçültülür, küçük resimler büyütülmez. Telefon fotoğraflarının yönü düzeltilir. Dosya adı rastgele üretilir.
- `BLOB_READ_WRITE_TOKEN` tanımlıysa Vercel Blob'a, değilse `wwwroot/Uploads` klasörüne yazılır.
- Kapak, hizmet, slayt ya da logo resmi değiştirilince eskisi silinir.

**E-posta**

- Şifre sıfırlama e-postaları 100 işlik bir kuyruktan arka planda gönderilir.
- İletişim mesajı istek sırasında gönderilir; başarısız olursa ziyaretçiye söylenir ve hata günlüğe yazılır.

**Günlük**

- Hatalar `App_Data/Logs/hatalar-YYYY-AA-GG.log` dosyalarına yazılır. Dosya 5 MB'ı geçince yeni parça açılır, 30 günden eskiler silinir (süre ayarlanabilir).

## 12. Ön yüz ve temalar

| Kod | Tema | Görünüm |
|---|---|---|
| `murekkep` (varsayılan) | Mürekkep ve fosfor | Lacivert, fosforlu sarı vurgu |
| `grafit` | Grafit ve turuncu | Nötr gri, turuncu vurgu |
| `cam` | Çam ve nane | Koyu yeşil, nane vurgu |
| `petrol` | Petrol ve mercan | Petrol mavisi, mercan vurgu |
| `bordo` | Bordo ve kum | Koyu bordo, kum sarısı vurgu |

- Her temanın açık ve koyu görünümü vardır. Yeni tema eklerken `Helper/SiteTemalari.cs` ile `site-temalari.css` birlikte güncellenir.
- Yazı tipleri (Bricolage Grotesque, Instrument Sans) sitenin kendi sunucusundan gelir.
- Ziyaretçi sitesi Bootstrap'ın yalnızca kullanılan kurallarını yükler. Görünümlere yeni bir Bootstrap sınıfı ya da simgesi eklenince `tools/css-kirp.cjs` yeniden çalıştırılmalıdır; unutulursa `SiteCssTests` hata verir.
- Statik dosyalar 1 yıl önbellekte tutulur. Sitenin kendi CSS ve JavaScript dosyaları adreslerindeki sürüm ekiyle yenilenir.

## 13. Ayarlar

Ortam değişkeninde `:` yerine `__` yazılır (ör. `Site__SiteAdresi`).

| Ayar | Görevi |
|---|---|
| `ConnectionStrings:KurumsalDB` | Uygulamanın veritabanı bağlantısı; boşsa `DATABASE_URL` okunur. İkisi de yoksa uygulama açılmaz |
| `ConnectionStrings:KurumsalDBYonetim` | Migration bağlantısı; boşsa `DATABASE_URL_UNPOOLED`, o da yoksa uygulamanınki |
| `Veritabani:AcilistaGuncelle` | Açılışta migration uygula (varsayılan `true`) |
| `Veritabani:UygulamaKullanicisi`, `Veritabani:UygulamaSifresi` | `veritabani-guncelle` komutunun hazırlayacağı kısıtlı rol |
| `Site:SiteAdresi` | Sitenin kalıcı adresi; canlıda doldurulmalı |
| `Site:IletisimAliciMail` | İletişim mesajlarının gideceği adres |
| `Site:GoogleSiteDogrulama` | Search Console doğrulama kodu |
| `Site:GoogleAnalyticsId` | GA4 kimliği (`G-…`); boşsa analitik ve çerez bandı kapalı |
| `Site:HataGunluguSaklamaGun` | Günlük saklama süresi (varsayılan 30, `0` = silme) |
| `Site:ArkadaVekil` | Ters vekil arkasında `true`; Vercel'de kendiliğinden açılır |
| `Smtp:Sunucu`, `Port`, `Ssl`, `Kullanici`, `Sifre`, `Gonderen` | E-posta gönderimi |
| `BLOB_READ_WRITE_TOKEN` | Vercel Blob anahtarı |
| `AllowedHosts` | Kabul edilen alan adları |
| `PORT` | Dinlenecek port; Vercel'de `8080` |

Şifreler ve anahtarlar depoya girmez: geliştirmede user-secrets, sunucuda ortam değişkeni ya da `appsettings.Production.json` kullanılır.

## 14. Komutlar ve araçlar

Komutlar depo kökünden çalıştırılır.

| Komut | Görevi |
|---|---|
| `dotnet run --project CorporateWebsite` | Siteyi çalıştırır (`https://localhost:61593`) |
| `dotnet run --project CorporateWebsite -- yonetici-ekle ornek@alanadi.com` | Admin yetkili yönetici oluşturur; şifreyi sorar |
| `dotnet run --project CorporateWebsite -- veritabani-guncelle` | Migration'ları uygular, istenirse kısıtlı rolü hazırlar |
| `dotnet ef migrations add KisaAd --project CorporateWebsite -o Migrations` | Yeni migration üretir |
| `dotnet test CorporateWebsite.Tests` | Testleri çalıştırır |
| `node tools/css-kirp.cjs` | Kırpılmış Bootstrap dosyalarını üretir |
| `python tools/SiteSimgesi.py` | Site simgelerini üretir |

## 15. Yayın

| Ortam | Yapı | Dikkat edilecekler |
|---|---|---|
| **Vercel + Neon** | `Dockerfile` ile kapsayıcı, Neon PostgreSQL, Vercel Blob | Disk kalıcı değildir; Blob anahtarı ve `PORT=8080` gerekir. `master` dalına her gönderim yeniden yayınlar |
| **Linux (Docker)** | `docker-compose.yml`: `veritabani` (tek seferlik hazırlık), `web`, `postgres`, `caddy` | HTTPS sertifikasını Caddy alır. `pg-verisi` ve `yuklemeler` birimleri yedeklenmelidir |
| **Windows (IIS)** | ASP.NET Core 10 Hosting Bundle | `App_Data` ve `wwwroot/Uploads` için yazma izni gerekir |

Uygulama kapsayıcıda root olmayan kullanıcıyla ve 8080 portunda çalışır. Adım adım kurulum ve yedekleme için [README](../README.md).

## 16. Testler ve sürekli entegrasyon

- `CorporateWebsite.Tests` içinde 122 test vardır; 32'si gerçek bir PostgreSQL ister.
- Veritabanı testleri `KURUMSAL_TEST_SUNUCU` değişkenindeki sunucuda geçici `kurumsal_birim_test` veritabanını kurar ve sonunda siler. Değişken yoksa bu testler "sonuçsuz" sayılır.
- GitHub Actions, `master` dalına her gönderimde ve her pull request'te çalışır: derleme (uyarılar hata sayılır), bütün testler, bilinen açığı olan paket denetimi ve Docker imajı.
- Dependabot bağımlılıkları haftalık denetler.

## 17. Bilinen sınırlar

- **İletişim mesajları saklanmaz.** SMTP çalışmazsa mesaj kaybolur; ziyaretçi hata mesajı görür.
- **WhatsApp alanı sitede gösterilmez.** Panelde kaydedilir ama ziyaretçi sayfalarında kullanılmaz.
- **Anahtar kelimeler sayfalara basılmaz.** Site kimliğinde zorunlu alandır ama sitede kullanılmaz.
- **Yorum formu JavaScript ister.** JavaScript kapalıyken yorum kaydedilir ama ziyaretçi sayfa yerine yalnızca `false` ya da `true` görür.
- **Bellekteki sınırlar kopyaya özeldir.** Birden fazla kopya çalışırsa IP sınırları her kopyada ayrı sayılır ve yeniden başlatmada sıfırlanır. Hesap kilidi bundan etkilenmez.
- **E-posta kuyruğu bellektedir.** Uygulama kapanırsa bekleyen sıfırlama e-postaları kaybolur; yeniden istenmelidir.
- **Günlükler diske yazılır.** Vercel'de disk kalıcı olmadığı için eski dosyalar korunmaz.
- **Editör resimleri kendiliğinden silinmez.** Metnin içine eklenen resimler, yazı silinse de depoda kalır.
- **RSS, site haritası ve `llms.txt` önbellektedir.** Yeni içerik bu dosyalarda 15 dakika ile 1 saat arasında gecikmeyle görünür.
