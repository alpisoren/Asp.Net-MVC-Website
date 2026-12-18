using CorporateWebsite.Models.DataContext;
using CorporateWebsite.Models.Model;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CorporateWebsite.Helper
{
    /// <summary>
    /// "dotnet CorporateWebsite.dll veritabani-guncelle" — yetkili bir bağlantıyla (veritabanı sahibi, ör. Neon'da
    /// neondb_owner) bekleyen migration'ları uygular ve isteğe bağlı olarak uygulamanın kullanacağı en az yetkili
    /// PostgreSQL rolünü hazırlar, sonra çıkar. Böylece site, şema değiştirme yetkisi olmayan bir rolle çalışabilir:
    /// bir açık olsa bile yalnızca tablo verisine erişilebilir.
    /// </summary>
    public static class VeritabaniKomutu
    {
        public const string Ad = "veritabani-guncelle";

        private static readonly Regex KullaniciDeseni = new Regex("^[a-z_][a-z0-9_]{2,62}$", RegexOptions.Compiled);

        /// <param name="yonetimBaglantisi">Migration'ları uygulayacak bağlantı (bkz. PostgresBaglantisi.YonetimOku).</param>
        /// <param name="kullanici">appsettings → Veritabani:UygulamaKullanicisi. Boşsa yalnızca migration'lar uygulanır.</param>
        /// <param name="sifre">appsettings → Veritabani:UygulamaSifresi.</param>
        public static int Calistir(string yonetimBaglantisi, string kullanici, string sifre)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var hata = string.IsNullOrWhiteSpace(kullanici) ? null : KullaniciKontrol(kullanici, sifre);
            if (hata != null)
            {
                Console.Error.WriteLine(hata);
                return 2;
            }

            Guncelle(yonetimBaglantisi);
            Console.WriteLine("Migration'lar uygulandı.");

            if (!string.IsNullOrWhiteSpace(kullanici))
            {
                UygulamaKullanicisiniHazirla(yonetimBaglantisi, kullanici.Trim(), sifre);
                Console.WriteLine("Uygulama rolü hazır: " + kullanici.Trim() + " (yalnızca tablo okuma/yazma).");
            }
            return 0;
        }

        /// <summary>
        /// Veritabanını son migration'a getirir ve panelin kendisi oluşturamadığı tek kayıtlık tabloları
        /// (site kimliği, Hakkımızda) boşsa varsayılan içerikle doldurur. Bağlantının tablo oluşturma yetkisi olmalıdır.
        /// </summary>
        public static void Guncelle(string yonetimBaglantisi)
        {
            using (var db = new KurumsalDBContext(yonetimBaglantisi))
            {
                db.Database.Migrate();
                BaslangicKayitlariniEkle(db);
            }
        }

        /// <summary>Yalnızca tablo boşsa ekler; panelde düzenlenmiş kayıtlara dokunmaz.</summary>
        public static void BaslangicKayitlariniEkle(KurumsalDBContext db)
        {
            if (!db.Kimlik.Any())
            {
                db.Kimlik.Add(new Kimlik
                {
                    Title = "Kurumsal",
                    Keywords = "kurumsal, web sitesi",
                    Description = "Kurumsal web sitesi. Başlık, açıklama ve logoyu yönetim panelindeki Site Kimliği sayfasından düzenleyin.",
                    Unvan = "Kurumsal",
                    SiteTemasi = SiteTemalari.VarsayilanKod
                });
            }
            if (!db.Hakkimizda.Any())
            {
                db.Hakkimizda.Add(new Hakkimizda { Aciklama = "<p>Bu metni yönetim panelindeki Hakkımızda sayfasından düzenleyin.</p>" });
            }
            db.SaveChanges();
        }

        /// <summary>Rol adı ve şifre kullanılabilir mi? Uygunsa null, değilse hata mesajı.</summary>
        public static string KullaniciKontrol(string kullanici, string sifre)
        {
            var ad = (kullanici ?? "").Trim();
            if (!KullaniciDeseni.IsMatch(ad))
            {
                return "Veritabani:UygulamaKullanicisi geçersiz: küçük harf ya da _ ile başlamalı, yalnızca küçük harf, rakam ve _ içermeli (3-63 karakter).";
            }
            if (ad == "postgres" || ad.StartsWith("pg_", StringComparison.Ordinal) || ad.EndsWith("_owner", StringComparison.Ordinal))
            {
                return "Veritabani:UygulamaKullanicisi bir yönetici ya da veritabanı sahibi rolü olamaz; amaç uygulamayı sahip yetkisiyle çalıştırmamak.";
            }
            if (string.IsNullOrEmpty(sifre))
            {
                return "Veritabani:UygulamaSifresi boş.";
            }
            if (sifre.Length < 12)
            {
                return "Veritabani:UygulamaSifresi en az 12 karakter olmalı (Neon kısa şifreleri reddeder).";
            }
            if (sifre.Length > 128)
            {
                return "Veritabani:UygulamaSifresi en fazla 128 karakter olabilir.";
            }
            return null;
        }

        /// <summary>
        /// PostgreSQL rolünü oluşturur ya da şifresini günceller ve yalnızca bu veritabanının public şemasındaki
        /// tablolarda okuma/yazma (SELECT, INSERT, UPDATE, DELETE) ve dizilerde (sequence) kullanım yetkisi verir.
        /// Rol tablo oluşturamaz, silemez, başka rol yönetemez. Sonradan eklenen tablolar için varsayılan yetkiler de ayarlanır.
        /// Tekrar çalıştırılabilir.
        /// </summary>
        /// <param name="yetkiliBaglanti">Hedef veritabanına, rol oluşturma yetkisiyle (veritabanı sahibi) bağlantı.</param>
        public static void UygulamaKullanicisiniHazirla(string yetkiliBaglanti, string kullanici, string sifre)
        {
            var hata = KullaniciKontrol(kullanici, sifre);
            if (hata != null)
            {
                throw new ArgumentException(hata);
            }

            // Ad ve şifre parametre olarak oturum ayarına yazılır; DO bloğunda format(%I, %L) ile kaçışlanarak SQL'e girer.
            const string sql = @"
SELECT set_config('kurumsal.rol', @kullanici, false), set_config('kurumsal.sifre', @sifre, false);
DO $$
DECLARE
    rol text := current_setting('kurumsal.rol');
    sifre text := current_setting('kurumsal.sifre');
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = rol) THEN
        EXECUTE format('CREATE ROLE %I LOGIN PASSWORD %L', rol, sifre);
    ELSE
        EXECUTE format('ALTER ROLE %I WITH LOGIN PASSWORD %L', rol, sifre);
    END IF;
    EXECUTE format('GRANT CONNECT ON DATABASE %I TO %I', current_database(), rol);
    EXECUTE format('GRANT USAGE ON SCHEMA public TO %I', rol);
    EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO %I', rol);
    EXECUTE format('GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO %I', rol);
    EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO %I', rol);
    EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO %I', rol);
END $$;
SELECT set_config('kurumsal.sifre', '', false);";

            using (var baglanti = new NpgsqlConnection(PostgresBaglantisi.Npgsql(yetkiliBaglanti)))
            using (var komut = new NpgsqlCommand(sql, baglanti))
            {
                komut.Parameters.AddWithValue("kullanici", kullanici.Trim());
                komut.Parameters.AddWithValue("sifre", sifre);
                baglanti.Open();
                komut.ExecuteNonQuery();
            }
        }
    }
}
