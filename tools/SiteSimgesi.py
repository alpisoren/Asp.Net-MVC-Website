"""
Site simgelerini (favicon) tek harften üretir: koyu zemin üzerine renkli harf.

Üretilen dosyalar (CorporateWebsite/wwwroot/Content/SiteLayout/assets/img/):
    favicon.png           32×32   tarayıcı sekmesi
    favicon-48.png        48×48   Google arama sonuçları (48'in katı ister)
    favicon-96.png        96×96   yüksek çözünürlüklü ekranlar
    apple-touch-icon.png  180×180 iPhone ana ekranı (köşeleri iOS yuvarlar, burada kare)

Varsayılanlar temadan gelir (bkz. design-system/kurumsal-web/MASTER.md): mürekkep laciverti zemin,
fosforlu sarı harf, başlık yazı tipi Bricolage Grotesque.

Gereksinim: Python 3 ve Pillow (pip install pillow).

Örnek:
    python tools/SiteSimgesi.py
    python tools/SiteSimgesi.py --harf A --zemin "#0B3D2E" --renk "#FFFFFF"

Simgeler _SiteLayout.cshtml'de asp-append-version ile bağlıdır; dosya değişince ziyaretçiler eski simgeyi önbellekten görmez.
"""
import argparse
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

KOK = Path(__file__).resolve().parent.parent
SITE = KOK / "CorporateWebsite" / "wwwroot" / "Content" / "SiteLayout"
VARSAYILAN_CIKTI = SITE / "assets" / "img"
VARSAYILAN_FONT = SITE / "fonts" / "bricolage-grotesque-bold.woff2"
YEDEK_FONT = Path("C:/Windows/Fonts/segoeuib.ttf")

# (dosya adı, kenar uzunluğu, köşeler yuvarlatılsın mı)
SIMGELER = [
    ("favicon.png", 32, True),
    ("favicon-48.png", 48, True),
    ("favicon-96.png", 96, True),
    ("apple-touch-icon.png", 180, False),
]

ORNEKLEME = 8  # büyük çizip küçültmek kenarları yumuşatır


def renk(hex_kod):
    hex_kod = hex_kod.lstrip("#")
    return tuple(int(hex_kod[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def font_sec(yol):
    for aday in (yol, YEDEK_FONT):
        try:
            ImageFont.truetype(str(aday), 10)
            return str(aday)
        except OSError:
            continue
    raise SystemExit("Yazı tipi açılamadı: " + str(yol) + " (--font ile .ttf/.otf/.woff2 verin)")


def simge(boyut, yuvarlak, harf, zemin, yazi_rengi, font):
    b = boyut * ORNEKLEME
    img = Image.new("RGBA", (b, b), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    if yuvarlak:
        d.rounded_rectangle([0, 0, b - 1, b - 1], radius=int(b * 0.22), fill=zemin)
    else:
        d.rectangle([0, 0, b, b], fill=zemin)
    f = ImageFont.truetype(font, int(b * 0.72))
    x0, y0, x1, y1 = d.textbbox((0, 0), harf, font=f)
    d.text(((b - (x1 - x0)) / 2 - x0, (b - (y1 - y0)) / 2 - y0), harf, font=f, fill=yazi_rengi)
    return img.resize((boyut, boyut), Image.LANCZOS)


def main():
    p = argparse.ArgumentParser(description="Site simgelerini (favicon) üretir.")
    p.add_argument("--harf", default="K", help="simgedeki harf (varsayılan: K)")
    p.add_argument("--zemin", default="#171A3A", help="zemin rengi (varsayılan: tema --ink)")
    p.add_argument("--renk", default="#FFD43B", help="harf rengi (varsayılan: tema --signal)")
    p.add_argument("--font", default=str(VARSAYILAN_FONT), help="yazı tipi dosyası")
    p.add_argument("--cikti", default=str(VARSAYILAN_CIKTI), help="çıktı klasörü")
    a = p.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")  # Windows konsolunda "×" ve Türkçe harfler bozulmasın

    font = font_sec(Path(a.font))
    cikti = Path(a.cikti)
    cikti.mkdir(parents=True, exist_ok=True)
    for ad, boyut, yuvarlak in SIMGELER:
        simge(boyut, yuvarlak, a.harf, renk(a.zemin), renk(a.renk), font).save(cikti / ad, optimize=True)
        print(f"{ad:22} {boyut}×{boyut}")
    print("Yazı tipi:", font)


if __name__ == "__main__":
    main()
