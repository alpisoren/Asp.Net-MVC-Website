using CorporateWebsite.Models.Model;
using CorporateWebsite.Models.ViewModel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace CorporateWebsite.Tests
{
    [TestClass]
    public class DogrulamaMetniTests
    {
        /// <summary>İletisi yazılmamış [Required], formda İngilizce varsayılanı gösterir ("The ... field is required.").</summary>
        [TestMethod]
        public void Panel_formlarindaki_zorunlu_alanlarin_Turkce_iletisi_var()
        {
            var formlar = new[]
            {
                typeof(Kategori), typeof(Yorum), typeof(Hakkimizda), typeof(Kimlik), typeof(Iletisim), typeof(Slider),
                typeof(BlogFormModeli), typeof(HizmetFormModeli), typeof(YoneticiFormModeli)
            };

            var eksik = formlar
                .SelectMany(t => t.GetProperties())
                .Where(p => p.GetCustomAttribute<RequiredAttribute>() is RequiredAttribute r && string.IsNullOrEmpty(r.ErrorMessage))
                .Select(p => p.DeclaringType.Name + "." + p.Name)
                .ToList();

            Assert.AreEqual(0, eksik.Count, "İletisi olmayan zorunlu alanlar: " + string.Join(", ", eksik));
        }
    }
}
