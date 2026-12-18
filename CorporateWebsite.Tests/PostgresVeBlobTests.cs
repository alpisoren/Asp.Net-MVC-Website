using CorporateWebsite.Helper;
using CorporateWebsite.Models.DataContext;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;
using System;
using System.Collections.Generic;

namespace CorporateWebsite.Tests
{
    [TestClass]
    public class PostgresBaglantisiTests
    {
        [TestMethod]
        public void Neon_adresi_Npgsql_bicimine_cevrilir()
        {
            var b = new NpgsqlConnectionStringBuilder(PostgresBaglantisi.Npgsql(
                "postgresql://neondb_owner:p%40ss%3Aw0rd@ep-ornek-123456-pooler.eu-central-1.aws.neon.tech/neondb?sslmode=require&channel_binding=require"));

            Assert.AreEqual("ep-ornek-123456-pooler.eu-central-1.aws.neon.tech", b.Host);
            Assert.AreEqual("neondb", b.Database);
            Assert.AreEqual("neondb_owner", b.Username);
            Assert.AreEqual("p@ss:w0rd", b.Password, "Yüzde kodlu şifre çözülmeli");
            Assert.AreEqual(SslMode.Require, b.SslMode);
            Assert.AreEqual(ChannelBinding.Require, b.ChannelBinding);
            Assert.AreEqual(5432, b.Port);
        }

        [TestMethod]
        public void Anahtar_deger_bicimine_dokunulmaz()
        {
            const string metin = "Host=localhost;Port=5433;Database=kurumsal;Username=postgres";
            Assert.AreEqual(metin, PostgresBaglantisi.Npgsql(metin));
            Assert.ThrowsExactly<InvalidOperationException>(() => PostgresBaglantisi.Npgsql(" "));
        }

        [TestMethod]
        public void Baglanti_onceligi_ayar_sonra_Vercel_degiskeni()
        {
            var yalnizVercel = Ayar(new Dictionary<string, string>
            {
                ["DATABASE_URL"] = "postgresql://a@havuzlu/db",
                ["DATABASE_URL_UNPOOLED"] = "postgresql://a@dogrudan/db"
            });
            Assert.AreEqual("postgresql://a@havuzlu/db", PostgresBaglantisi.Oku(yalnizVercel));
            Assert.AreEqual("postgresql://a@dogrudan/db", PostgresBaglantisi.YonetimOku(yalnizVercel), "Migration havuzdan (PgBouncer) geçmemeli");

            var ikisi = Ayar(new Dictionary<string, string>
            {
                ["ConnectionStrings:KurumsalDB"] = "Host=uygulama",
                ["DATABASE_URL"] = "postgresql://a@havuzlu/db"
            });
            Assert.AreEqual("Host=uygulama", PostgresBaglantisi.Oku(ikisi));
            Assert.AreEqual("Host=uygulama", PostgresBaglantisi.YonetimOku(ikisi), "Ayrı yönetim bağlantısı yoksa uygulamanınki");
        }

        private static IConfiguration Ayar(Dictionary<string, string> degerler)
        {
            return new ConfigurationBuilder().AddInMemoryCollection(degerler).Build();
        }
    }

    [TestClass]
    public class ResimDeposuTests
    {
        private const string SahteAnahtar = "vercel_blob_rw_AbC123xyz_SahteGizliDeger0987";

        [TestMethod]
        public void Anahtar_yoksa_disk_varsa_Blob_secilir()
        {
            Assert.IsInstanceOfType<DiskResimDeposu>(ResimDeposu.Olustur(null, "C:\\kok"));
            Assert.IsInstanceOfType<DiskResimDeposu>(ResimDeposu.Olustur("  ", "C:\\kok"));
            Assert.IsInstanceOfType<VercelBlobDeposu>(ResimDeposu.Olustur(SahteAnahtar, "C:\\kok"));
        }

        [TestMethod]
        public void Blob_magaza_kimligi_anahtardan_okunur()
        {
            var depo = new VercelBlobDeposu(SahteAnahtar);
            Assert.AreEqual("AbC123xyz", depo.MagazaId);
            Assert.AreEqual("https://abc123xyz.public.blob.vercel-storage.com/", depo.AdresOneki);
            Assert.ThrowsExactly<InvalidOperationException>(() => new VercelBlobDeposu("gecersiz-anahtar"));
        }

        [TestMethod]
        public void Blob_deposu_kendine_ait_olmayan_adresleri_silmeye_calismaz()
        {
            // Bu adresler için ağ isteği yapılmaz (yapılsaydı sahte anahtarla hata dönerdi).
            var depo = new VercelBlobDeposu(SahteAnahtar);
            depo.Sil(null);
            depo.Sil("");
            depo.Sil("/Uploads/Blog/eski.jpg");
            depo.Sil("https://baska.public.blob.vercel-storage.com/Uploads/a.jpg");
            depo.Sil("https://ornek.com/abc123xyz.public.blob.vercel-storage.com/a.jpg");
        }
    }
}
