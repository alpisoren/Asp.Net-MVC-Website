using Microsoft.Extensions.Hosting;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace CorporateWebsite.Helper
{
    /// <summary>Arka planda gönderilecek e-posta (bkz. <see cref="MailKuyrugu"/>).</summary>
    public sealed class MailIsi
    {
        public string Alici { get; set; }
        public string Konu { get; set; }
        public string Govde { get; set; }
        public bool Html { get; set; }
        public string YanitAdresi { get; set; }
    }

    /// <summary>
    /// İstek yanıtını SMTP'yi beklemeden döndürmek için e-posta kuyruğu. Kuyruk sınırlıdır: dolarsa yeni iş
    /// reddedilir (bellek sınırsız büyümez). Uygulama kapanırken gönderilmemiş işler kaybolur; bu yüzden yalnızca
    /// yeniden istenebilen e-postalar (ör. şifre sıfırlama) için kullanılır. Gönderimi <see cref="MailGonderici"/> yapar.
    /// </summary>
    public static class MailKuyrugu
    {
        public const int Kapasite = 100;

        private static readonly Channel<MailIsi> Kanal = Channel.CreateBounded<MailIsi>(
            new BoundedChannelOptions(Kapasite) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

        /// <summary>İşi kuyruğa ekler; kuyruk doluysa false (beklemez).</summary>
        public static bool Ekle(MailIsi mail)
        {
            return mail != null && Kanal.Writer.TryWrite(mail);
        }

        public static ChannelReader<MailIsi> Okuyucu
        {
            get { return Kanal.Reader; }
        }
    }

    /// <summary>Kuyruktaki e-postaları sırayla gönderir (Program.cs → AddHostedService). Hatalar günlüğe yazılır.</summary>
    public sealed class MailGonderici : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken iptal)
        {
            await Task.Yield(); // uygulamanın açılışını bekletme
            try
            {
                await foreach (var mail in MailKuyrugu.Okuyucu.ReadAllAsync(iptal))
                {
                    try
                    {
                        MailHelper.Gonder(mail.Alici, mail.Konu, mail.Govde, mail.Html, mail.YanitAdresi);
                    }
                    catch (Exception ex)
                    {
                        Trace.TraceError("E-posta gönderilemedi (" + mail.Konu + "): " + ex);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Uygulama kapanıyor.
            }
        }
    }
}
