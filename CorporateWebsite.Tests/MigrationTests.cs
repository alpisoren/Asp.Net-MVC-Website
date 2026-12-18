using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Linq;

namespace CorporateWebsite.Tests
{
    [TestClass]
    [TestCategory("Veritabani")]
    public class MigrationTests
    {
        [ClassInitialize]
        public static void Baslat(TestContext _)
        {
            VeritabaniTestOrtami.Hazirla();
        }

        [TestMethod]
        public void Tum_migrationlar_bos_veritabanina_uygulanir_ve_model_ile_uyumludur()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                CollectionAssert.AreEqual(db.Database.GetMigrations().ToList(), db.Database.GetAppliedMigrations().ToList());
                Assert.AreEqual(0, db.Database.GetPendingMigrations().Count());

                // Model, son migration'ın şemasıyla birebir aynı olmalı (aksi halde "dotnet ef migrations add" unutulmuştur).
                Assert.IsFalse(db.Database.HasPendingModelChanges(), "Model değişmiş ama migration eklenmemiş");
            }
        }

        [TestMethod]
        public void Eposta_ve_kategori_adi_buyuk_kucuk_harf_duyarsiz_karsilastirilir()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                db.Kategori.Add(new Models.Model.Kategori { KategoriAd = "Migration Testi" });
                db.SaveChanges();
                try
                {
                    Assert.IsTrue(db.Kategori.Any(x => x.KategoriAd == "MIGRATION testi"), "citext: SQL Server'daki gibi harf duyarsız");
                }
                finally
                {
                    db.Kategori.RemoveRange(db.Kategori.Where(x => x.KategoriAd == "migration testi"));
                    db.SaveChanges();
                }
            }
        }

        [TestMethod]
        public void Bos_veritabaninda_site_kimligi_ve_Hakkimizda_kaydi_olusur_tekrar_eklenmez()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Assert.IsTrue(db.Kimlik.Any(), "Panel site kimliğini oluşturamaz; migration sonrası eklenmeli");
                Assert.IsTrue(db.Hakkimizda.Any());
                var kimlikSayisi = db.Kimlik.Count();
                var hakkimizdaSayisi = db.Hakkimizda.Count();

                Helper.VeritabaniKomutu.BaslangicKayitlariniEkle(db);

                Assert.AreEqual(kimlikSayisi, db.Kimlik.Count(), "Kayıt varken yenisi eklenmemeli");
                Assert.AreEqual(hakkimizdaSayisi, db.Hakkimizda.Count());
            }
        }

        [TestMethod]
        public void Cerez_anahtarlari_tablosu_vardir()
        {
            using (var db = VeritabaniTestOrtami.YeniBaglam())
            {
                Assert.IsNotNull(db.Model.FindEntityType(typeof(Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey)));
                Assert.AreEqual(0, db.DataProtectionKeys.Count(x => x.Id < 0));
            }
        }
    }
}
