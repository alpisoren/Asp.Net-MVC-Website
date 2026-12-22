using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CorporateWebsite.Filters;
using CorporateWebsite.Helper;
using CorporateWebsite.Models.DataContext;
using CorporateWebsite.Models.Model;
using CorporateWebsite.Models.ViewModel;
using CorporateWebsite.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace CorporateWebsite.Controllers
{
    [AdminAuthorize]
    public class AdminController : Controller
    {
        private const string SifirlamaMesaji = "Bu e-posta adresi kayıtlıysa şifre sıfırlama bağlantısı gönderildi. Bağlantı 1 saat geçerlidir.";
        private const string GecersizBaglanti = "Bağlantı geçersiz ya da süresi dolmuş. Lütfen yeniden şifre sıfırlama isteyin.";

        private readonly KurumsalDBContext db = new KurumsalDBContext();
        private readonly YoneticiServisi servis;

        public AdminController()
        {
            servis = new YoneticiServisi(db);
        }

        private int AktifAdminId
        {
            get { return YoneticiOturumu.Aktif(HttpContext)?.Id ?? 0; }
        }

        [Route("yonetimpaneli")]
        public ActionResult Index()
        {
            ViewBag.BlogSay = db.Blog.Count();
            ViewBag.KategoriSay = db.Kategori.Count();
            ViewBag.HizmetSay = db.Hizmet.Count();
            ViewBag.YorumSay = db.Yorum.Count();
            ViewBag.BekleyenYorumlar = db.Yorum.AsNoTracking().Include(y => y.Blog)
                .Where(y => !y.Onayli).OrderByDescending(y => y.YorumId).Take(5).ToList();
            return View(db.Kategori.AsNoTracking().ToList());
        }

        // ---------------------------------------------------------------- Giriş / çıkış

        [AllowAnonymous]
        [Route("yonetimpaneli/giris")]
        public ActionResult Login(string returnUrl = null)
        {
            // Zaten giriş yapılmışsa panele geç
            if (YoneticiOturumu.KimlikId(User) != null)
            {
                return RedirectToAction("Index", "Admin");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(string eposta, string sifre, bool beniHatirla = false, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            Admin admin;
            switch (servis.GirisYap(eposta, sifre, HttpContext.Connection.RemoteIpAddress?.ToString(), out admin))
            {
                case GirisDurumu.Basarili:
                    // Şifreli, HttpOnly oturum çerezi; uygulama yeniden başlasa da geçerli kalır.
                    await YoneticiOturumu.GirisYap(HttpContext, admin.AdminId, admin.Eposta, admin.Sifre, beniHatirla);
                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && !returnUrl.StartsWith("//") && !returnUrl.StartsWith("/\\"))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Admin");

                case GirisDurumu.GeciciOlarakEngellendi:
                    ViewBag.Uyari = "Çok fazla hatalı giriş denemesi. Lütfen " + (int)YoneticiServisi.GirisEngelSuresi.TotalMinutes + " dakika sonra tekrar deneyin.";
                    return View();

                default:
                    ViewBag.Uyari = "Kullanıcı adı ya da şifre yanlış";
                    return View();
            }
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Logout()
        {
            await YoneticiOturumu.CikisYap(HttpContext);
            return RedirectToAction("Login", "Admin");
        }

        // ---------------------------------------------------------------- Şifre sıfırlama

        [AllowAnonymous]
        public ActionResult ResetPassword()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(string eposta)
        {
            // Bağlantı isteğin Host başlığından değil, ayarlardaki kalıcı site adresinden (Site:SiteAdresi) üretilir:
            // sahte Host başlığıyla token'ın saldırganın alan adına gönderilmesi (host header poisoning) önlenir.
            var izinVerildi = servis.SifirlamaBaslat(eposta, HttpContext.Connection.RemoteIpAddress?.ToString(),
                token => SeoAdres.Mutlak(Request, Url.Action("YeniSifre", "Admin", new { token = token })));

            // Sınır hesabın varlığından bağımsız sayılır; bu mesaj da hesabın var olup olmadığını belli etmez.
            ViewBag.Uyari = izinVerildi
                ? SifirlamaMesaji
                : "Kısa sürede çok fazla istek yapıldı. Lütfen " + (int)YoneticiServisi.SifirlamaPenceresi.TotalMinutes + " dakika sonra tekrar deneyin.";
            return View();
        }

        [AllowAnonymous]
        public ActionResult YeniSifre(string token)
        {
            if (servis.TokenIleBul(token) == null)
            {
                ViewBag.Hata = GecersizBaglanti;
            }
            ViewBag.Token = token;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult YeniSifre(string token, string sifre, string sifreTekrar)
        {
            ViewBag.Token = token;
            if (servis.TokenIleBul(token) == null)
            {
                ViewBag.Hata = GecersizBaglanti;
                return View();
            }

            var sonuc = servis.SifreyiYenile(token, sifre, sifreTekrar);
            if (!sonuc.Basarili)
            {
                ViewBag.Uyari = sonuc.Hatalar.First().Value;
                return View();
            }

            ViewBag.Basarili = "Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
            return View();
        }

        // ---------------------------------------------------------------- Yönetici yönetimi

        [AdminAuthorize(SadeceAdmin = true)]
        public ActionResult Adminler()
        {
            return View(servis.Listele());
        }

        [AdminAuthorize(SadeceAdmin = true)]
        public ActionResult Create()
        {
            ViewBag.YetkiListesi = Yetkiler.SecimListesi(Yetkiler.Editor);
            return View(new YoneticiFormModeli { Yetki = Yetkiler.Editor });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AdminAuthorize(SadeceAdmin = true)]
        public ActionResult Create(YoneticiFormModeli model)
        {
            if (string.IsNullOrEmpty(model.Sifre))
            {
                ModelState.AddModelError("Sifre", "Şifre zorunludur.");
            }
            if (ModelState.IsValid)
            {
                var sonuc = servis.Olustur(model);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = "Yönetici eklendi: " + model.Eposta;
                    return RedirectToAction("Adminler");
                }
                sonuc.ModelStateAktar(ModelState);
            }

            model.Sifre = null;
            ViewBag.YetkiListesi = Yetkiler.SecimListesi(model.Yetki);
            return View(model);
        }

        [AdminAuthorize(SadeceAdmin = true)]
        public ActionResult Edit(int id)
        {
            var model = servis.FormModeliGetir(id);
            if (model == null)
            {
                return NotFound();
            }
            ViewBag.YetkiListesi = Yetkiler.SecimListesi(model.Yetki);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AdminAuthorize(SadeceAdmin = true)]
        public async Task<ActionResult> Edit(int id, YoneticiFormModeli model)
        {
            if (ModelState.IsValid)
            {
                var sonuc = servis.Guncelle(id, model, AktifAdminId);
                if (sonuc == null)
                {
                    return NotFound();
                }
                if (sonuc.Basarili)
                {
                    if (id == AktifAdminId && !string.IsNullOrEmpty(model.Sifre))
                    {
                        // Kendi şifresini değiştiren yöneticinin diğer oturumları düşer; bu oturum yeni damgayla sürer.
                        await OturumuYenile(id);
                    }
                    TempData["Basari"] = "Yönetici güncellendi: " + model.Eposta;
                    return RedirectToAction("Adminler");
                }
                sonuc.ModelStateAktar(ModelState);
            }

            model.AdminId = id;
            model.Sifre = null;
            ViewBag.YetkiListesi = Yetkiler.SecimListesi(model.Yetki);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [AdminAuthorize(SadeceAdmin = true)]
        public ActionResult Delete(int id)
        {
            var sonuc = servis.Sil(id, AktifAdminId);
            if (!sonuc.Basarili)
            {
                TempData["Uyari"] = sonuc.Hatalar.First().Value;
            }
            else
            {
                TempData["Basari"] = "Yönetici silindi.";
            }
            return RedirectToAction("Adminler");
        }

        /// <summary>Oturum çerezini güncel şifre damgasıyla yeniden yazar; "beni hatırla" tercihi korunur.</summary>
        private async Task OturumuYenile(int adminId)
        {
            var mevcut = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var admin = db.Admin.AsNoTracking().SingleOrDefault(x => x.AdminId == adminId);
            if (admin != null)
            {
                await YoneticiOturumu.GirisYap(HttpContext, admin.AdminId, admin.Eposta, admin.Sifre, mevcut.Properties?.IsPersistent == true);
            }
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
