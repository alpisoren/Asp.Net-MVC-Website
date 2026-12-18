using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;

namespace CorporateWebsite.Models.DataContext
{
    /// <summary>
    /// Tasarım zamanı (dotnet ef migrations add / list) için bağlam fabrikası.
    /// Uygulama çalışırken kullanılmaz; bağlantıyı ortam değişkeninden (ConnectionStrings__KurumsalDB, DATABASE_URL)
    /// ya da çalışma klasöründeki appsettings.json / appsettings.Development.json'dan okur.
    /// </summary>
    public class KurumsalDBContextFabrikasi : IDesignTimeDbContextFactory<KurumsalDBContext>
    {
        public KurumsalDBContext CreateDbContext(string[] args)
        {
            return new KurumsalDBContext(KurumsalDBContext.BaglantiMetni ?? TasarimBaglantisi());
        }

        /// <summary>Uygulama dışında (EF aracı) bağlantı dizesi: ortam değişkeni ya da appsettings(.Development).json.</summary>
        public static string TasarimBaglantisi()
        {
            var ayarlar = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();
            var baglanti = PostgresBaglantisi.Oku(ayarlar);
            if (string.IsNullOrWhiteSpace(baglanti))
            {
                throw new InvalidOperationException("Tasarım zamanı bağlantısı bulunamadı: CorporateWebsite klasöründe çalıştırın ya da ConnectionStrings__KurumsalDB / DATABASE_URL ortam değişkenini verin.");
            }
            return baglanti;
        }
    }
}
