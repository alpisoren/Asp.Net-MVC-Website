using System;
using System.Collections.Generic;
using System.Linq;

namespace CorporateWebsite.Helper
{
    /// <summary>Panelden seçilebilen hazır site teması.</summary>
    public sealed class SiteTemasi
    {
        public SiteTemasi(string kod, string ad, string aciklama, string acikZemin, string koyuZemin)
        {
            Kod = kod;
            Ad = ad;
            Aciklama = aciklama;
            AcikZemin = acikZemin;
            KoyuZemin = koyuZemin;
        }

        /// <summary>Veritabanında saklanan ve &lt;html data-site-tema&gt; özelliğine yazılan değer.</summary>
        public string Kod { get; }
        public string Ad { get; }
        public string Aciklama { get; }

        /// <summary>Tarayıcı çubuğu rengi (meta theme-color): açık ve koyu modda sayfa zemini.</summary>
        public string AcikZemin { get; }
        public string KoyuZemin { get; }
    }

    /// <summary>
    /// Hazır site temaları. Renkler Content/SiteLayout/css/site-temalari.css dosyasındadır;
    /// her tema açık ve koyu mod için ayrı tanımlıdır ve metinlerde 4.5:1, sınırlarda 3:1 kontrastı sağlar.
    /// Yeni tema eklerken ikisini birlikte güncelleyin (SiteTemalariTests ikisinin uyumunu denetler).
    /// </summary>
    public static class SiteTemalari
    {
        public const string VarsayilanKod = "murekkep";

        public static readonly IReadOnlyList<SiteTemasi> Hepsi = new[]
        {
            new SiteTemasi(VarsayilanKod, "Mürekkep ve fosfor", "Lacivert mürekkep, fosforlu sarı vurgu.", "#F4F5F7", "#10132B"),
            new SiteTemasi("grafit", "Grafit ve turuncu", "Nötr gri tonlar, canlı turuncu vurgu.", "#F3F4F4", "#131516"),
            new SiteTemasi("cam", "Çam ve nane", "Koyu çam yeşili, açık nane vurgu.", "#F2F5F3", "#0C1A17"),
            new SiteTemasi("petrol", "Petrol ve mercan", "Petrol mavisi, mercan vurgu.", "#F2F5F6", "#0A1A21"),
            new SiteTemasi("bordo", "Bordo ve kum", "Koyu bordo, kum sarısı vurgu.", "#F6F4F3", "#1A0D11")
        };

        public static SiteTemasi Varsayilan => Hepsi[0];

        /// <summary>Kod tanınmıyorsa (boş, eski ya da elle değiştirilmiş) varsayılan tema döner.</summary>
        public static SiteTemasi Bul(string kod)
        {
            return Hepsi.FirstOrDefault(t => string.Equals(t.Kod, kod?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? Varsayilan;
        }

        public static bool Gecerli(string kod)
        {
            return Hepsi.Any(t => string.Equals(t.Kod, kod?.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
