using CorporateWebsite.Migrations;
using CorporateWebsite.Models.DataContext;
using Microsoft.Data.SqlClient;
using System;
using System.Data.Entity;
using System.Data.Entity.Migrations;
using System.Text;
using System.Text.RegularExpressions;

namespace CorporateWebsite.Helper
{
    /// <summary>
    /// "dotnet CorporateWebsite.dll veritabani-guncelle" — yetkili bir bağlantıyla (ör. sa) bekleyen migration'ları
    /// uygular ve uygulamanın kullanacağı en az yetkili SQL kullanıcısını hazırlar, sonra çıkar.
    /// Böylece site, şema değiştirme ya da sunucu yönetme yetkisi olmayan bir kullanıcıyla çalışır:
    /// bir açık olsa bile yalnızca bu veritabanının verisine erişilebilir.
    /// Docker'da docker-compose.yml'deki "veritabani" servisi siteden önce bunu çalıştırır.
    /// </summary>
    public static class VeritabaniKomutu
    {
        public const string Ad = "veritabani-guncelle";

        private static readonly Regex KullaniciDeseni = new Regex("^[A-Za-z_][A-Za-z0-9_]{2,63}$", RegexOptions.Compiled);

        /// <param name="kullanici">appsettings → Veritabani:UygulamaKullanicisi. Boşsa yalnızca migration'lar uygulanır.</param>
        /// <param name="sifre">appsettings → Veritabani:UygulamaSifresi.</param>
        public static int Calistir(string kullanici, string sifre)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var hata = string.IsNullOrWhiteSpace(kullanici) ? null : KullaniciKontrol(kullanici, sifre);
            if (hata != null)
            {
                Console.Error.WriteLine(hata);
                return 2;
            }

            Guncelle();
            Console.WriteLine("Migration'lar uygulandı.");

            if (!string.IsNullOrWhiteSpace(kullanici))
            {
                UygulamaKullanicisiniHazirla(KurumsalDBContext.BaglantiMetni, kullanici.Trim(), sifre);
                Console.WriteLine("Uygulama kullanıcısı hazır: " + kullanici.Trim() + " (yalnızca okuma/yazma).");
            }
            return 0;
        }

        /// <summary>
        /// Veritabanını son migration'a getirir. Otomatik migration döneminden kalan veritabanları önce
        /// Baslangic migration'ına bağlanır (MevcutVeritabaniUyumu). Bağlantının DDL yetkisi olmalıdır.
        /// </summary>
        public static void Guncelle()
        {
            Database.SetInitializer<KurumsalDBContext>(null);
            MevcutVeritabaniUyumu.Hazirla();
            new DbMigrator(new Configuration()).Update();
        }

        /// <summary>Kullanıcı adı ve şifre kullanılabilir mi? Uygunsa null, değilse hata mesajı.</summary>
        public static string KullaniciKontrol(string kullanici, string sifre)
        {
            var ad = (kullanici ?? "").Trim();
            if (!KullaniciDeseni.IsMatch(ad))
            {
                return "Veritabani:UygulamaKullanicisi geçersiz: harf ya da _ ile başlamalı, yalnızca harf, rakam ve _ içermeli (3-64 karakter).";
            }
            if (string.Equals(ad, "sa", StringComparison.OrdinalIgnoreCase))
            {
                return "Veritabani:UygulamaKullanicisi 'sa' olamaz; amaç uygulamayı sa ile çalıştırmamak.";
            }
            if (string.IsNullOrEmpty(sifre))
            {
                return "Veritabani:UygulamaSifresi boş (Docker: .env → SQL_UYGULAMA_SIFRE).";
            }
            if (sifre.Length > 128)
            {
                return "Veritabani:UygulamaSifresi en fazla 128 karakter olabilir.";
            }
            return null;
        }

        /// <summary>
        /// SQL Server girişini (login) oluşturur ya da şifresini günceller, veritabanında kullanıcısını açar ve
        /// yalnızca db_datareader + db_datawriter rollerini verir (şema değiştiremez, sunucuyu yönetemez).
        /// Tekrar çalıştırılabilir. Yedekten geri yüklenmiş veritabanında kopmuş kullanıcıyı girişe yeniden bağlar.
        /// </summary>
        /// <param name="yetkiliBaglanti">Hedef veritabanına, giriş oluşturma yetkisiyle (ör. sa) bağlantı.</param>
        public static void UygulamaKullanicisiniHazirla(string yetkiliBaglanti, string kullanici, string sifre)
        {
            var hata = KullaniciKontrol(kullanici, sifre);
            if (hata != null)
            {
                throw new ArgumentException(hata);
            }

            // Ad ve şifre parametre olarak gider; dinamik SQL'e QUOTENAME ile kaçışlanarak girer.
            const string sql = @"
DECLARE @komut nvarchar(max);

SET @komut = CASE WHEN SUSER_ID(@kullanici) IS NULL THEN N'CREATE LOGIN ' ELSE N'ALTER LOGIN ' END
    + QUOTENAME(@kullanici) + N' WITH PASSWORD = ' + QUOTENAME(@sifre, '''');
EXEC sp_executesql @komut;

IF DATABASE_PRINCIPAL_ID(@kullanici) IS NULL
    SET @komut = N'CREATE USER ' + QUOTENAME(@kullanici) + N' FOR LOGIN ' + QUOTENAME(@kullanici);
ELSE
    SET @komut = N'ALTER USER ' + QUOTENAME(@kullanici) + N' WITH LOGIN = ' + QUOTENAME(@kullanici);
EXEC sp_executesql @komut;

SET @komut = N'ALTER ROLE db_datareader ADD MEMBER ' + QUOTENAME(@kullanici) + N'; '
           + N'ALTER ROLE db_datawriter ADD MEMBER ' + QUOTENAME(@kullanici) + N';';
EXEC sp_executesql @komut;";

            using (var baglanti = new SqlConnection(yetkiliBaglanti))
            using (var komut = new SqlCommand(sql, baglanti))
            {
                komut.Parameters.Add("@kullanici", System.Data.SqlDbType.NVarChar, 128).Value = kullanici.Trim();
                komut.Parameters.Add("@sifre", System.Data.SqlDbType.NVarChar, 128).Value = sifre;
                baglanti.Open();
                komut.ExecuteNonQuery();
            }
        }
    }
}
