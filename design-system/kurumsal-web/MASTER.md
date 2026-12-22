# Tasarım sistemi: "Mürekkep ve fosfor"

> Sayfaya özel bir kural gerekirse `design-system/pages/<sayfa>.md` dosyasına yazılır ve bu dosyayı ezer.
> Uygulama: `CorporateWebsite/wwwroot/Content/SiteLayout/css/tema.css` (site), `Content/AdminLayout/css/panel.css` (panel),
> yazı tipleri `Content/SiteLayout/fonts/fonts.css`, açık/koyu geçişi `Content/tema-gecis.js`.

**Konu:** Yazılım ve dijital ajans (web, mobil, eski sistemlerin yenilenmesi, bakım).
**Okur:** Yazılım ortağı arayan KOBİ ve kurum karar vericileri.
**Sayfanın işi:** "Bu ekip işimi yapabilir" dedirtip iletişim formuna yönlendirmek.
**Güncelleme:** 2026-12-18. Önceki "Soft UI" (pastel mavi, Poppins + Open Sans) temasının yerini aldı.

Kullanılan skill'ler: `frontend-design` (yön ve öz eleştiri), `ui-ux-pro-max` (erişilebilirlik kontrol listesi;
önerdiği "mavi + turuncu SaaS + Plus Jakarta" kalıbı bilerek alınmadı), `emil-design-eng` (etkileşim ayrıntıları),
`canvas-design` (yazı tipi kaynağı).

## Fikir

Sarı, kod editöründeki **seçim vurgusu ve imleç**ten geliyor. Bu yüzden yalnızca anlamı olan yerlerde kullanılır:

1. Hero başlığının sonundaki imleç (sayfadaki tek orkestre hareket)
2. Alt taraftaki çağrı bandı
3. Bağlantı vurgusu (`.kw-link` altı çizgisi, üzerine gelince fosforlu kalem gibi dolar)
4. Metin seçimi (`::selection`), etkin menü çizgisi, odak halkası (koyu temada)

Geri kalan her şey sessiz: kâğıt zemin, mürekkep metin, ince çizgiler.

## Renkler

| Ad | Açık | Koyu | Rol |
|---|---|---|---|
| Kâğıt `--paper` | `#F4F5F7` | `#10132B` | sayfa zemini |
| Yüzey `--surface` | `#FFFFFF` | `#171B38` | form, kutu |
| Mürekkep `--ink` | `#171A3A` | `#F3F4FA` | başlık, birincil düğme (açıkta) |
| Metin `--text` | `#2A2E4A` | `#D9DCEA` | gövde |
| Arduvaz `--muted` | `#575D73` | `#A3A8C3` | ikincil metin |
| Çizgi `--line` | `#DCDFE6` | `#2B3060` | ayırıcı |
| Fosfor `--signal` | `#FFD43B` | `#FFD43B` | vurgu (üstüne yalnızca `#171A3A` yazılır) |
| Bant `--band` | `#171A3A` | `#0A0C1F` | alt bilgi |

Koyu temada birincil düğme sarı olur (`--btn`). Bütün metin/zemin çiftleri ≥ 4.5:1, form sınırları ≥ 3:1;
ölçülen değerler `tema.css` içinde her token'ın yanında yazılı.

**Yasak:** sarı üzerine beyaz yazı, açık zeminde sarı metin, mor/pembe gradyan, gradyan dolgu.

### Hazır temalar (panelden seçilir)

Panelde **Site Ayarları → Site Teması** sayfasından beş hazır tema seçilebilir: Mürekkep ve fosfor (varsayılan), Grafit ve turuncu, Çam ve nane, Petrol ve mercan, Bordo ve kum. Seçim `Kimlik.SiteTemasi` sütununda durur; site bunu `<html data-site-tema="kod">` olarak yazar.

- Renkler `wwwroot/Content/SiteLayout/css/site-temalari.css` dosyasında. Her tema `tema.css`'teki renk değişkenlerinin hepsini açık ve koyu mod için yeniden tanımlar; yeni bir renk değişkeni eklerseniz her temaya da ekleyin.
- Tema listesi `Helper/SiteTemalari.cs` dosyasında. Yeni tema eklerken iki dosyayı birlikte güncelleyin; `SiteTemalariTests` ikisinin uyuşmasını denetler.
- Yeni temada şu kontrastları ölçün: metin, ikincil metin ve düğme yazısı en az 4.5:1; form sınırı ve odak halkası en az 3:1.
- Bileşenlerde sabit renk yazmayın, değişken kullanın; yoksa o bileşen temayla değişmez.

## Yazı

- **Bricolage Grotesque 700:** bütün başlıklar. Büyük boyda sıkı aralık (−0.02 / −0.035em).
- **Instrument Sans 400/700 + italik:** gövde, düğme, menü, form.
- Tek dosyalar woff2, Latin + Latin Extended alt kümesi (Türkçe karakterlerin tamamı). Kaynak `canvas-design`
  skill'indeki OFL dosyaları, lisanslar `fonts/OFL-*.txt`.
- Ölçek: 17 px taban, 1.333 oran (`--step--1` … `--step-5`). Hero 44–72 px, sayfa başlığı 38–54 px.
- Satır uzunluğu ≤ 68ch (`--measure`). Başlıklar `text-wrap: balance`.
- BÜYÜK HARFLİ etiket, başlık üstü "eyebrow" rozeti, başlıkta tek kelimeyi renklendirme **yok**.

## Düzen

- Her şey sola hizalı. Bölüm başlığı solda, kısa açıklama sağda (`.kw-section-head`, ≥ 992 px iki sütun).
- **Hizmetler** kart ızgarası değil, çizgili liste (`.kw-services`): işaret | başlık | açıklama.
  Numara kullanılmaz; hizmetler bir sıra değildir.
- **Blog kartı** kutusuz (`.kw-post`): görsel, meta, başlık, özet. Görsel yoksa mürekkep zeminde başlığın ilk harfi + imleç.
- Hero: metin solda, slayt görseli sağda (görsel yoksa tek sütun). Slaytlar kendiliğinden dönmez.
  992 px altında görsel metnin altında ve 16:9'dur; görselli slaytların arasındaki görselsiz slaytta aynı yeri mürekkep zeminli harf + imleç tutar.
- Köşeler: 6 px (düğme, giriş alanı), 10 px (görsel, kutu). Hap biçimi yok. Gölge yalnızca çerez bandında.

```
 Kodhane Yazılım            Ana sayfa  Hakkımızda  Hizmetlerimiz  Blog  İletişim  [◐]
                                ‾‾‾‾‾‾‾‾ (etkin: sarı çizgi)
 İşinizi yürüten                                  ┌──────────────┐
 yazılımlar▌                                      │  slayt görseli│
 Web ve mobil uygulamaları ...                    └──────────────┘
 [Projenizi anlatın]  Neler yaptığımıza bakın     ▬ ─            [‹][›]

 Hizmetlerimiz                      Çoğu projede bu işlerin birkaçı...
 ─────────────────────────────────────────────────────────────────
 [</>]  Web uygulamaları            Müşteri portalları, rezervasyon...
 ─────────────────────────────────────────────────────────────────
 ████████████████ sarı bant: "Aklınızdaki yazılımı konuşalım" ████████
 ████████████████ mürekkep alt bilgi █████████████████████████████████
```

## Hareket

- Tek orkestre an: hero başlığı, açıklama ve düğmeler 70 ms arayla yükselir (560 ms), imleç dört kez yanıp söner, sonra sabit kalır.
- Her bölümde/kartta kaydırma animasyonu **yok** (AOS kaldırıldı).
- Eğri `--ease-out: cubic-bezier(.23, 1, .32, 1)`, süre 160–220 ms. `transition: all` yok.
- Basınca düğmeler `scale(.97)`. Fareyle üzerine gelme efektleri yalnızca `(hover: hover) and (pointer: fine)`.
- `prefers-reduced-motion: reduce` → bütün animasyonlar kapanır, imleç sabit.

## Metin dili

- Düğme ne olacağını söyler: "Projenizi anlatın", "Mesajı gönder", "Yorumu gönder". "Gönder", "Tıklayın" yok.
- Cümle düzeni ("Son yazılar", "Mesaj gönderin"); başlık düzeni (Her Kelime Büyük) yok.
- Bağlantı ve düğme metnine "→" ya da ok simgesi eklenmez.
- Boş durumlar yön gösterir: ne eksik ve ne yapılabilir.

## Panel

Aynı token'lar (`panel.css`). Açık temada birincil düğme mürekkep, etkin menü öğesi soluk fosfor zemin + solda
3 px sarı çizgi; koyu temada birincil düğme sarı. Tablo ve menü grup başlıkları normal yazım. Giriş kartının üstünde
4 px sarı şerit. Bootstrap 3 bileşenleri token'larla boyanır.

## Teslim öncesi kontrol

- [ ] Metin/zemin ≥ 4.5:1, form sınırları ≥ 3:1 (iki tema)
- [ ] Görünür odak: açıkta mürekkep, koyuda ve sarı bantta uygun renk
- [ ] 375 / 768 / 1024 / 1440 px; yatay kaydırma yok; sabit başlık içeriği örtmüyor
- [ ] Dokunma hedefleri ≥ 44 px
- [ ] Hareket azaltma açıkken animasyon yok
- [ ] Simgeler tek setten (Bootstrap Icons), emoji yok
