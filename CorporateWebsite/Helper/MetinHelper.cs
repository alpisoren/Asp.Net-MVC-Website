using System.Text.RegularExpressions;

namespace CorporateWebsite.Helper
{
    public static class MetinHelper
    {
        private static readonly Regex EtiketDesen = new Regex("<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex BaslikDesen = new Regex(@"<h([1-6])\b[^>]*>.*?</h\1\s*>", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex BoslukDesen = new Regex(@"\s+", RegexOptions.Compiled);

        /// <summary>
        /// HTML içerikten etiketleri atıp düz metin özeti üretir. Sonuç view'da
        /// normal @ ile (encode edilerek) yazılmalıdır; Html.Raw gerekmez.
        /// Ara başlıklar özete girmez: düz metinde sonraki cümleye yapışıp anlamsız okunurlar.
        /// </summary>
        public static string Ozet(string html, int uzunluk = 200)
        {
            if (string.IsNullOrEmpty(html))
            {
                return "";
            }
            var metin = DuzMetin(BaslikDesen.Replace(html, " "));
            if (metin.Length == 0)
            {
                metin = DuzMetin(html); // içerik yalnızca başlıktan oluşuyorsa boş özet yerine başlığı göster
            }
            if (metin.Length <= uzunluk)
            {
                return metin;
            }
            var kesim = metin.LastIndexOf(' ', uzunluk);
            return metin.Substring(0, kesim > uzunluk / 2 ? kesim : uzunluk) + "…";
        }

        private static string DuzMetin(string html)
        {
            var metin = System.Net.WebUtility.HtmlDecode(EtiketDesen.Replace(html, " "));
            return BoslukDesen.Replace(metin, " ").Trim();
        }

        /// <summary>Baştaki/sondaki boşlukları atar; boş ya da yalnızca boşluksa null döner.</summary>
        public static string Kirp(string metin)
        {
            if (metin == null)
            {
                return null;
            }
            metin = metin.Trim();
            return metin.Length == 0 ? null : metin;
        }
    }
}
