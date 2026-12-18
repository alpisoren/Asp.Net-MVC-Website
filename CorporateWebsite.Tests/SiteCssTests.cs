using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CorporateWebsite.Tests
{
    /// <summary>
    /// Site, Bootstrap ve Bootstrap Icons'un kırpılmış CSS'ini yükler (tools/css-kirp.cjs). Görünümde ya da site JS'inde
    /// kullanılan bir sınıf tam dosyada olup kırpılmış dosyada yoksa sayfada stilsiz kalır; bu test onu yakalar.
    /// </summary>
    [TestClass]
    public class SiteCssTests
    {
        private static readonly Regex Kelime = new Regex(@"[A-Za-z0-9_-]+", RegexOptions.Compiled);

        [TestMethod]
        public void Kirpilmis_Bootstrap_gorunumlerde_kullanilan_siniflari_icerir()
        {
            Karsilastir("assets/vendor/bootstrap/css/bootstrap.min.css", "assets/vendor/bootstrap/css/bootstrap.site.min.css");
        }

        [TestMethod]
        public void Kirpilmis_simge_CSSi_kullanilan_simgeleri_icerir()
        {
            Karsilastir("assets/vendor/bootstrap-icons/bootstrap-icons.css", "assets/vendor/bootstrap-icons/bootstrap-icons.site.min.css");
        }

        private static void Karsilastir(string tamYol, string kirpikYol)
        {
            var site = SiteKlasoru();
            // Yollar "/" ile yazılır ve parçalanarak birleştirilir: Linux'taki CI'da "\\" ayraç değildir
            var kok = Path.Combine(site, "wwwroot", "Content", "SiteLayout");
            var tam = File.ReadAllText(Path.Combine(new[] { kok }.Concat(tamYol.Split('/')).ToArray()));
            var kirpik = File.ReadAllText(Path.Combine(new[] { kok }.Concat(kirpikYol.Split('/')).ToArray()));

            var eksik = KullanilanKelimeler(site)
                .Where(k => SinifVar(tam, k) && !SinifVar(kirpik, k))
                .OrderBy(k => k, StringComparer.Ordinal)
                .ToList();

            Assert.AreEqual(0, eksik.Count, "Kırpılmış CSS'te olmayan sınıflar: " + string.Join(", ", eksik)
                + ". Yeniden üretin: npm install --no-save purgecss@7 ve node tools/css-kirp.cjs");
        }

        private static bool SinifVar(string css, string sinif)
        {
            // Sınıf adı rakamla başlamaz (".15" bir değerdir: opacity:.15); önündeki harf ".css" gibi dosya adlarını eler
            if (char.IsDigit(sinif[0]))
            {
                return false;
            }
            return Regex.IsMatch(css, @"(?<![\w-])\." + Regex.Escape(sinif) + @"(?![\w-])");
        }

        /// <summary>tools/css-kirp.cjs'in taradığı dosyalarla aynı küme.</summary>
        private static HashSet<string> KullanilanKelimeler(string site)
        {
            var dosyalar = new List<string>();
            dosyalar.AddRange(Directory.GetFiles(Path.Combine(site, "Views", "Home"), "*.cshtml", SearchOption.AllDirectories));
            dosyalar.AddRange(Directory.GetFiles(Path.Combine(site, "Views", "Hata"), "*.cshtml", SearchOption.AllDirectories));
            dosyalar.AddRange(Directory.GetFiles(Path.Combine(site, "Views", "Shared", "Components"), "*.cshtml", SearchOption.AllDirectories));
            dosyalar.AddRange(new[] { "_SiteLayout.cshtml", "_SeoEtiketleri.cshtml", "_BlogKarti.cshtml" }
                .Select(d => Path.Combine(site, "Views", "Shared", d)));
            dosyalar.AddRange(Directory.GetFiles(Path.Combine(site, "wwwroot", "Content", "SiteLayout", "js"), "*.js"));
            dosyalar.Add(Path.Combine(site, "wwwroot", "Content", "tema-gecis.js"));

            var kelimeler = new HashSet<string>(StringComparer.Ordinal);
            foreach (var d in dosyalar)
            {
                foreach (Match m in Kelime.Matches(File.ReadAllText(d)))
                {
                    kelimeler.Add(m.Value);
                }
            }
            return kelimeler;
        }

        private static string SiteKlasoru()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            {
                var yol = Path.Combine(d.FullName, "CorporateWebsite");
                if (File.Exists(Path.Combine(yol, "CorporateWebsite.csproj")))
                {
                    return yol;
                }
            }
            Assert.Fail("CorporateWebsite klasörü bulunamadı");
            return null;
        }
    }
}
