using CorporateWebsite.Helper;
using CorporateWebsite.Models.Model;
using CorporateWebsite.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;
using System.Threading.Tasks;

namespace CorporateWebsite.Tests
{
    /// <summary>
    /// Tek kayıtlık tablolar (site kimliği, Hakkımızda): Vercel'de aynı anda açılan kopyalar çift kayıt eklememeli,
    /// eklenmiş kopyalar temizlenmeli ve site, panelin yazdığı kaydı okumalı. Testler tabloları kendileri hazırlar,
    /// bitince tek varsayılan kayda döndürür.
    /// </summary>
    [TestClass]
    [TestCategory("Veritabani")]
    public class BaslangicKayitlariTests
    {
        [ClassInitialize]
        public static void Baslat(TestContext _)
        {
            VeritabaniTestOrtami.Hazirla();
        }

        [TestCleanup]
        public void Temizle()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Bosalt(db);
                VeritabaniKomutu.BaslangicKayitlariniEkle(db);
            }
        }

        private static void Bosalt(Models.DataContext.KurumsalDBContext db)
        {
            db.Database.ExecuteSqlRaw("DELETE FROM \"Kimlik\"; DELETE FROM \"Hakkimizda\";");
        }

        [TestMethod]
        public void Ayni_anda_baslayan_kopyalar_tek_kayit_ekler()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Bosalt(db);
            }

            Parallel.For(0, 8, _ =>
            {
                using (var db = VeritabaniTestOrtami.YeniBaglam())
                {
                    VeritabaniKomutu.BaslangicKayitlariniEkle(db);
                }
            });

            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Assert.AreEqual(1, db.Kimlik.Count(), "Kilit olmadan her kopya kendi kaydını ekliyordu");
                Assert.AreEqual(1, db.Hakkimizda.Count());
            }
        }

        [TestMethod]
        public void Varsayilan_kopyalar_silinir_secili_tema_korunur()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Bosalt(db);
                VeritabaniKomutu.BaslangicKayitlariniEkle(db);
                // Eski sürümdeki yarışın sonucunu taklit et: ikinci, aynı içerikli kayıtlar.
                var ilk = db.Kimlik.AsNoTracking().Single();
                db.Kimlik.Add(new Kimlik { Title = ilk.Title, Keywords = ilk.Keywords, Description = ilk.Description, Unvan = ilk.Unvan });
                db.Hakkimizda.Add(new Hakkimizda { Aciklama = db.Hakkimizda.AsNoTracking().Single().Aciklama });
                db.SaveChanges();
                Assert.IsTrue(new AyarServisi(db).SiteTemasiDegistir("bordo").Basarili);
            }

            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                VeritabaniKomutu.BaslangicKayitlariniEkle(db);
                Assert.AreEqual(1, db.Kimlik.Count());
                Assert.AreEqual(1, db.Hakkimizda.Count());
                Assert.AreEqual("bordo", db.Kimlik.Single().SiteTemasi, "Panelde seçilen tema kaybolmamalı");
            }
        }

        [TestMethod]
        public void Duzenlenmis_kayit_kalir_varsayilan_kopya_silinir()
        {
            int duzenlenmisId;
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Bosalt(db);
                VeritabaniKomutu.BaslangicKayitlariniEkle(db);
                var ilk = db.Kimlik.AsNoTracking().Single();
                db.Kimlik.Add(new Kimlik { Title = ilk.Title, Keywords = ilk.Keywords, Description = ilk.Description, Unvan = ilk.Unvan });
                db.SaveChanges();
                // Kullanıcı panelde ikinci kaydı düzenlemiş.
                var ikinci = db.Kimlik.OrderBy(x => x.KimlikId).Skip(1).First();
                ikinci.Title = "Gerçek Şirket";
                db.SaveChanges();
                duzenlenmisId = ikinci.KimlikId;
            }

            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                VeritabaniKomutu.BaslangicKayitlariniEkle(db);
                var kalan = db.Kimlik.Single();
                Assert.AreEqual(duzenlenmisId, kalan.KimlikId);
                Assert.AreEqual("Gerçek Şirket", kalan.Title);
            }
        }

        [TestMethod]
        public void Birden_fazla_kayit_varken_site_panelin_yazdigi_temayi_okur()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Bosalt(db);
                db.Kimlik.Add(new Kimlik { Title = "Bir", Keywords = "a", Description = "a" });
                db.Kimlik.Add(new Kimlik { Title = "İki", Keywords = "b", Description = "b" });
                db.SaveChanges();

                var servis = new AyarServisi(db);
                Assert.IsTrue(servis.SiteTemasiDegistir("petrol").Basarili);
                // PostgreSQL güncellenen satırı sona taşır: sırasız okuma eski kaydı döndürüyordu.
                Assert.AreEqual("petrol", servis.GecerliTema().Kod);
                Assert.AreEqual("petrol", db.Kimlik.AsNoTracking().OrderBy(x => x.KimlikId).First().SiteTemasi);
            }
        }
    }
}
