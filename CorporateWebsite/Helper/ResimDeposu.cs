using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CorporateWebsite.Helper
{
    /// <summary>Yüklenen (işlenmiş) resmin saklandığı yer: yerel disk ya da Vercel Blob.</summary>
    public interface IResimDeposu
    {
        /// <summary>Dosyayı yazar, sitede kullanılacak adresi döner.</summary>
        string Yaz(string klasor, string dosyaAdi, byte[] veri, string icerikTuru);

        /// <summary>Bu deponun verdiği bir adresi siler; başka adresleri (ör. dış bağlantı) yok sayar.</summary>
        void Sil(string url);
    }

    public static class ResimDeposu
    {
        /// <summary>Blob anahtarı verilmişse Vercel Blob, yoksa wwwroot/Uploads (geliştirme, Docker).</summary>
        public static IResimDeposu Olustur(string blobAnahtari, string kokKlasor)
        {
            return string.IsNullOrWhiteSpace(blobAnahtari)
                ? new DiskResimDeposu(kokKlasor)
                : new VercelBlobDeposu(blobAnahtari.Trim());
        }
    }

    /// <summary>wwwroot/Uploads/{klasor}/ altına yazar; adres "/Uploads/..." olur.</summary>
    public sealed class DiskResimDeposu : IResimDeposu
    {
        public const string YuklemeKoku = "/Uploads/";
        private readonly string kok;

        public DiskResimDeposu(string kokKlasor)
        {
            kok = kokKlasor ?? throw new InvalidOperationException("Resim deposu için wwwroot klasörü ayarlanmamış.");
        }

        public string Yaz(string klasor, string dosyaAdi, byte[] veri, string icerikTuru)
        {
            var hedefKlasor = Path.Combine(kok, "Uploads", klasor);
            Directory.CreateDirectory(hedefKlasor); // ilk yüklemede klasör yoksa oluştur
            File.WriteAllBytes(Path.Combine(hedefKlasor, dosyaAdi), veri);
            return YuklemeKoku + klasor + "/" + dosyaAdi;
        }

        /// <summary>Sadece /Uploads/ altındaki dosyaları siler; boş ya da dışarıyı gösteren yolları yok sayar.</summary>
        public void Sil(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(YuklemeKoku, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            var yuklemeKlasoru = Path.GetFullPath(Path.Combine(kok, "Uploads")) + Path.DirectorySeparatorChar;
            var tamYol = Path.GetFullPath(Path.Combine(kok, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            if (tamYol.StartsWith(yuklemeKlasoru, StringComparison.OrdinalIgnoreCase) && File.Exists(tamYol))
            {
                File.Delete(tamYol);
            }
        }
    }

    /// <summary>
    /// Vercel Blob (herkese açık mağaza). Vercel'de sunucu diski kalıcı değildir; resimler buraya yazılır ve
    /// https://&lt;mağaza&gt;.public.blob.vercel-storage.com/... adresinden doğrudan sunulur.
    /// Resmî .NET SDK'sı yok: @vercel/blob paketinin kullandığı HTTP uçları çağrılır (API sürümü 13).
    /// </summary>
    public sealed class VercelBlobDeposu : IResimDeposu
    {
        private const string ApiAdresi = "https://vercel.com/api/blob";
        private const string ApiSurumu = "13";
        private static readonly HttpClient Istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        private static readonly Regex AnahtarDeseni = new Regex("^vercel_blob_rw_([A-Za-z0-9]+)_[A-Za-z0-9]+$", RegexOptions.Compiled);

        private readonly string anahtar;

        /// <summary>Mağaza kimliği (anahtarın içinden okunur: vercel_blob_rw_&lt;mağaza&gt;_&lt;gizli&gt;).</summary>
        public string MagazaId { get; }

        /// <summary>Bu mağazanın herkese açık adres öneki; yalnızca buradaki adresler silinir.</summary>
        public string AdresOneki => "https://" + MagazaId.ToLowerInvariant() + ".public.blob.vercel-storage.com/";

        public VercelBlobDeposu(string blobAnahtari)
        {
            var eslesme = AnahtarDeseni.Match(blobAnahtari ?? "");
            if (!eslesme.Success)
            {
                throw new InvalidOperationException("BLOB_READ_WRITE_TOKEN beklenen biçimde değil (vercel_blob_rw_...).");
            }
            anahtar = blobAnahtari;
            MagazaId = eslesme.Groups[1].Value;
        }

        public string Yaz(string klasor, string dosyaAdi, byte[] veri, string icerikTuru)
        {
            var yol = "Uploads/" + klasor + "/" + dosyaAdi;
            using var istek = Istek(HttpMethod.Put, ApiAdresi + "/?pathname=" + Uri.EscapeDataString(yol));
            istek.Headers.Add("x-vercel-blob-access", "public");
            istek.Headers.Add("x-content-type", icerikTuru);
            istek.Headers.Add("x-add-random-suffix", "0"); // dosya adı zaten GUID
            istek.Headers.Add("x-cache-control-max-age", "31536000"); // içerik değişmez (her yüklemede yeni ad)
            istek.Content = new ByteArrayContent(veri);

            using var yanit = Gonder(istek, "yükleme");
            using var json = JsonDocument.Parse(yanit.Content.ReadAsStream());
            var url = json.RootElement.TryGetProperty("url", out var u) ? u.GetString() : null;
            if (string.IsNullOrEmpty(url) || !url.StartsWith("https://", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Vercel Blob yanıtında adres yok.");
            }
            return url;
        }

        public void Sil(string url)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(AdresOneki, StringComparison.OrdinalIgnoreCase))
            {
                return; // eski /Uploads/ yolları ya da dış adresler bu depoya ait değil
            }
            using var istek = Istek(HttpMethod.Post, ApiAdresi + "/delete");
            istek.Content = new StringContent(JsonSerializer.Serialize(new { urls = new[] { url } }), Encoding.UTF8, "application/json");
            using var yanit = Gonder(istek, "silme");
        }

        private HttpRequestMessage Istek(HttpMethod yontem, string adres)
        {
            var istek = new HttpRequestMessage(yontem, adres);
            istek.Headers.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
            istek.Headers.Add("x-api-version", ApiSurumu);
            istek.Headers.Add("x-vercel-blob-store-id", MagazaId);
            return istek;
        }

        private static HttpResponseMessage Gonder(HttpRequestMessage istek, string islem)
        {
            // Resim yükleme eşzamanlı akışta (ResimHelper.Kaydet) çalışır; HttpClient.Send eşzamanlı gönderir.
            var yanit = Istemci.Send(istek);
            if (!yanit.IsSuccessStatusCode)
            {
                var durum = (int)yanit.StatusCode;
                yanit.Dispose();
                throw new InvalidOperationException("Vercel Blob " + islem + " isteği başarısız: HTTP " + durum + ".");
            }
            return yanit;
        }
    }
}
