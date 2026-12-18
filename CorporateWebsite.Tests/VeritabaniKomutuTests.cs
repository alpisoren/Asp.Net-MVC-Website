using CorporateWebsite.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using System;

namespace CorporateWebsite.Tests
{
    [TestClass]
    public class VeritabaniKomutuTests
    {
        [TestMethod]
        public void KullaniciKontrol_gecersiz_ad_ve_sifreleri_reddeder()
        {
            Assert.IsNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", "Guclu-Sifre-123"));

            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("postgres", "Guclu-Sifre-123"), "Amaç yönetici rolünden kurtulmak");
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("neondb_owner", "Guclu-Sifre-123"), "Veritabanı sahibi olamaz");
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("pg_monitor", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kw\"; DROP ROLE x;--", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("Kurumsal", "Guclu-Sifre-123"), "Büyük harf: PostgreSQL'de tırnak gerektirir");
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("1abc", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("ab", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", ""));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", null));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", "kisa"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", new string('x', 129)));
        }

        [TestMethod]
        public void UygulamaKullanicisiniHazirla_gecersiz_adla_SQL_calistirmaz()
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
                VeritabaniKomutu.UygulamaKullanicisiniHazirla("Host=yok;Timeout=1", "postgres", "Guclu-Sifre-123"));
        }
    }

    /// <summary>Uygulama rolünün gerçekten en az yetkiyle oluştuğu, geçici veritabanında doğrulanır.</summary>
    [TestClass]
    [TestCategory("Veritabani")]
    public class VeritabaniKomutuVeritabaniTests
    {
        [ClassInitialize]
        public static void Baslat(TestContext _)
        {
            VeritabaniTestOrtami.Hazirla();
        }

        private static object Tek(NpgsqlConnection b, string sql, string rol)
        {
            using (var k = new NpgsqlCommand(sql, b))
            {
                k.Parameters.AddWithValue("r", rol);
                return k.ExecuteScalar();
            }
        }

        private static bool TabloYetkisi(NpgsqlConnection b, string rol, string tablo, string yetki)
        {
            return (bool)Tek(b, "SELECT has_table_privilege(@r, 'public.\"" + tablo + "\"', '" + yetki + "')", rol);
        }

        [TestMethod]
        public void Uygulama_rolu_yalnizca_okuyup_yazabilir_ve_tekrar_hazirlanabilir()
        {
            var rol = "test_kw_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            const string sifre = "Test'Sifre_123!x"; // tırnak: dinamik SQL'de kaçışlama da sınanır
            var baglanti = VeritabaniTestOrtami.BaglantiMetni;

            try
            {
                VeritabaniKomutu.UygulamaKullanicisiniHazirla(baglanti, rol, sifre);
                VeritabaniKomutu.UygulamaKullanicisiniHazirla(baglanti, rol, sifre + "2"); // ikinci kez: şifre güncellenir, hata yok

                using (var b = new NpgsqlConnection(baglanti))
                {
                    b.Open();
                    Assert.AreEqual(1L, Tek(b, "SELECT count(*) FROM pg_roles WHERE rolname = @r AND rolcanlogin AND NOT rolsuper AND NOT rolcreaterole AND NOT rolcreatedb", rol));

                    Assert.IsTrue(TabloYetkisi(b, rol, "Admin", "SELECT"));
                    Assert.IsTrue(TabloYetkisi(b, rol, "Blog", "INSERT"));
                    Assert.IsTrue(TabloYetkisi(b, rol, "Blog", "DELETE"));
                    Assert.IsTrue(TabloYetkisi(b, rol, "DataProtectionKeys", "INSERT"), "Çerez anahtarlarını yazabilmeli");
                    Assert.IsTrue((bool)Tek(b, "SELECT has_sequence_privilege(@r, 'public.\"Blog_BlogId_seq\"', 'USAGE')", rol), "Yeni kayıt kimliği alabilmeli");
                    Assert.IsFalse(TabloYetkisi(b, rol, "Blog", "TRUNCATE"));
                    Assert.IsFalse((bool)Tek(b, "SELECT has_schema_privilege(@r, 'public', 'CREATE')", rol), "Şema değiştirememeli");
                    Assert.IsFalse((bool)Tek(b, "SELECT pg_has_role(@r, (SELECT tableowner FROM pg_tables WHERE tablename = 'Blog'), 'MEMBER')", rol),
                        "Tablo sahibinin yetkilerini devralmamalı (ALTER/DROP)");
                }

                // Yeni şifreyle gerçekten bağlanıp yazabilmeli.
                var uygulama = new NpgsqlConnectionStringBuilder(baglanti) { Username = rol, Password = sifre + "2", Pooling = false };
                using (var b = new NpgsqlConnection(uygulama.ConnectionString))
                {
                    b.Open();
                    using (var k = new NpgsqlCommand("INSERT INTO \"Kategori\" (\"KategoriAd\") VALUES ('rol testi') RETURNING \"KategoriId\"", b))
                    {
                        var id = Convert.ToInt32(k.ExecuteScalar());
                        using (var s = new NpgsqlCommand("DELETE FROM \"Kategori\" WHERE \"KategoriId\" = " + id, b))
                        {
                            Assert.AreEqual(1, s.ExecuteNonQuery());
                        }
                    }
                    using (var k = new NpgsqlCommand("CREATE TABLE yetkisiz (x int)", b))
                    {
                        Assert.ThrowsExactly<PostgresException>(() => k.ExecuteNonQuery(), "Tablo oluşturamamalı");
                    }
                }
            }
            finally
            {
                using (var b = new NpgsqlConnection(baglanti))
                {
                    b.Open();
                    // Rolün yetkileri ve varsayılan yetkileri bırakılmadan rol silinemez.
                    using (var k = new NpgsqlCommand("DROP OWNED BY \"" + rol + "\"; DROP ROLE IF EXISTS \"" + rol + "\";", b))
                    {
                        k.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
