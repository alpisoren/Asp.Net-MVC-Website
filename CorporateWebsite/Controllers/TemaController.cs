using Microsoft.AspNetCore.Mvc;
using CorporateWebsite.Filters;
using CorporateWebsite.Helper;
using CorporateWebsite.Models.DataContext;
using CorporateWebsite.Services;
using System.Linq;

namespace CorporateWebsite.Controllers
{
    /// <summary>Panel: ziyaretçi sitesinin hazır renk temasını seçme (Site Ayarları → Site Teması).</summary>
    [AdminAuthorize(SadeceAdmin = true)]
    public class TemaController : Controller
    {
        private readonly KurumsalDBContext db = new KurumsalDBContext();
        private AyarServisi servis;

        /// <summary>İlk kullanımda oluşturulur (Server bu noktada hazırdır; testlerde de çalışır).</summary>
        private AyarServisi Servis
        {
            get { return servis ?? (servis = new AyarServisi(db)); }
        }

        public ActionResult Index()
        {
            return View(Servis.GecerliTema());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(string kod)
        {
            var sonuc = Servis.SiteTemasiDegistir(kod);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "\"" + SiteTemalari.Bul(kod).Ad + "\" teması sitede kullanılıyor.";
                return RedirectToAction("Index");
            }
            sonuc.ModelStateAktar(ModelState);
            return View(Servis.GecerliTema());
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
