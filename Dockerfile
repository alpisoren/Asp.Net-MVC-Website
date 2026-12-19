# Kurumsal Web — .NET 10 (Linux). Hem docker-compose.yml (kendi sunucunuz) hem Vercel (Container runtime) bu imajı kullanır.
# Derleme: docker build -t kurumsal-web .

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS derleme
WORKDIR /kaynak

# Yalnızca linux-x64 için yayınlanır: diğer platformların yerel kütüphaneleri (SkiaSharp vb.) imaja girmez.
# ARM sunucu (ör. Ampere) için: docker build --build-arg RID=linux-arm64 .
ARG RID=linux-x64

# Önce yalnızca proje dosyası: paket geri yükleme katmanı kod değişmedikçe önbellekten gelir.
COPY CorporateWebsite/CorporateWebsite.csproj CorporateWebsite/
RUN dotnet restore CorporateWebsite/CorporateWebsite.csproj -r $RID

COPY CorporateWebsite/ CorporateWebsite/
RUN dotnet publish CorporateWebsite/CorporateWebsite.csproj -c Release -o /yayin --no-restore \
    -r $RID --self-contained false /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS calisma
WORKDIR /uygulama

# Türkçe tarih/sayı biçimleri için ICU (resmî imajda var); saat dilimi İstanbul.
# PORT: uygulama bu porta bağlanır (Program.cs). Vercel'de proje ortam değişkeni PORT=8080 olmalı:
# imaj root olmayan "app" kullanıcısıyla çalışır ve 1024 altındaki portları (Vercel varsayılanı 80) açamaz.
ENV TZ=Europe/Istanbul \
    PORT=8080 \
    ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

COPY --from=derleme /yayin .

# docker-compose'da volume: yüklenen resimler (Vercel'de Blob'a gider) ve günlükler. Oturum anahtarları veritabanında.
RUN mkdir -p /uygulama/wwwroot/Uploads /uygulama/App_Data \
    && chown -R app:app /uygulama/wwwroot/Uploads /uygulama/App_Data
USER app

EXPOSE 8080
ENTRYPOINT ["dotnet", "CorporateWebsite.dll"]
