using Microsoft.EntityFrameworkCore;
using CorporateWebsite.Helper;
using CorporateWebsite.Models.Model;
using CorporateWebsite.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;

namespace CorporateWebsite.Tests
{
    [TestClass]
    public class SiteTemalariTests
    {
        [TestMethod]
        public void Bilinmeyen_bos_ya_da_eksik_kod_varsayilan_temayi_dondurur()
        {
            Assert.AreEqual(SiteTemalari.VarsayilanKod, SiteTemalari.Bul(null).Kod);
            Assert.AreEqual(SiteTemalari.VarsayilanKod, SiteTemalari.Bul("").Kod);
            Assert.AreEqual(SiteTemalari.VarsayilanKod, SiteTemalari.Bul("yok-boyle-tema").Kod);
            Assert.IsFalse(SiteTemalari.Gecerli("yok-boyle-tema"));
            Assert.IsFalse(SiteTemalari.Gecerli(null));
        }

        [TestMethod]
        public void Kod_buyuk_kucuk_harf_ve_bosluk_farkini_tanir()
        {
            Assert.AreEqual("petrol", SiteTemalari.Bul(" Petrol ").Kod);
            Assert.IsTrue(SiteTemalari.Gecerli("GRAFIT"));
        }

        [TestMethod]
        public void Kodlar_benzersizdir_ve_varsayilan_ilk_siradadir()
        {
            var kodlar = SiteTemalari.Hepsi.Select(t => t.Kod).ToList();
            Assert.AreEqual(kodlar.Count, kodlar.Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.AreEqual(SiteTemalari.VarsayilanKod, kodlar[0]);
        }

        [TestMethod]
        public void Her_temanin_css_dosyasinda_acik_ve_koyu_tanimi_vardir()
        {
            var css = File.ReadAllText(TemaCssYolu());
            foreach (var t in SiteTemalari.Hepsi)
            {
                StringAssert.Contains(css, "[data-site-tema=\"" + t.Kod + "\"] {", t.Kod + " açık tanımı yok");
                StringAssert.Contains(css, "[data-site-tema=\"" + t.Kod + "\"][data-theme=\"dark\"] {", t.Kod + " koyu tanımı yok");
                StringAssert.Contains(css, "--paper: " + t.AcikZemin + ";", t.Kod + " açık zemin rengi C# ile uyuşmuyor");
                StringAssert.Contains(css, "--paper: " + t.KoyuZemin + ";", t.Kod + " koyu zemin rengi C# ile uyuşmuyor");
            }
        }

        /// <summary>Test çıktı klasöründen yukarı çıkarak depo içindeki tema dosyasını bulur.</summary>
        private static string TemaCssYolu()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            {
                var yol = Path.Combine(d.FullName, "CorporateWebsite", "wwwroot", "Content", "SiteLayout", "css", "site-temalari.css");
                if (File.Exists(yol))
                {
                    return yol;
                }
            }
            Assert.Fail("site-temalari.css bulunamadı");
            return null;
        }
    }

    [TestClass]
    [TestCategory("Veritabani")]
    public class SiteTemasiServisTests
    {
        [ClassInitialize]
        public static void Baslat(TestContext _)
        {
            VeritabaniTestOrtami.Hazirla();
        }

        [TestMethod]
        public void Gecersiz_tema_kaydedilmez()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                var sonuc = new AyarServisi(db).SiteTemasiDegistir("<script>");
                Assert.IsFalse(sonuc.Basarili);
            }
        }

        [TestMethod]
        public void Secilen_tema_ilk_kimlik_kaydina_yazilir_ve_okunur()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                var kimlik = db.Kimlik.OrderBy(x => x.KimlikId).FirstOrDefault();
                if (kimlik == null)
                {
                    kimlik = new Kimlik { Title = "Test", Keywords = "test", Description = "test" };
                    db.Kimlik.Add(kimlik);
                    db.SaveChanges();
                }
                var onceki = kimlik.SiteTemasi;
                try
                {
                    var servis = new AyarServisi(db);
                    Assert.IsTrue(servis.SiteTemasiDegistir(" Bordo ").Basarili);
                    Assert.AreEqual("bordo", servis.GecerliTema().Kod);

                    using (var db2 = VeritabaniTestOrtami.YeniBaglam())
                    {
                        Assert.AreEqual("bordo", db2.Kimlik.Single(x => x.KimlikId == kimlik.KimlikId).SiteTemasi);
                    }
                }
                finally
                {
                    db.Database.ExecuteSql($"UPDATE \"Kimlik\" SET \"SiteTemasi\" = {onceki} WHERE \"KimlikId\" = {kimlik.KimlikId}");
                }
            }
        }
    }
}
