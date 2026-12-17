using CorporateWebsite.Helper;
using Microsoft.Data.SqlClient;
using Microsoft.VisualStudio.TestTools.UnitTesting;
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

            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("sa", "Guclu-Sifre-123"), "Amaç sa'dan kurtulmak");
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("SA", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kw]; DROP LOGIN sa;--", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("1abc", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("ab", "Guclu-Sifre-123"));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", ""));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", null));
            Assert.IsNotNull(VeritabaniKomutu.KullaniciKontrol("kurumsal_web", new string('x', 129)));
        }

        [TestMethod]
        public void UygulamaKullanicisiniHazirla_gecersiz_adla_SQL_calistirmaz()
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
                VeritabaniKomutu.UygulamaKullanicisiniHazirla("Server=yok;Connect Timeout=1", "sa", "Guclu-Sifre-123"));
        }
    }

    /// <summary>Uygulama kullanıcısının gerçekten en az yetkiyle oluştuğu, geçici veritabanında doğrulanır.</summary>
    [TestClass]
    [TestCategory("Veritabani")]
    public class VeritabaniKomutuVeritabaniTests
    {
        [ClassInitialize]
        public static void Baslat(TestContext _)
        {
            VeritabaniTestOrtami.Hazirla();
        }

        private static object Tek(SqlConnection b, string sql, string kullanici)
        {
            using (var k = new SqlCommand(sql, b))
            {
                k.Parameters.AddWithValue("@k", kullanici);
                return k.ExecuteScalar();
            }
        }

        /// <summary>Kullanıcının kimliğine bürünüp (EXECUTE AS) yetkisini sorar.</summary>
        private static int YetkiVarMi(SqlConnection b, string kullanici, string nesne, string tur, string yetki)
        {
            var sql = "EXECUTE AS LOGIN = @k; "
                      + "SELECT HAS_PERMS_BY_NAME(" + (nesne == null ? "DB_NAME()" : "N'" + nesne + "'") + ", N'" + tur + "', N'" + yetki + "'); "
                      + "REVERT;";
            return Convert.ToInt32(Tek(b, sql, kullanici));
        }

        [TestMethod]
        public void Uygulama_kullanicisi_yalnizca_okuyup_yazabilir_ve_tekrar_hazirlanabilir()
        {
            var kullanici = "test_kw_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            const string sifre = "Test'Sifre_123!x"; // tırnak: dinamik SQL'de kaçışlama da sınanır
            var baglanti = VeritabaniTestOrtami.BaglantiMetni;

            try
            {
                VeritabaniKomutu.UygulamaKullanicisiniHazirla(baglanti, kullanici, sifre);
                VeritabaniKomutu.UygulamaKullanicisiniHazirla(baglanti, kullanici, sifre + "2"); // ikinci kez: şifre güncellenir, hata yok

                using (var b = new SqlConnection(baglanti))
                {
                    b.Open();
                    Assert.IsNotNull(Tek(b, "SELECT SUSER_ID(@k)", kullanici), "Giriş (login) oluşmalı");
                    Assert.AreEqual(1, Convert.ToInt32(Tek(b, "SELECT IS_ROLEMEMBER('db_datareader', @k)", kullanici)));
                    Assert.AreEqual(1, Convert.ToInt32(Tek(b, "SELECT IS_ROLEMEMBER('db_datawriter', @k)", kullanici)));
                    Assert.AreEqual(0, Convert.ToInt32(Tek(b, "SELECT IS_ROLEMEMBER('db_owner', @k)", kullanici)));
                    Assert.AreEqual(0, Convert.ToInt32(Tek(b, "SELECT IS_ROLEMEMBER('db_ddladmin', @k)", kullanici)));
                    Assert.AreEqual(0, Convert.ToInt32(Tek(b, "SELECT IS_SRVROLEMEMBER('sysadmin', @k)", kullanici)));

                    Assert.AreEqual(1, YetkiVarMi(b, kullanici, "dbo.Admin", "OBJECT", "SELECT"));
                    Assert.AreEqual(1, YetkiVarMi(b, kullanici, "dbo.Blog", "OBJECT", "INSERT"));
                    Assert.AreEqual(1, YetkiVarMi(b, kullanici, "dbo.Blog", "OBJECT", "DELETE"));
                    Assert.AreEqual(0, YetkiVarMi(b, kullanici, null, "DATABASE", "CREATE TABLE"), "Şema değiştirememeli");
                    Assert.AreEqual(0, YetkiVarMi(b, kullanici, "dbo.Blog", "OBJECT", "ALTER"));
                    Assert.AreEqual(0, YetkiVarMi(b, kullanici, null, "DATABASE", "ALTER ANY USER"));
                }
            }
            finally
            {
                using (var b = new SqlConnection(baglanti))
                {
                    b.Open();
                    Tek(b, "IF DATABASE_PRINCIPAL_ID(@k) IS NOT NULL BEGIN DECLARE @s nvarchar(300) = N'DROP USER ' + QUOTENAME(@k); EXEC sp_executesql @s; END; "
                           + "IF SUSER_ID(@k) IS NOT NULL BEGIN DECLARE @g nvarchar(300) = N'DROP LOGIN ' + QUOTENAME(@k); EXEC sp_executesql @g; END;", kullanici);
                }
            }
        }
    }
}
