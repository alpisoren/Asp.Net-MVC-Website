using CorporateWebsite.Helper;
using CorporateWebsite.Models.DataContext;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using System;

namespace CorporateWebsite.Tests
{
    /// <summary>
    /// Veritabanı testleri için geçici PostgreSQL veritabanı (kurumsal_birim_test).
    /// İlk kullanımda sıfırdan oluşturulur ve TÜM migration'lar uygulanır; test çalıştırması bitince silinir.
    /// Sunucu <see cref="SunucuDegiskeni"/> ortam değişkeninden okunur (veritabanı oluşturma yetkili bir bağlantı;
    /// içindeki veritabanı adı yok sayılır). Geliştiricinin kendi veritabanına dokunulmaz.
    /// </summary>
    [TestClass]
    public class VeritabaniTestOrtami
    {
        public const string VeritabaniAdi = "kurumsal_birim_test";
        private static readonly object kilit = new object();
        private static bool hazir;

        /// <summary>PostgreSQL sunucu bağlantı dizesi (ör. "Host=localhost;Username=postgres;Password=...").</summary>
        public const string SunucuDegiskeni = "KURUMSAL_TEST_SUNUCU";

        private static string Sunucu
        {
            get
            {
                var sunucu = Environment.GetEnvironmentVariable(SunucuDegiskeni);
                if (string.IsNullOrWhiteSpace(sunucu))
                {
                    Assert.Inconclusive(SunucuDegiskeni + " tanımlı değil: veritabanı testleri için bir PostgreSQL sunucusu verin "
                                        + "(ör. Host=localhost;Port=5432;Username=postgres;Password=...).");
                }
                return PostgresBaglantisi.Npgsql(sunucu);
            }
        }

        public static string BaglantiMetni
        {
            get { return new NpgsqlConnectionStringBuilder(Sunucu) { Database = VeritabaniAdi }.ConnectionString; }
        }

        public static void Hazirla()
        {
            lock (kilit)
            {
                if (hazir)
                {
                    return;
                }

                Sil();
                Calistir("CREATE DATABASE " + VeritabaniAdi + " ENCODING 'UTF8' TEMPLATE template0");
                KurumsalDBContext.BaglantiMetni = BaglantiMetni;

                // Boş veritabanına bütün migration'lar uygulanır (uygulamanın veritabani-guncelle komutuyla aynı yol).
                VeritabaniKomutu.Guncelle(BaglantiMetni);
                hazir = true;
            }
        }

        public static KurumsalDBContext YeniBaglam()
        {
            Hazirla();
            return new KurumsalDBContext();
        }

        [AssemblyCleanup]
        public static void Temizle()
        {
            if (!hazir)
            {
                return;
            }
            NpgsqlConnection.ClearAllPools();
            Sil();
        }

        private static void Sil()
        {
            Calistir("DROP DATABASE IF EXISTS " + VeritabaniAdi + " WITH (FORCE)");
        }

        /// <summary>Sunucunun "postgres" bakım veritabanında komut çalıştırır.</summary>
        private static void Calistir(string sql)
        {
            var bakim = new NpgsqlConnectionStringBuilder(Sunucu) { Database = "postgres", Pooling = false };
            using (var b = new NpgsqlConnection(bakim.ConnectionString))
            {
                b.Open();
                using (var k = new NpgsqlCommand(sql, b))
                {
                    k.ExecuteNonQuery();
                }
            }
        }
    }
}
