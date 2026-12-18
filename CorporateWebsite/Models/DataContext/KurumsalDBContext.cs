using CorporateWebsite.Models.Model;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;

namespace CorporateWebsite.Models.DataContext
{
    /// <summary>
    /// EF Core bağlamı (PostgreSQL / Neon, Npgsql sağlayıcısı).
    /// Bağlantı dizesi açılışta <see cref="BaglantiMetni"/>'ne yazılır (bkz. <see cref="PostgresBaglantisi"/>).
    /// Denetleyiciler bağlamı doğrudan "new" ile oluşturur; seçenekler bu yüzden burada kurulur.
    /// </summary>
    public class KurumsalDBContext : DbContext, IDataProtectionKeyContext
    {
        /// <summary>Uygulama genelindeki bağlantı dizesi (Program.cs ya da testler ayarlar).</summary>
        public static string BaglantiMetni { get; set; }

        public KurumsalDBContext()
            : this(BaglantiMetni ?? KurumsalDBContextFabrikasi.TasarimBaglantisi())
        {
        }

        public KurumsalDBContext(string baglantiMetni)
            : base(Secenekler(baglantiMetni))
        {
        }

        private static DbContextOptions<KurumsalDBContext> Secenekler(string baglantiMetni)
        {
            return new DbContextOptionsBuilder<KurumsalDBContext>()
                .UseNpgsql(PostgresBaglantisi.Npgsql(baglantiMetni), o => o.EnableRetryOnFailure(3))
                .Options;
        }

        public DbSet<Admin> Admin { get; set; }
        public DbSet<Blog> Blog { get; set; }
        public DbSet<Hakkimizda> Hakkimizda { get; set; }
        public DbSet<Hizmet> Hizmet { get; set; }
        public DbSet<Iletisim> Iletisim { get; set; }
        public DbSet<Kategori> Kategori { get; set; }
        public DbSet<Kimlik> Kimlik { get; set; }
        public DbSet<Slider> Slider { get; set; }
        public DbSet<Yorum> Yorum { get; set; }

        /// <summary>Çerez ve form (CSRF) şifreleme anahtarları: sunucu diski kalıcı olmadığından (Vercel) veritabanında.</summary>
        public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }

        protected override void OnModelCreating(ModelBuilder model)
        {
            // E-posta ve kategori adı karşılaştırmaları büyük/küçük harf duyarsız (SQL Server'daki davranış):
            // citext tipi "==" karşılaştırmasını ve benzersiz dizini harf farkını yok sayarak yapar.
            model.HasPostgresExtension("citext");
            model.Entity<Admin>().Property(x => x.Eposta).HasColumnType("citext");
            model.Entity<Admin>().HasIndex(x => x.Eposta).IsUnique();
            model.Entity<Kategori>().Property(x => x.KategoriAd).HasColumnType("citext");

            // Kategorisi silinen yazı kategorisiz kalır; yorumlar yazıyla birlikte silinir.
            model.Entity<Blog>().HasOne(x => x.Kategori).WithMany(x => x.Blogs)
                .HasForeignKey(x => x.KategoriId).OnDelete(DeleteBehavior.SetNull);
            model.Entity<Yorum>().HasOne(x => x.Blog).WithMany(x => x.Yorumlar)
                .HasForeignKey(x => x.BlogId).OnDelete(DeleteBehavior.Cascade);

            // Tarihler SQL Server'daki datetime gibi saat dilimsiz tutulur: yayın tarihleri yerel saatle (DateTime.Now),
            // giriş kilidi ve şifre sıfırlama süresi UTC ile yazılıyor; her alan kendi içinde tutarlı.
            // Npgsql saat dilimsiz sütuna Kind=Utc değer yazmayı reddeder; değer olduğu gibi (Unspecified) yazılır.
            var saatDilimsiz = new ValueConverter<DateTime, DateTime>(
                v => DateTime.SpecifyKind(v, DateTimeKind.Unspecified), v => v);
            foreach (var tur in model.Model.GetEntityTypes())
            {
                foreach (var ozellik in tur.GetProperties())
                {
                    if (ozellik.ClrType == typeof(DateTime) || ozellik.ClrType == typeof(DateTime?))
                    {
                        ozellik.SetColumnType("timestamp without time zone");
                        ozellik.SetValueConverter(saatDilimsiz);
                    }
                }
            }
        }
    }
}
