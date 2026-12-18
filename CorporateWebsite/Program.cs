using CorporateWebsite.Filters;
using CorporateWebsite.Helper;
using CorporateWebsite.Models.DataContext;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.WebEncoders;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Unicode;

var builder = WebApplication.CreateBuilder(args);
var ortam = builder.Environment;

// "Server: Kestrel" yanıt başlığı gönderilmez (sunucu yazılımı dışarıya söylenmez).
builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);

// Vercel (Container runtime) trafiği PORT ortam değişkenindeki porta yönlendirir (varsayılan 80).
// .NET imajları ASPNETCORE_HTTP_PORTS=8080 ile gelir; PORT verilmişse ona bağlanılır.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls("http://0.0.0.0:" + port.Trim());
}

// ---------------------------------------------------------------- Ayarlar
Ayarlar.Site = builder.Configuration.GetSection("Site").Get<SiteAyarlari>() ?? new SiteAyarlari();
Ayarlar.Smtp = builder.Configuration.GetSection("Smtp").Get<SmtpAyarlari>() ?? new SmtpAyarlari();
// Vercel'de HTTPS'i Vercel'in vekil sunucusu karşılar, uygulamaya http gelir: X-Forwarded-Proto okunmazsa
// UseHttpsRedirection sonsuz yönlendirme yapar. Vercel çalışma ortamında VERCEL=1 tanımlıdır.
if (Environment.GetEnvironmentVariable("VERCEL") == "1")
{
    Ayarlar.Site.ArkadaVekil = true;
}
KurumsalDBContext.BaglantiMetni = PostgresBaglantisi.Oku(builder.Configuration);
if (string.IsNullOrWhiteSpace(KurumsalDBContext.BaglantiMetni))
{
    throw new InvalidOperationException("Bağlantı dizesi yok: ortam değişkeni DATABASE_URL (Neon) ya da ConnectionStrings__KurumsalDB.");
}
ResimHelper.KokKlasor = ortam.WebRootPath;
// Vercel Blob anahtarı verilmişse yüklenen resimler Blob'a gider (sunucu diski kalıcı değil); yoksa wwwroot/Uploads.
ResimHelper.Depo = ResimDeposu.Olustur(builder.Configuration["BLOB_READ_WRITE_TOKEN"], ortam.WebRootPath);

// ---------------------------------------------------------------- Günlük (App_Data/Logs/hatalar-YYYY-AA-GG.log)
var veriKlasoru = Path.Combine(ortam.ContentRootPath, "App_Data");
try
{
    Trace.Listeners.Add(new GunlukDinleyici(Path.Combine(veriKlasoru, "Logs"), Ayarlar.Site.HataGunluguSaklamaGun));
    Trace.AutoFlush = true;
}
catch (Exception)
{
    // Günlük açılamazsa uygulama yine de çalışmaya devam etmeli.
}
builder.Logging.AddProvider(new TraceHataGunlukSaglayici());

// ---------------------------------------------------------------- Servisler
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<GuvenlikBasliklariAttribute>();
});
builder.Services.AddOutputCache();

// Şifre sıfırlama e-postaları arka planda gönderilir (yanıt SMTP'yi beklemez; bkz. MailKuyrugu).
builder.Services.AddHostedService<MailGonderici>();

// Türkçe karakterler HTML'e olduğu gibi yazılsın ("Hakk&#x131;m&#x131;zda" yerine "Hakkımızda").
// Kullanıcı girdisi yine kodlanır: <, >, &, " ve ' her zaman kaçışlanır.
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// Yönetim paneli oturumu: şifreli, HttpOnly çerez. İçinde yalnızca yönetici kimliği var;
// yetki her istekte veritabanından okunur (AdminAuthorizeAttribute).
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = ".KurumsalPanel";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = ortam.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        o.ExpireTimeSpan = YoneticiOturumu.OturumSuresi;
        o.SlidingExpiration = true;
        o.LoginPath = "/yonetimpaneli/giris";
    });

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = ".KurumsalForm";
    o.Cookie.SecurePolicy = ortam.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});

// Çerez/CSRF şifreleme anahtarları veritabanında (DataProtectionKeys tablosu): Vercel'de disk kalıcı değil ve
// aynı anda birden fazla kopya çalışabilir; hepsi aynı anahtarı kullanmalı, yoksa oturumlar ve formlar düşer.
builder.Services.AddTransient(_ => new KurumsalDBContext());
builder.Services.AddDataProtection()
    .SetApplicationName("KurumsalWeb")
    .PersistKeysToDbContext<KurumsalDBContext>();

if (Ayarlar.Site.ArkadaVekil)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // Vekil aynı makinede ya da aynı Docker ağında; bilinen adres listesi temizlenir.
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();

// ---------------------------------------------------------------- Veritabanı
// Komut satırı: migration'ları yetkili bağlantıyla uygular, uygulama kullanıcısını hazırlar ve çıkar.
//   dotnet CorporateWebsite.dll veritabani-guncelle   (Docker: docker-compose.yml → "veritabani" servisi)
if (args.Length > 0 && args[0] == VeritabaniKomutu.Ad)
{
    Environment.ExitCode = VeritabaniKomutu.Calistir(PostgresBaglantisi.YonetimOku(builder.Configuration),
        builder.Configuration["Veritabani:UygulamaKullanicisi"], builder.Configuration["Veritabani:UygulamaSifresi"]);
    return;
}

// Açılışta bekleyen migration'lar (bağlantının tablo oluşturma yetkisi gerekir). Uygulama en az yetkili rolle
// çalışıyorsa (Docker, Vercel) kapatılır: migration'ları ayrı "veritabani-guncelle" adımı yapar.
if (builder.Configuration.GetValue("Veritabani:AcilistaGuncelle", true))
{
    VeritabaniniGuncelle(PostgresBaglantisi.YonetimOku(builder.Configuration), app.Logger);
}

// Komut satırı: ilk yöneticiyi oluşturur ve çıkar (web sunucusu başlamaz).
//   dotnet CorporateWebsite.dll yonetici-ekle ornek@alanadi.com
if (args.Length > 0 && args[0] == "yonetici-ekle")
{
    Environment.ExitCode = YoneticiKomutu.Calistir(args);
    return;
}

// Mutlak adresler (canonical, sitemap, şifre sıfırlama bağlantısı) SiteAdresi boşsa isteğin Host başlığından üretilir.
if (!ortam.IsDevelopment() && string.IsNullOrWhiteSpace(Ayarlar.Site.SiteAdresi))
{
    app.Logger.LogWarning("Site:SiteAdresi boş: mutlak adresler isteğin Host başlığından üretilecek. "
        + "Canlıda kalıcı adresi (ör. https://www.alanadi.com.tr) girin ve AllowedHosts'u alan adıyla sınırlayın.");
}

// ---------------------------------------------------------------- İstek hattı
if (Ayarlar.Site.ArkadaVekil)
{
    app.UseForwardedHeaders();
}

if (ortam.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Hata/Sunucu");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Hata kodları (404, 403 ...) site tasarımındaki sayfalara; durum kodu korunur (soft 404 yok).
app.UseStatusCodePagesWithReExecute("/Hata/Durum/{0}");

// Güvenlik başlıkları (CSP ayrıca GuvenlikBasliklariAttribute'ta, sayfa türüne göre).
app.Use(async (context, next) =>
{
    var b = context.Response.Headers;
    b["X-Frame-Options"] = "SAMEORIGIN";
    b["X-Content-Type-Options"] = "nosniff";
    b["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

// Statik dosyalar 1 yıl önbellekte; kendi CSS/JS dosyalarımız asp-append-version ile sürümlenir.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers["Cache-Control"] = "public,max-age=31536000"
});

app.UseRouting();
app.UseOutputCache();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

/// <summary>Açılışta veritabanını son migration'a getirir (bkz. VeritabaniKomutu.Guncelle).</summary>
static void VeritabaniniGuncelle(string yonetimBaglantisi, ILogger logger)
{
    try
    {
        VeritabaniKomutu.Guncelle(yonetimBaglantisi);
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Veritabanı migration'ları uygulanamadı.");
        throw;
    }
}
