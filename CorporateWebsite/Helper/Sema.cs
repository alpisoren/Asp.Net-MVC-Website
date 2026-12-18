using CorporateWebsite.Models.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;

namespace CorporateWebsite.Helper
{
    /// <summary>schema.org nesneleri (JSON-LD). Google'ın zengin sonuçlar için okuduğu alanlar doldurulur.</summary>
    public static class Sema
    {
        /// <summary>Panelde logo yoksa kurum logosu: 180×180 site simgesi (Google logo için en az 112×112 ister).</summary>
        public const string VarsayilanLogo = "/Content/SiteLayout/assets/img/apple-touch-icon.png";

        /// <summary>Kendi görseli olmayan sayfaların paylaşım ve şema görseli (1200×630).</summary>
        public const string VarsayilanGorsel = "/Content/SiteLayout/assets/img/paylasim-varsayilan.jpg";

        private static string Logo(HttpRequest istek, Kimlik kimlik)
        {
            return SeoAdres.Mutlak(istek, string.IsNullOrEmpty(kimlik?.LogoUrl) ? VarsayilanLogo : kimlik.LogoUrl);
        }

        private static Dictionary<string, object> Yeni(string tur)
        {
            return new Dictionary<string, object> { { "@context", "https://schema.org" }, { "@type", tur } };
        }

        private static void Ekle(Dictionary<string, object> d, string anahtar, object deger)
        {
            var metin = deger as string;
            if (deger == null || (metin != null && metin.Trim().Length == 0))
            {
                return;
            }
            d[anahtar] = deger;
        }

        /// <summary>ISO 8601, saat dilimi farkıyla (ör. 2026-11-06T10:27:41+03:00).</summary>
        public static string Tarih(DateTime t)
        {
            var fark = TimeZoneInfo.Local.GetUtcOffset(t);
            return t.ToString("yyyy-MM-dd'T'HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture)
                + (fark < TimeSpan.Zero ? "-" : "+") + fark.ToString("hh\\:mm");
        }

        public static Dictionary<string, object> Kurum(HttpRequest istek, Kimlik kimlik, Iletisim iletisim)
        {
            var d = Yeni("Organization");
            d["@id"] = SeoAdres.Kok(istek) + "/#kurum";
            Ekle(d, "name", kimlik?.Unvan ?? kimlik?.Title);
            d["url"] = SeoAdres.Kok(istek) + "/";
            Ekle(d, "description", kimlik?.Description);
            d["logo"] = Logo(istek, kimlik);
            if (iletisim != null)
            {
                Ekle(d, "email", iletisim.Eposta);
                Ekle(d, "telephone", iletisim.Telefon);
                if (!string.IsNullOrWhiteSpace(iletisim.Adres))
                {
                    d["address"] = new Dictionary<string, object>
                    {
                        { "@type", "PostalAddress" }, { "streetAddress", iletisim.Adres }, { "addressCountry", "TR" }
                    };
                }
                var profiller = new List<string>();
                if (!string.IsNullOrWhiteSpace(iletisim.Facebook)) profiller.Add("https://www.facebook.com/" + iletisim.Facebook.Trim());
                if (!string.IsNullOrWhiteSpace(iletisim.Twitter)) profiller.Add("https://x.com/" + iletisim.Twitter.Trim());
                if (!string.IsNullOrWhiteSpace(iletisim.Instagram)) profiller.Add("https://www.instagram.com/" + iletisim.Instagram.Trim());
                if (profiller.Count > 0)
                {
                    d["sameAs"] = profiller;
                }
            }
            return d;
        }

        /// <summary>Site ve site içi arama kutusu (Google "sitelinks searchbox").</summary>
        public static Dictionary<string, object> WebSitesi(HttpRequest istek, string ad)
        {
            var kok = SeoAdres.Kok(istek);
            var d = Yeni("WebSite");
            d["@id"] = kok + "/#site";
            Ekle(d, "name", ad);
            d["url"] = kok + "/";
            d["inLanguage"] = "tr-TR";
            d["publisher"] = new Dictionary<string, object> { { "@id", kok + "/#kurum" } };
            d["potentialAction"] = new Dictionary<string, object>
            {
                { "@type", "SearchAction" },
                { "target", new Dictionary<string, object> { { "@type", "EntryPoint" }, { "urlTemplate", kok + "/BlogPost?q={search_term_string}" } } },
                { "query-input", "required name=search_term_string" }
            };
            return d;
        }

        public static Dictionary<string, object> BlogYazisi(HttpRequest istek, Blog blog, string canonical, string aciklama, Kimlik kimlik)
        {
            var kok = SeoAdres.Kok(istek);
            var d = Yeni("BlogPosting");
            d["mainEntityOfPage"] = new Dictionary<string, object> { { "@type", "WebPage" }, { "@id", canonical } };
            d["headline"] = blog.Baslik.Length > 110 ? blog.Baslik.Substring(0, 110) : blog.Baslik;
            Ekle(d, "description", aciklama);
            d["datePublished"] = Tarih(blog.YayinTarihi);
            d["dateModified"] = Tarih(blog.GuncellemeTarihi ?? blog.YayinTarihi);
            d["inLanguage"] = "tr-TR";
            d["url"] = canonical;
            d["image"] = new[] { SeoAdres.Mutlak(istek, string.IsNullOrEmpty(blog.ResimURL) ? VarsayilanGorsel : blog.ResimURL) };
            d["author"] = string.IsNullOrWhiteSpace(blog.Yazar)
                ? (object)new Dictionary<string, object> { { "@type", "Organization" }, { "@id", kok + "/#kurum" }, { "name", kimlik?.Unvan ?? kimlik?.Title }, { "url", kok + "/" } }
                : new Dictionary<string, object> { { "@type", "Person" }, { "name", blog.Yazar } };
            var yayinci = new Dictionary<string, object> { { "@type", "Organization" }, { "@id", kok + "/#kurum" }, { "name", kimlik?.Unvan ?? kimlik?.Title } };
            yayinci["logo"] = new Dictionary<string, object> { { "@type", "ImageObject" }, { "url", Logo(istek, kimlik) } };
            d["publisher"] = yayinci;
            if (blog.Kategori != null)
            {
                d["articleSection"] = blog.Kategori.KategoriAd;
            }
            var etiketler = EtiketHelper.Ayir(blog.Etiketler);
            if (etiketler.Count > 0)
            {
                d["keywords"] = string.Join(", ", etiketler);
            }
            return d;
        }

        /// <summary>Sayfanın kendisi (AboutPage, ContactPage ...): siteye ve kuruma @id ile bağlanır.</summary>
        public static Dictionary<string, object> Sayfa(HttpRequest istek, string tur, string yol, string ad, string aciklama)
        {
            var kok = SeoAdres.Kok(istek);
            var adres = SeoAdres.Mutlak(istek, yol);
            var d = Yeni(tur);
            d["@id"] = adres + "#sayfa";
            d["url"] = adres;
            Ekle(d, "name", ad);
            Ekle(d, "description", aciklama);
            d["inLanguage"] = "tr-TR";
            d["isPartOf"] = new Dictionary<string, object> { { "@id", kok + "/#site" } };
            d["about"] = new Dictionary<string, object> { { "@id", kok + "/#kurum" } };
            return d;
        }

        /// <summary>Hizmet listesi: her hizmet, sağlayıcısı kurum olan bir Service öğesi.</summary>
        public static Dictionary<string, object> Hizmetler(HttpRequest istek, IEnumerable<Hizmet> hizmetler)
        {
            var kok = SeoAdres.Kok(istek);
            var d = Yeni("ItemList");
            Ekle(d, "name", "Hizmetlerimiz");
            d["url"] = SeoAdres.Mutlak(istek, "/Hizmetlerimiz");
            d["itemListElement"] = hizmetler.Select((h, i) => new Dictionary<string, object>
            {
                { "@type", "ListItem" }, { "position", i + 1 }, { "item", HizmetOgesi(istek, kok, h, new Dictionary<string, object> { { "@type", "Service" } }) }
            }).ToList();
            return d;
        }

        /// <summary>Tek hizmetin detay sayfası: sağlayıcısı kurum olan Service.</summary>
        public static Dictionary<string, object> Hizmet(HttpRequest istek, Hizmet hizmet)
        {
            return HizmetOgesi(istek, SeoAdres.Kok(istek), hizmet, Yeni("Service"));
        }

        private static Dictionary<string, object> HizmetOgesi(HttpRequest istek, string kok, Hizmet h, Dictionary<string, object> d)
        {
            var adres = SeoAdres.Mutlak(istek, SeoHelper.HizmetUrl(h.Baslik, h.HizmetId));
            d["@id"] = adres + "#hizmet";
            Ekle(d, "name", h.Baslik);
            d["url"] = adres;
            Ekle(d, "description", MetinHelper.Ozet(h.Aciklama, 300));
            if (!string.IsNullOrEmpty(h.ResimUrl))
            {
                d["image"] = SeoAdres.Mutlak(istek, h.ResimUrl);
            }
            d["provider"] = new Dictionary<string, object> { { "@id", kok + "/#kurum" } };
            return d;
        }

        /// <summary>Konum (breadcrumb) listesi: (ad, site içi yol) çiftleri; son öğenin yolu boş olabilir.</summary>
        public static Dictionary<string, object> Kirinti(HttpRequest istek, IEnumerable<Tuple<string, string>> ogeler, string sonAdres)
        {
            var d = Yeni("BreadcrumbList");
            var liste = ogeler.ToList();
            d["itemListElement"] = liste.Select((o, i) =>
            {
                var oge = new Dictionary<string, object> { { "@type", "ListItem" }, { "position", i + 1 }, { "name", o.Item1 } };
                var adres = string.IsNullOrEmpty(o.Item2) ? sonAdres : SeoAdres.Mutlak(istek, o.Item2);
                if (adres != null)
                {
                    oge["item"] = adres;
                }
                return oge;
            }).ToList();
            return d;
        }
    }
}
