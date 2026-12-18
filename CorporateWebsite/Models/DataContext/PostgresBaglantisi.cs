using Microsoft.Extensions.Configuration;
using Npgsql;
using System;

namespace CorporateWebsite.Models.DataContext
{
    /// <summary>
    /// PostgreSQL bağlantı dizesinin okunması ve Npgsql biçimine çevrilmesi.
    /// Neon ve Vercel'in Neon entegrasyonu adresi URL olarak verir
    /// (postgresql://kullanici:sifre@sunucu/veritabani?sslmode=require); Npgsql ise "Host=...;Username=..." bekler.
    /// </summary>
    public static class PostgresBaglantisi
    {
        /// <summary>
        /// Uygulamanın bağlantısı, öncelik sırasıyla: ConnectionStrings:KurumsalDB, DATABASE_URL (Vercel + Neon, havuzlu).
        /// </summary>
        public static string Oku(IConfiguration ayarlar)
        {
            return Ilk(ayarlar.GetConnectionString("KurumsalDB"), ayarlar["DATABASE_URL"]);
        }

        /// <summary>
        /// Migration bağlantısı: tablo oluşturma yetkisi gerekir ve PgBouncer havuzundan geçmemeli.
        /// Öncelik: ConnectionStrings:KurumsalDBYonetim, DATABASE_URL_UNPOOLED (Neon doğrudan bağlantı), sonra uygulamanınki.
        /// </summary>
        public static string YonetimOku(IConfiguration ayarlar)
        {
            return Ilk(ayarlar.GetConnectionString("KurumsalDBYonetim"), ayarlar["DATABASE_URL_UNPOOLED"], Oku(ayarlar));
        }

        /// <summary>URL biçimindeki adresi Npgsql bağlantı dizesine çevirir; zaten "Anahtar=Değer" ise dokunmaz.</summary>
        public static string Npgsql(string baglanti)
        {
            if (string.IsNullOrWhiteSpace(baglanti))
            {
                throw new InvalidOperationException("PostgreSQL bağlantı dizesi boş.");
            }
            baglanti = baglanti.Trim();
            if (!baglanti.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                && !baglanti.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            {
                return baglanti;
            }

            var uri = new Uri(baglanti);
            var b = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
            };
            if (uri.Port > 0)
            {
                b.Port = uri.Port;
            }
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                var parcalar = uri.UserInfo.Split(':', 2);
                b.Username = Uri.UnescapeDataString(parcalar[0]);
                if (parcalar.Length > 1)
                {
                    b.Password = Uri.UnescapeDataString(parcalar[1]);
                }
            }

            // Sorgu parametreleri: sslmode (require), channel_binding vb. Npgsql'in tanıdıkları aktarılır.
            foreach (var parca in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = parca.Split('=', 2);
                var anahtar = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
                var deger = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : "";
                switch (anahtar)
                {
                    case "sslmode":
                        b.SslMode = Enum.Parse<SslMode>(deger.Replace("-", ""), ignoreCase: true);
                        break;
                    case "channel_binding":
                        b.ChannelBinding = Enum.Parse<ChannelBinding>(deger, ignoreCase: true);
                        break;
                    // Diğerleri (ör. options=endpoint%3D...) Npgsql'de karşılığı olmadığı için yok sayılır.
                }
            }
            return b.ConnectionString;
        }

        private static string Ilk(params string[] adaylar)
        {
            foreach (var a in adaylar)
            {
                if (!string.IsNullOrWhiteSpace(a))
                {
                    return a;
                }
            }
            return null;
        }
    }
}
