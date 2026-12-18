using Microsoft.AspNetCore.Http;
using SkiaSharp;
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;

namespace CorporateWebsite.Helper
{
    /// <summary>
    /// Resim yükleme: doğrular, kutuya sığdırır (en-boy oranı korunur, küçükler büyütülmez) ve
    /// <see cref="Depo"/>'ya GUID adla kaydeder (wwwroot/Uploads ya da Vercel Blob). Görsel işleme SkiaSharp (MIT) ile yapılır.
    /// </summary>
    public static class ResimHelper
    {
        private const int MaksimumBoyut = 4 * 1024 * 1024; // 4 MB
        private const int JpegKalitesi = 88;
        /// <summary>Çözülecek en büyük resim (40 MP ≈ 160 MB bellek). Dosya 4 MB olsa da piksel sayısı çok büyük olabilir.</summary>
        public const long MaksimumPiksel = 40_000_000;
        private const string GecersizResim = "Geçerli bir resim dosyası değil.";
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png" };

        private static IResimDeposu depo;

        /// <summary>wwwroot klasörünün tam yolu (Program.cs açılışta ayarlar; testler geçici klasör verir).</summary>
        public static string KokKlasor { get; set; }

        /// <summary>Resimlerin yazıldığı yer. Ayarlanmamışsa <see cref="KokKlasor"/> altındaki Uploads klasörü.</summary>
        public static IResimDeposu Depo
        {
            get { return depo ?? new DiskResimDeposu(KokKlasor); }
            set { depo = value; }
        }

        /// <summary>Başarılıysa resmin adresini (/Uploads/... ya da Blob adresi), değilse null döner ve hata mesajını doldurur.</summary>
        public static string Kaydet(IFormFile dosya, string klasor, int genislik, int yukseklik, out string hata)
        {
            hata = null;

            if (dosya == null || dosya.Length == 0)
            {
                hata = "Dosya seçilmedi.";
                return null;
            }

            if (dosya.Length > MaksimumBoyut)
            {
                hata = "Resim en fazla 4 MB olabilir.";
                return null;
            }

            var uzanti = (Path.GetExtension(dosya.FileName) ?? "").ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
            {
                hata = "Sadece .jpg, .jpeg ve .png dosyaları yüklenebilir.";
                return null;
            }

            SKBitmap kaynak;
            using (var akis = dosya.OpenReadStream())
            {
                kaynak = Coz(akis, out hata);
            }
            if (kaynak == null)
            {
                return null;
            }

            using (kaynak)
            {
                var oran = Math.Min(1.0, Math.Min((double)genislik / kaynak.Width, (double)yukseklik / kaynak.Height));
                var yeniGenislik = Math.Max(1, (int)Math.Round(kaynak.Width * oran));
                var yeniYukseklik = Math.Max(1, (int)Math.Round(kaynak.Height * oran));

                var dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;
                var bicim = uzanti == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
                byte[] bayt;
                using (var hedef = oran < 1.0
                           ? kaynak.Resize(new SKImageInfo(yeniGenislik, yeniYukseklik), new SKSamplingOptions(SKCubicResampler.Mitchell))
                           : null)
                using (var resim = SKImage.FromBitmap(hedef ?? kaynak))
                using (var veri = resim.Encode(bicim, JpegKalitesi))
                {
                    bayt = veri.ToArray();
                }

                try
                {
                    return Depo.Yaz(klasor, dosyaAdi, bayt, bicim == SKEncodedImageFormat.Png ? "image/png" : "image/jpeg");
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException
                                           || ex is System.Threading.Tasks.TaskCanceledException || ex is IOException)
                {
                    Trace.TraceError("Resim kaydedilemedi: " + ex);
                    hata = "Resim kaydedilemedi, lütfen tekrar deneyin.";
                    return null;
                }
            }
        }

        /// <summary>
        /// Resmi çözer ve EXIF yönünü piksellere uygular: telefon fotoğrafları çoğu zaman yan kaydedilip yönü EXIF'te
        /// taşır; yeniden kodlamada EXIF silindiği için düzeltilmezse resim sitede yan görünür.
        /// Çözünürlüğü çok yüksek dosyalar (küçük boyutlu ama dev piksel sayılı) belleğe açılmadan reddedilir.
        /// </summary>
        private static SKBitmap Coz(Stream akis, out string hata)
        {
            hata = null;
            using (var codec = SKCodec.Create(akis)) // içerik gerçekten resim değilse null
            {
                if (codec == null)
                {
                    hata = GecersizResim;
                    return null;
                }
                if ((long)codec.Info.Width * codec.Info.Height > MaksimumPiksel)
                {
                    hata = "Resmin çözünürlüğü çok yüksek (en fazla " + MaksimumPiksel / 1_000_000 + " megapiksel).";
                    return null;
                }
                var bitmap = SKBitmap.Decode(codec);
                if (bitmap == null)
                {
                    hata = GecersizResim;
                    return null;
                }
                return YonuUygula(bitmap, codec.EncodedOrigin);
            }
        }

        /// <summary>EXIF yönüne (1-8) göre döndürür/aynalar. Düzeltme gerekmiyorsa aynı nesneyi, gerekiyorsa yenisini döner (eskisini kapatır).</summary>
        public static SKBitmap YonuUygula(SKBitmap kaynak, SKEncodedOrigin yon)
        {
            float en = kaynak.Width, boy = kaynak.Height;
            SKMatrix donusum;
            bool yanYatik = false; // 90°/270° dönüşlerde en ve boy yer değiştirir
            switch (yon)
            {
                case SKEncodedOrigin.TopRight: donusum = Matris(-1, 0, en, 0, 1, 0); break;                          // yatay ayna
                case SKEncodedOrigin.BottomRight: donusum = Matris(-1, 0, en, 0, -1, boy); break;                    // 180°
                case SKEncodedOrigin.BottomLeft: donusum = Matris(1, 0, 0, 0, -1, boy); break;                       // dikey ayna
                case SKEncodedOrigin.LeftTop: donusum = Matris(0, 1, 0, 1, 0, 0); yanYatik = true; break;            // köşegen ayna
                case SKEncodedOrigin.RightTop: donusum = Matris(0, -1, boy, 1, 0, 0); yanYatik = true; break;        // 90° saat yönü
                case SKEncodedOrigin.RightBottom: donusum = Matris(0, -1, boy, -1, 0, en); yanYatik = true; break;   // ters köşegen ayna
                case SKEncodedOrigin.LeftBottom: donusum = Matris(0, 1, 0, -1, 0, en); yanYatik = true; break;       // 90° saat yönünün tersi
                default: return kaynak;                                                                               // TopLeft: zaten düz
            }

            var hedef = new SKBitmap(new SKImageInfo(yanYatik ? kaynak.Height : kaynak.Width, yanYatik ? kaynak.Width : kaynak.Height));
            using (var tuval = new SKCanvas(hedef))
            {
                tuval.SetMatrix(donusum);
                tuval.DrawBitmap(kaynak, 0, 0);
            }
            kaynak.Dispose();
            return hedef;
        }

        /// <summary>x' = scaleX·x + skewX·y + transX ; y' = skewY·x + scaleY·y + transY</summary>
        private static SKMatrix Matris(float scaleX, float skewX, float transX, float skewY, float scaleY, float transY)
        {
            return new SKMatrix(scaleX, skewX, transX, skewY, scaleY, transY, 0, 0, 1);
        }

        /// <summary>
        /// Resmi depodan siler (yalnızca deponun verdiği adresler; boş ya da dışarıyı gösteren yollar yok sayılır).
        /// Silinemezse kayıt işlemi bozulmaz: hata günlüğe yazılır, dosya artık kullanılmayan bir kalıntı olarak kalır.
        /// </summary>
        public static void Sil(string url)
        {
            try
            {
                Depo.Sil(url);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException
                                       || ex is System.Threading.Tasks.TaskCanceledException || ex is IOException)
            {
                Trace.TraceError("Resim silinemedi (" + url + "): " + ex);
            }
        }
    }
}
