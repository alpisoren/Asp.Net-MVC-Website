using CorporateWebsite.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;
using System.IO;

namespace CorporateWebsite.Tests
{
    [TestClass]
    public class ResimHelperTests
    {
        private string kok;

        [TestInitialize]
        public void Hazirla()
        {
            kok = GeciciKlasor.Olustur();
            Directory.CreateDirectory(Path.Combine(kok, "Uploads", "Blog"));
            ResimHelper.KokKlasor = kok;
        }

        [TestCleanup]
        public void Temizle()
        {
            Directory.Delete(kok, true);
        }

        private static byte[] Resim(int genislik, int yukseklik, SKEncodedImageFormat bicim)
        {
            using (var bmp = new SKBitmap(genislik, yukseklik))
            {
                bmp.Erase(new SKColor(30, 120, 80));
                using (var img = SKImage.FromBitmap(bmp))
                using (var veri = img.Encode(bicim, 90))
                {
                    return veri.ToArray();
                }
            }
        }

        [TestMethod]
        public void Kaydet_dosya_yoksa_hata_doner()
        {
            Assert.IsNull(ResimHelper.Kaydet(null, "Blog", 10, 10, out var hata));
            Assert.IsNotNull(hata);
        }

        [TestMethod]
        public void Kaydet_izinsiz_uzantiyi_reddeder()
        {
            foreach (var ad in new[] { "kabuk.aspx", "resim.png.config", "betik.svg", "dosya" })
            {
                Assert.IsNull(ResimHelper.Kaydet(Sahte.Dosya(ad, new byte[] { 1, 2, 3 }), "Blog", 10, 10, out var hata), ad);
                StringAssert.Contains(hata, ".jpg");
            }
        }

        [TestMethod]
        public void Kaydet_4MB_ustu_dosyayi_reddeder()
        {
            var dosya = Sahte.Dosya("buyuk.jpg", new byte[] { 1 }, 4 * 1024 * 1024 + 1);
            Assert.IsNull(ResimHelper.Kaydet(dosya, "Blog", 10, 10, out var hata));
            StringAssert.Contains(hata, "4 MB");
        }

        [TestMethod]
        public void Kaydet_resim_olmayan_icerigi_reddeder()
        {
            var dosya = Sahte.Dosya("sahte.jpg", System.Text.Encoding.UTF8.GetBytes("<% Response.Write(1) %>"));
            Assert.IsNull(ResimHelper.Kaydet(dosya, "Blog", 10, 10, out var hata));
            Assert.AreEqual("Geçerli bir resim dosyası değil.", hata);
        }

        [TestMethod]
        public void Kaydet_buyuk_resmi_oranini_koruyarak_kutuya_sigdirir()
        {
            var url = ResimHelper.Kaydet(Sahte.Dosya("kapak.jpg", Resim(1200, 900, SKEncodedImageFormat.Jpeg)), "Blog", 600, 400, out var hata);

            Assert.IsNull(hata);
            StringAssert.StartsWith(url, "/Uploads/Blog/");
            var yol = Path.Combine(kok, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            using (var kayitli = SKBitmap.Decode(yol))
            {
                Assert.AreEqual(533, kayitli.Width, "1200x900, 600x400 kutusuna sığarken yükseklik sınırlar");
                Assert.AreEqual(400, kayitli.Height);
            }
        }

        [TestMethod]
        public void Kaydet_kucuk_resmi_buyutmez_ve_png_olarak_saklar()
        {
            var url = ResimHelper.Kaydet(Sahte.Dosya("logo.png", Resim(120, 80, SKEncodedImageFormat.Png)), "Kimlik", 300, 300, out var hata);

            Assert.IsNull(hata);
            StringAssert.EndsWith(url, ".png");
            var yol = Path.Combine(kok, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            using (var kayitli = SKBitmap.Decode(yol))
            {
                Assert.AreEqual(120, kayitli.Width);
                Assert.AreEqual(80, kayitli.Height);
            }
        }

        // ---------------------------------------------------------------- EXIF yönü ve piksel sınırı

        /// <summary>Sol yarısı kırmızı, sağ yarısı mavi JPEG.</summary>
        private static byte[] IkiRenkliJpeg(int genislik, int yukseklik)
        {
            using (var bmp = new SKBitmap(genislik, yukseklik))
            using (var tuval = new SKCanvas(bmp))
            {
                tuval.Clear(SKColors.Blue);
                using (var boya = new SKPaint { Color = SKColors.Red })
                {
                    tuval.DrawRect(0, 0, genislik / 2f, yukseklik, boya);
                }
                using (var img = SKImage.FromBitmap(bmp))
                using (var veri = img.Encode(SKEncodedImageFormat.Jpeg, 95))
                {
                    return veri.ToArray();
                }
            }
        }

        /// <summary>JPEG'e yalnızca yön (0x0112) etiketi taşıyan bir EXIF (APP1) bölümü ekler — telefon fotoğrafı gibi.</summary>
        private static byte[] ExifYonuEkle(byte[] jpeg, int yon)
        {
            var exif = new byte[]
            {
                0xFF, 0xE1, 0x00, 0x22,                                        // APP1, uzunluk 34
                (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
                0x4D, 0x4D, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,                // TIFF başlığı (big-endian), IFD0 ofseti 8
                0x00, 0x01,                                                    // 1 kayıt
                0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, (byte)yon, 0x00, 0x00, // Orientation = yon
                0x00, 0x00, 0x00, 0x00                                         // sonraki IFD yok
            };
            var sonuc = new byte[jpeg.Length + exif.Length];
            System.Buffer.BlockCopy(jpeg, 0, sonuc, 0, 2); // SOI
            System.Buffer.BlockCopy(exif, 0, sonuc, 2, exif.Length);
            System.Buffer.BlockCopy(jpeg, 2, sonuc, 2 + exif.Length, jpeg.Length - 2);
            return sonuc;
        }

        private SKBitmap KaydetVeOku(byte[] veri, string ad = "foto.jpg")
        {
            var url = ResimHelper.Kaydet(Sahte.Dosya(ad, veri), "Blog", 600, 600, out var hata);
            Assert.IsNull(hata, hata);
            return SKBitmap.Decode(Path.Combine(kok, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
        }

        private static bool Kirmizi(SKColor c) => c.Red > 180 && c.Blue < 80;
        private static bool Mavi(SKColor c) => c.Blue > 180 && c.Red < 80;

        [TestMethod]
        public void Kaydet_EXIF_yonu_6_olan_telefon_fotografini_saat_yonunde_dondurur()
        {
            using (var kayitli = KaydetVeOku(ExifYonuEkle(IkiRenkliJpeg(40, 20), 6)))
            {
                Assert.AreEqual(20, kayitli.Width, "Yan kaydedilmiş fotoğraf dik olmalı");
                Assert.AreEqual(40, kayitli.Height);
                Assert.IsTrue(Kirmizi(kayitli.GetPixel(10, 5)), "Sol (kırmızı) yarı üste gelmeli");
                Assert.IsTrue(Mavi(kayitli.GetPixel(10, 35)), "Sağ (mavi) yarı alta gelmeli");
            }
        }

        [TestMethod]
        public void Kaydet_EXIF_yonu_8_olan_fotografi_saat_yonunun_tersine_dondurur()
        {
            using (var kayitli = KaydetVeOku(ExifYonuEkle(IkiRenkliJpeg(40, 20), 8)))
            {
                Assert.AreEqual(20, kayitli.Width);
                Assert.AreEqual(40, kayitli.Height);
                Assert.IsTrue(Mavi(kayitli.GetPixel(10, 5)), "Sağ (mavi) yarı üste gelmeli");
                Assert.IsTrue(Kirmizi(kayitli.GetPixel(10, 35)), "Sol (kırmızı) yarı alta gelmeli");
            }
        }

        [TestMethod]
        public void Kaydet_EXIF_yonu_3_olan_fotografi_180_derece_cevirir()
        {
            using (var kayitli = KaydetVeOku(ExifYonuEkle(IkiRenkliJpeg(40, 20), 3)))
            {
                Assert.AreEqual(40, kayitli.Width);
                Assert.AreEqual(20, kayitli.Height);
                Assert.IsTrue(Mavi(kayitli.GetPixel(5, 10)));
                Assert.IsTrue(Kirmizi(kayitli.GetPixel(35, 10)));
            }
        }

        [TestMethod]
        public void Kaydet_EXIF_yonu_olmayan_fotografa_dokunmaz()
        {
            using (var kayitli = KaydetVeOku(IkiRenkliJpeg(40, 20)))
            {
                Assert.AreEqual(40, kayitli.Width);
                Assert.IsTrue(Kirmizi(kayitli.GetPixel(5, 10)));
                Assert.IsTrue(Mavi(kayitli.GetPixel(35, 10)));
            }
        }

        [TestMethod]
        public void YonuUygula_aynalama_ve_kosegen_yonlerini_dogru_uygular()
        {
            // 2x1: sol piksel kırmızı, sağ piksel mavi.
            SKBitmap Ornek()
            {
                var b = new SKBitmap(2, 1);
                b.SetPixel(0, 0, SKColors.Red);
                b.SetPixel(1, 0, SKColors.Blue);
                return b;
            }

            using (var ayna = ResimHelper.YonuUygula(Ornek(), SKEncodedOrigin.TopRight))
            {
                Assert.AreEqual(SKColors.Blue, ayna.GetPixel(0, 0), "Yatay aynada sol-sağ yer değiştirir");
                Assert.AreEqual(SKColors.Red, ayna.GetPixel(1, 0));
            }
            using (var kosegen = ResimHelper.YonuUygula(Ornek(), SKEncodedOrigin.LeftTop))
            {
                Assert.AreEqual(1, kosegen.Width);
                Assert.AreEqual(2, kosegen.Height);
                Assert.AreEqual(SKColors.Red, kosegen.GetPixel(0, 0), "Köşegen aynada (x,y) → (y,x)");
                Assert.AreEqual(SKColors.Blue, kosegen.GetPixel(0, 1));
            }
            using (var tersKosegen = ResimHelper.YonuUygula(Ornek(), SKEncodedOrigin.RightBottom))
            {
                Assert.AreEqual(1, tersKosegen.Width);
                Assert.AreEqual(2, tersKosegen.Height);
                Assert.AreEqual(SKColors.Blue, tersKosegen.GetPixel(0, 0), "Ters köşegende sol alta, sağ üste gider");
                Assert.AreEqual(SKColors.Red, tersKosegen.GetPixel(0, 1));
            }
            var duz = Ornek();
            Assert.AreSame(duz, ResimHelper.YonuUygula(duz, SKEncodedOrigin.TopLeft), "Düz resim kopyalanmaz");
            duz.Dispose();
        }

        /// <summary>JPEG başlığındaki (SOF) en/boy değerini değiştirir: dosya küçük kalır, bildirilen çözünürlük dev olur.</summary>
        private static byte[] BildirilenBoyutuDegistir(byte[] jpeg, int genislik, int yukseklik)
        {
            var veri = (byte[])jpeg.Clone();
            var i = 2;
            while (i + 9 < veri.Length && veri[i] == 0xFF)
            {
                var isaret = veri[i + 1];
                var uzunluk = (veri[i + 2] << 8) | veri[i + 3];
                if (isaret == 0xC0 || isaret == 0xC1 || isaret == 0xC2)
                {
                    veri[i + 5] = (byte)(yukseklik >> 8);
                    veri[i + 6] = (byte)yukseklik;
                    veri[i + 7] = (byte)(genislik >> 8);
                    veri[i + 8] = (byte)genislik;
                    return veri;
                }
                i += 2 + uzunluk;
            }
            Assert.Fail("JPEG'de SOF bölümü bulunamadı");
            return null;
        }

        [TestMethod]
        public void Kaydet_cozunurlugu_cok_yuksek_resmi_bellege_acmadan_reddeder()
        {
            var bomba = BildirilenBoyutuDegistir(Resim(16, 16, SKEncodedImageFormat.Jpeg), 10000, 10000); // 100 MP
            Assert.IsTrue(bomba.Length < 4 * 1024, "Dosya küçük");

            Assert.IsNull(ResimHelper.Kaydet(Sahte.Dosya("bomba.jpg", bomba), "Blog", 600, 400, out var hata));
            StringAssert.Contains(hata, "megapiksel");
        }

        [TestMethod]
        public void Sil_Uploads_altindaki_dosyayi_siler()
        {
            var yol = Path.Combine(kok, "Uploads", "Blog", "a.jpg");
            File.WriteAllText(yol, "x");

            ResimHelper.Sil("/Uploads/Blog/a.jpg");

            Assert.IsFalse(File.Exists(yol));
        }

        [TestMethod]
        public void Sil_Uploads_disini_gosteren_yollari_silmez()
        {
            var ayar = Path.Combine(kok, "appsettings.json");
            File.WriteAllText(ayar, "x");

            ResimHelper.Sil("/Uploads/../appsettings.json");
            ResimHelper.Sil("/appsettings.json");
            ResimHelper.Sil(null);
            ResimHelper.Sil("");

            Assert.IsTrue(File.Exists(ayar));
        }
    }
}
