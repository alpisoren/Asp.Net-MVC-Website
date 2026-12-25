# CorporateWebsite

Alp İŞÖREN

**ASP.NET Core (.NET 10)** ile yazılmış kurumsal web sitesi ve yönetim paneli. Veritabanı PostgreSQL; **Vercel + Neon** üzerinde, kendi Linux sunucunuzda (Docker) ya da Windows'ta (IIS) çalışır.

- **Ziyaretçi sitesi:** Ana sayfa, Hakkımızda, Hizmetlerimiz, Blog (kategoriler, etiketler, arama, yorumlar, RSS), İletişim
- **Yönetim paneli** (`/yonetimpaneli`): içerik yönetimi, yorum onayı, site kimliği, yöneticiler (Admin / Editör)

## Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Geliştirme ortamı: **Visual Studio 2026** (ASP.NET ve web geliştirme iş yükü), VS Code ya da Rider. *Visual Studio 2022 .NET 10 projelerini açamaz.*
- **PostgreSQL 15+**: geliştirmede yerel kurulum ya da `docker run -d -p 5432:5432 -e POSTGRES_PASSWORD=... postgres:17`; canlıda [Neon](https://neon.tech) (Docker yayınında konteyner hazır)

## Geliştirme ortamında çalıştırma

1. Depoyu klonlayın, `CorporateWebsite/CorporateWebsite.sln` çözümünü açın (ya da `dotnet build`).
2. **Veritabanı:** `CorporateWebsite/appsettings.Development.json` yerel PostgreSQL'deki `kurumsal` veritabanını gösterir (`Host=localhost;Database=kurumsal;Username=postgres`). Veritabanını bir kez oluşturun (`createdb -U postgres kurumsal`) ve şifreyi user-secrets'a yazın:
   ```powershell
   cd CorporateWebsite
   dotnet user-secrets set "ConnectionStrings:KurumsalDB" "Host=localhost;Database=kurumsal;Username=postgres;Password=<sifre>"
   ```
3. **E-posta (SMTP) şifresi depoya girmez**, .NET'in kullanıcıya özel *user-secrets* deposunda tutulur:
   ```powershell
   cd CorporateWebsite
   dotnet user-secrets set "Smtp:Kullanici" "ornek@yandex.com"
   dotnet user-secrets set "Smtp:Sifre" "<yandex-uygulama-sifresi>"
   dotnet user-secrets set "Smtp:Gonderen" "Kurumsal <ornek@yandex.com>"
   ```
   Yandex için hesapta **Tüm ayarlar → Posta programları** sayfasında IMAP ve "Uygulama şifreleri" açık olmalı; şifre olarak **Yandex ID → Güvenlik → Uygulama şifreleri → Posta** ile oluşturulan 16 harflik uygulama şifresi kullanılır.
4. `dotnet run --project CorporateWebsite` (ya da F5). Tablolar açılışta `Migrations/` altındaki migration'larla oluşturulur/güncellenir. Yüklenen resimler geliştirmede `wwwroot/Uploads` altına yazılır.

### İlk yönetici hesabı

Boş bir veritabanında yönetici yoktur. Uygulamanın kendi komutuyla oluşturun (şifre ekranda gösterilmeden sorulur):

```powershell
dotnet run --project CorporateWebsite -- yonetici-ekle ornek@alanadi.com
```

Sonraki yöneticileri panelden (**Yöneticiler → Yeni Yönetici**) ekleyebilirsiniz. Şifreler PBKDF2-HMAC-SHA256 (600.000 tur) ile saklanır; .NET Framework sürümünden kalan eski kayıtlar (PBKDF2-SHA1, MD5) ilk başarılı girişte otomatik yükseltilir.

## Ayarlar (`appsettings.json`)

| Ayar | Ne işe yarar |
|---|---|
| `ConnectionStrings:KurumsalDB` | PostgreSQL bağlantısı: `Host=...;Database=...;Username=...;Password=...` ya da Neon'un verdiği `postgresql://...` adresi. Boşsa `DATABASE_URL` ortam değişkeni okunur (Vercel'in Neon entegrasyonu bunu kendisi tanımlar) |
| `ConnectionStrings:KurumsalDBYonetim` | İsteğe bağlı: migration'ları uygulayacak ayrı bağlantı (tablo oluşturma yetkili). Boşsa `DATABASE_URL_UNPOOLED`, o da yoksa uygulamanın bağlantısı kullanılır |
| `BLOB_READ_WRITE_TOKEN` | Vercel Blob anahtarı. Tanımlıysa yüklenen resimler Blob'a gider (Vercel'de zorunlu: sunucu diski kalıcı değil); boşsa `wwwroot/Uploads` |
| `Veritabani:AcilistaGuncelle` | Açılışta bekleyen migration'ları uygula (varsayılan `true`) |
| `Site:SiteAdresi` | Kalıcı alan adı (ör. `https://www.alanadi.com.tr`). Canonical, Open Graph, sitemap, RSS ve robots.txt bunu kullanır. **Canlıda mutlaka doldurun** |
| `Site:IletisimAliciMail` | İletişim formundan gelen mesajların gideceği adres |
| `Site:GoogleSiteDogrulama` | Google Search Console "HTML etiketi" doğrulama kodu |
| `Site:GoogleAnalyticsId` | GA4 ölçüm kimliği (`G-XXXXXXXXXX`). Boşsa analitik ve çerez bandı tamamen kapalı |
| `Site:HataGunluguSaklamaGun` | `App_Data/Logs` günlüklerinin saklanacağı gün (varsayılan 30) |
| `Site:ArkadaVekil` | Uygulama Caddy/Nginx/IIS gibi bir ters vekilin arkasındaysa `true` (gerçek IP ve https). Vercel'de kendiliğinden açılır |
| `Smtp:*` | `Sunucu`, `Port`, `Ssl`, `Kullanici`, `Sifre`, `Gonderen` |

Gizli değerler (`Smtp:Sifre`, bağlantı şifresi) **depoya girmez**: geliştirmede user-secrets, sunucuda ortam değişkeni (`Smtp__Sifre`, `ConnectionStrings__KurumsalDB`) ya da git'e eklenmeyen `appsettings.Production.json`.

## Vercel + Neon ile yayın

Vercel'in **Container runtime**'ı depo kökündeki `Dockerfile`'ı derleyip çalıştırır (`vercel.json` gerekmez); veritabanı **Neon** (sunucusuz PostgreSQL), yüklenen resimler **Vercel Blob**'dadır. Vercel'de disk kalıcı değildir ve kopyalar trafik yokken kapanır: bu yüzden resimler Blob'a, çerez/CSRF şifreleme anahtarları veritabanına (`DataProtectionKeys` tablosu) yazılır. Container runtime şu an beta; Hobby planında da açık.

1. **Proje:** Vercel'de *Add New → Project* ile bu GitHub deposunu içe aktarın. Kökteki `Dockerfile` görülür ve **Container** ön ayarı seçilir (görülmezse: `vercel project update --framework container --yes`).
2. **Veritabanı:** Projenin *Storage* sekmesinden **Neon** (Marketplace) veritabanı oluşturup projeye bağlayın. Entegrasyon `DATABASE_URL` (havuzlu, uygulama için) ve `DATABASE_URL_UNPOOLED` (doğrudan, migration için) değişkenlerini kendisi tanımlar. Bölgeyi Vercel fonksiyon bölgesine yakın seçin (ör. Frankfurt `eu-central-1`, Vercel'de `fra1`).
   Neon'u Vercel dışında açtıysanız bu iki değişkeni Neon panelindeki *Connect* bağlantılarıyla elle ekleyin (*Pooled connection* açık / kapalı).
3. **Resimler:** *Storage → Create → Blob* ile **public** erişimli bir Blob mağazası oluşturup projeye bağlayın; `BLOB_READ_WRITE_TOKEN` tanımlanır.
4. **Ortam değişkenleri** (*Settings → Environment Variables*, Production):

   | Değişken | Değer |
   |---|---|
   | `PORT` | `8080` (imaj root olmayan kullanıcıyla çalışır; Vercel'in varsayılanı 80 açılamaz) |
   | `Site__SiteAdresi` | `https://www.alanadi.com.tr` (alan adı yoksa `https://<proje>.vercel.app`) |
   | `AllowedHosts` | `www.alanadi.com.tr;alanadi.com.tr;<proje>.vercel.app` |
   | `Site__IletisimAliciMail`, `Smtp__Kullanici`, `Smtp__Sifre`, `Smtp__Gonderen` | İletişim formu ve şifre sıfırlama e-postaları |
   | `Site__GoogleSiteDogrulama`, `Site__GoogleAnalyticsId` | İsteğe bağlı |

5. **Deploy** edin (`master`'a her push yeniden yayınlar). İlk açılışta tablolar migration'larla `DATABASE_URL_UNPOOLED` üzerinden oluşturulur; sonraki açılışlarda yalnızca bekleyen migration varsa uygulanır (aynı anda açılan kopyalar sırayla bekler).
6. **İlk yönetici:** Vercel'de komut çalıştırılamaz; kendi bilgisayarınızdan Neon'a bağlanarak oluşturun (şifre ekranda gösterilmeden sorulur):
   ```powershell
   $env:ConnectionStrings__KurumsalDB = "<Neon DATABASE_URL_UNPOOLED adresi>"
   dotnet run --project CorporateWebsite -- yonetici-ekle ornek@alanadi.com
   Remove-Item Env:ConnectionStrings__KurumsalDB
   ```
7. **Alan adı:** *Settings → Domains*'den ekleyin; HTTPS'i Vercel verir.

**En az yetkiyle çalıştırmak (önerilir):** Yukarıdaki kurulumda site, Neon'un veritabanı sahibi rolüyle (`neondb_owner`) bağlanır. Sitenin yalnızca veri okuyup yazabilen bir rolle çalışması için migration'ları kendi bilgisayarınızdan uygulayıp rolü oluşturun:
```powershell
$env:ConnectionStrings__KurumsalDB = "<Neon DATABASE_URL_UNPOOLED adresi>"
$env:Veritabani__UygulamaKullanicisi = "kurumsal_web"
$env:Veritabani__UygulamaSifresi = "<en az 12 karakter, rastgele>"
dotnet run --project CorporateWebsite -- veritabani-guncelle
Remove-Item Env:ConnectionStrings__KurumsalDB, Env:Veritabani__UygulamaKullanicisi, Env:Veritabani__UygulamaSifresi
```
Sonra Vercel'de `ConnectionStrings__KurumsalDB` = `postgresql://kurumsal_web:<sifre>@<Neon havuzlu sunucu adı>/neondb?sslmode=require` ve `Veritabani__AcilistaGuncelle` = `false` tanımlayın. Sonraki şema değişikliklerinde `veritabani-guncelle` komutunu deploy'dan önce aynı şekilde çalıştırın.

**Yedek ve geri alma:** Neon değişiklik geçmişini planınızdaki süre kadar saklar (*point-in-time restore*); şema değişikliğinden önce Neon panelinden bir *branch* açmak en hızlı yedektir. Elle yedek: `pg_dump "<DATABASE_URL_UNPOOLED>" -Fc -f kurumsal.dump`.

## Linux sunucuda yayın (Docker)

Depo kökündeki `docker-compose.yml` siteyi, **PostgreSQL 17**'yi ve otomatik HTTPS veren **Caddy**'yi tek komutla kurar.

```bash
# Ubuntu 24.04 VPS (2 vCPU / 4 GB RAM yeterli); Docker kurulu olmalı: https://docs.docker.com/engine/install/ubuntu/
git clone <depo-adresi> kurumsal && cd kurumsal
cp .env.example .env      # ALAN_ADI, PG_SAHIP_SIFRE, PG_UYGULAMA_SIFRE, SMTP_* değerlerini doldurun
docker compose up -d --build
docker compose run --rm -it web yonetici-ekle ornek@alanadi.com
```

- Alan adının DNS **A kayıtları** (`@` ve `www`) sunucu IP'sini göstermeli; sertifikayı Caddy kendisi alır ve yeniler.
- Site PostgreSQL'e veritabanı sahibiyle (`postgres`) değil, yalnızca tablo okuyup yazabilen `kurumsal_web` rolüyle bağlanır (şema değiştiremez, rol yönetemez). Migration'ları ve bu rolü, siteden önce bir kez çalışıp çıkan `veritabani` servisi hazırlar (`veritabani-guncelle` komutu); şifre `.env` → `PG_UYGULAMA_SIFRE`.
- Kalıcı veriler Docker volume'larında: veritabanı (`pg-verisi`, çerez şifreleme anahtarları dahil), yüklenen resimler (`yuklemeler`), günlükler (`uygulama-verisi`). `.env`'e `BLOB_READ_WRITE_TOKEN` eklerseniz resimler Vercel Blob'a gider.
- Yedek: `docker compose exec postgres pg_dump -U postgres -Fc kurumsal -f /yedek/kurumsal.dump` → dosya sunucuda `./yedek/` altında; sunucu dışına kopyalayın. `yuklemeler` volume'unu da yedekleyin.
- Güncelleme: `git pull && docker compose up -d --build` (`veritabani` servisi bekleyen migration'ları uygular; önce yedek alın).

## Windows sunucuda yayın (IIS)

1. Sunucuya **ASP.NET Core 10 Hosting Bundle** ve PostgreSQL kurun (ya da Neon'a bağlanın).
2. `dotnet publish CorporateWebsite -c Release -o yayin` → klasörü sunucuya kopyalayın (yayın paketi `web.config`'i kendisi üretir).
3. IIS'te site oluşturun; uygulama havuzu **No Managed Code**. `App_Data` ve `wwwroot/Uploads` klasörlerine havuz kimliğine yazma izni verin.
4. Ayarları sunucudaki `appsettings.Production.json`'a ya da ortam değişkenlerine yazın; HTTPS için win-acme (Let's Encrypt).
   `Site:SiteAdresi`'ni doldurun ve `AllowedHosts`'u alan adınızla sınırlayın (ör. `"www.alanadi.com.tr;alanadi.com.tr"`): sahte `Host` başlıklı istekler reddedilir.

## Veritabanı değişiklikleri (migration)

Şema yalnızca kod tabanlı migration ile değişir (**EF Core 10 + Npgsql**). Araç depoda tanımlı (`.config/dotnet-tools.json`); varlığı değiştirdikten sonra:

```powershell
dotnet tool restore                                                   # ilk seferde: dotnet-ef aracını kurar
dotnet ef migrations add KisaAd --project CorporateWebsite -o Migrations
dotnet ef migrations list --project CorporateWebsite                  # uygulanmış / bekleyen migration'lar
```

Üretilen dosyayı gözden geçirin (ör. yeniden adlandırmada EF "ekle + sil" üretebilir, `RenameColumn` ile değiştirin). Uygulama açılışta bekleyen migration'ları uygular (`Veritabani:AcilistaGuncelle`, varsayılan `true`). Site en az yetkili bir rolle çalışıyorsa bunu `false` yapın ve migration'ları yetkili bağlantıyla ayrı çalıştırın: `dotnet CorporateWebsite.dll veritabani-guncelle` (`Veritabani:UygulamaKullanicisi` / `UygulamaSifresi` doluysa o rolü de okuma/yazma yetkisiyle oluşturur; Docker'da `veritabani` servisi bunu yapar).

E-posta (`Admin.Eposta`) ve kategori adı `citext` sütunlarıdır: SQL Server'daki gibi büyük/küçük harf farkı gözetmeden karşılaştırılır. Tarihler saat dilimsiz (`timestamp without time zone`) tutulur; Docker imajı `TZ=Europe/Istanbul` ile çalışır.

## Site simgesi

Simgeler (32, 48, 96 ve 180 piksel) tek harften üretilir; varsayılan tema renkleri ve başlık yazı tipiyle "K". Pillow gerekir (`pip install pillow`):

```powershell
python tools\SiteSimgesi.py                                          # temanın simgesi
python tools\SiteSimgesi.py --harf A --zemin "#0B3D2E" --renk "#FFFFFF"
```

## Bootstrap CSS'ini kırpma

Ziyaretçi sitesi Bootstrap'ın ve Bootstrap Icons'un tamamını değil, yalnızca kullandığı kuralları yükler (`bootstrap.site.min.css`, `bootstrap-icons.site.min.css`; 215 KB yerine yaklaşık 38 KB). Görünümlere ya da site JS'ine yeni bir Bootstrap sınıfı veya `bi-*` simgesi eklediğinizde dosyaları yeniden üretin (Node.js gerekir):

```powershell
npm install --no-save purgecss@7
node tools\css-kirp.cjs
```

Unutursanız `SiteCssTests` testi, kırpılmış dosyada olmayan sınıfın adını vererek düşer. Yönetim paneli kırpılmaz, tam dosyaları kullanmaya devam eder.

## Testler

```powershell
dotnet test CorporateWebsite.Tests
```

MSTest. `Veritabani` kategorisindeki testler `KURUMSAL_TEST_SUNUCU` ortam değişkenindeki PostgreSQL sunucusunda (veritabanı oluşturma yetkili bir bağlantı, ör. `Host=localhost;Username=postgres;Password=...`) geçici `kurumsal_birim_test` veritabanını oluşturur, tüm migration'ları uygular ve sonunda siler; geliştirme veritabanınıza dokunmaz. Değişken tanımlı değilse bu testler *sonuçsuz* (inconclusive) sayılır.

Her push (`master`) ve pull request'te GitHub Actions ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) projeyi uyarılar hata sayılarak derler, testleri bir PostgreSQL 17 konteynerine karşı çalıştırır, bilinen açığı olan NuGet paketi varsa başarısız olur ve Docker imajını derler. SDK sürümü kök dizindeki `global.json` ile .NET 10'a sabitlenmiştir (10.0.405 ve üstü 10.0 sürümleri); yerelde de aynı SDK kullanılır. Dependabot .NET SDK, NuGet, Docker ve Actions bağımlılıkları için haftalık güncelleme önerir.

## Proje yapısı

| Klasör | İçerik |
|---|---|
| `Program.cs` | Açılış: ayarlar, migration'lar, kimlik doğrulama, hata sayfaları, güvenlik başlıkları, statik dosyalar |
| `Controllers/` | Site (`HomeController`), panel controller'ları, hata sayfaları (`HataController`) |
| `ViewComponents/` | Blog kenar çubuğu parçaları, panel yorum rozeti |
| `Services/` | İş kuralları ve veri erişimi |
| `Migrations/` | Kod tabanlı EF Core migration'ları (PostgreSQL) |
| `Models/` | EF varlıkları, form modelleri, `KurumsalDBContext` |
| `Filters/` | `AdminAuthorize` (yetki), `GuvenlikBasliklari` (CSP) |
| `Helper/` | Şifre, oturum, resim (SkiaSharp), HTML temizleme, SEO, etiket, istek sınırı, günlük, e-posta, ayarlar |
| `wwwroot/Content/SiteLayout/` | Ziyaretçi sitesi teması, yazı tipleri, betikler |
| `wwwroot/Content/AdminLayout/` | Panel teması (`css/panel.css`, `js/admin.js`, `vendor/`) |
| `wwwroot/Uploads/` | Yüklenen resimler, Blob kullanılmıyorsa (yayın paketine girmez) |
| `Dockerfile`, `docker-compose.yml`, `deploy/Caddyfile` | Vercel (yalnızca `Dockerfile`) ve Linux/Docker yayını |
| `design-system/kurumsal-web/MASTER.md` | Renk, yazı tipi ve bileşen kuralları |

## SEO ve Google araçları

- Her sayfada başlık, açıklama, canonical, Open Graph / Twitter etiketleri; ana sayfada `Organization` + `WebSite` (site içi arama), yazılarda `BlogPosting`, iç sayfalarda `BreadcrumbList` JSON-LD.
- Arama sonuçları `noindex`; olmayan sayfalar tasarımlı ve **gerçek 404** döner; `/Anasayfa` → `/` (301).
- Google Analytics yalnızca ziyaretçi çerez bandında **Kabul et** derse yüklenir (KVKK); reklam izinleri kapalı. Çerez politikası: `/cerez-politikasi`.
- Yayından sonra: Search Console'da alan adını doğrulayın ve `/sitemap.xml`'i gönderin; [PageSpeed Insights](https://pagespeed.web.dev/) ve [Zengin Sonuçlar Testi](https://search.google.com/test/rich-results) ile canlı adresi test edin.

## Güvenlik notları

- Panel oturumu şifreli, `HttpOnly` bir çerezle tutulur (`.KurumsalPanel`, ASP.NET Core cookie authentication). "Beni hatırla" 14 gün; yetki her istekte veritabanından okunur.
- Çerez/CSRF şifreleme anahtarları veritabanında (`DataProtectionKeys` tablosu). Aynı veritabanına bağlanan bütün sunucular aynı anahtarları kullanır; veritabanı yedekleri bu anahtarları da içerir, güvenli yerde saklayın.
- Canlıda HTTPS zorunlu (HSTS); çerezler yalnızca HTTPS üzerinden gider.
- Şifre değişince (sıfırlama ya da panelden) o hesabın açık oturumları bir sonraki istekte düşer: çerezdeki damga, şifre hash'inden türetilir ve her istekte karşılaştırılır.
- Art arda 5 hatalı şifre hesabı 10 dakika kilitler; kilit veritabanında tutulur. Kayıtlı olmayan e-postayla denemede de şifre doğrulaması kadar süre harcanır (yanıt süresinden hesap tespit edilemez).
- Şifre sıfırlama: IP ve e-posta başına 15 dakikada 3 istek; bağlantı `Site:SiteAdresi`'nden üretilir; e-posta arka planda gönderilir.
- Hatalar `App_Data/Logs/hatalar-YYYY-AA-GG.log` dosyalarına yazılır; dosya başına 5 MB, eski dosyalar silinir.
- Zengin metin editörü [Jodit](https://xdsoft.net/jodit/) (MIT); kaydedilen HTML HtmlSanitizer ile temizlenir. Resim işleme [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT).
