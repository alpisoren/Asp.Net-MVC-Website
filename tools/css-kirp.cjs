// Ziyaretçi sitesinin Bootstrap ve Bootstrap Icons CSS'inden yalnızca kullanılan kuralları bırakır.
// Görünümlere ya da site JS'ine yeni bir Bootstrap sınıfı (ya da bi-* simgesi) eklediğinizde yeniden üretin:
//
//     npm install --no-save purgecss@7
//     node tools/css-kirp.cjs
//
// Kaynaklar (vendor/.../*.min.css) değişmez; çıktı *.site.min.css olarak yanlarına yazılır ve _SiteLayout onları yükler.
// CorporateWebsite.Tests/SiteCssTests.cs, görünümlerde kullanılıp kırpılmış dosyada olmayan sınıf kalırsa testi düşürür.
const path = require("path");
const site = path.join(__dirname, "..", "CorporateWebsite");
const v = (p) => path.join(site, "wwwroot/Content/SiteLayout/assets/vendor", p);
// Glob desenleri Windows'ta da eğik çizgi ister ("\\" ile verilen desen hiçbir dosyayla eşleşmez)
const g = (p) => path.join(site, p).split(path.sep).join("/");

const ayarlar = {
    content: [
        g("Views/Home/**/*.cshtml"),
        g("Views/Hata/**/*.cshtml"),
        g("Views/Shared/_SiteLayout.cshtml"),
        g("Views/Shared/_SeoEtiketleri.cshtml"),
        g("Views/Shared/_BlogKarti.cshtml"),
        g("Views/Shared/Components/**/*.cshtml"),
        g("wwwroot/Content/SiteLayout/js/*.js"),
        g("wwwroot/Content/tema-gecis.js"),
    ],
    css: [v("bootstrap/css/bootstrap.min.css"), v("bootstrap-icons/bootstrap-icons.css")],
    fontFace: false,
    keyframes: true,
    variables: true,
    safelist: {
        // Yönetim panelinden girilen içerik (blog, hizmet, hakkımızda) her HTML öğesini ve "class" özniteliğini taşıyabilir.
        standard: [
            "html", "body", "h1", "h2", "h3", "h4", "h5", "h6", "p", "a", "b", "strong", "i", "em", "u", "s", "small", "mark",
            "sub", "sup", "abbr", "address", "blockquote", "pre", "code", "kbd", "samp", "hr", "br", "ol", "ul", "li", "dl", "dt", "dd",
            "img", "svg", "figure", "figcaption", "picture", "iframe", "video", "audio", "table", "caption", "thead", "tbody",
            "tfoot", "tr", "th", "td", "details", "summary", "label", "input", "button", "select", "textarea", "legend", "fieldset",
            "progress", "output", "template", "main", "nav", "section", "article", "aside", "header", "footer",
            // Bootstrap JS'inin (carousel) ve sayfalayıcının (X.PagedList) çalışma anında eklediği sınıflar
            "active", "show", "fade", "disabled", "collapsing", "pointer-event",
        ],
        greedy: [
            /^carousel/, /^page-/, /^pagination/, /PagedList/,
            // Editör içeriğinde sık geçen yardımcı sınıflar
            /^table/, /^img-/, /^figure/, /^blockquote/, /^ratio/, /^text-/, /^float-/, /^rounded/, /^lead$/, /^list-/,
            /^visually-hidden/, /^was-validated/, /^is-(valid|invalid)/, /^(valid|invalid)-/,
        ],
    },
};

(async () => {
    const { PurgeCSS } = require("purgecss");
    const fs = require("fs");
    const sonuclar = await new PurgeCSS().purge(ayarlar);
    for (const r of sonuclar) {
        const hedef = r.file.replace(/(\.min)?\.css$/, ".site.min.css");
        // Lisans başlığı korunur (MIT); kalan kurallar tek satır
        fs.writeFileSync(hedef, r.css.replace(/\n\s*/g, "").replace(/\*\/(?=\S)/, "*/\n") + "\n");
        const kb = (f) => Math.round(fs.statSync(f).size / 1024);
        console.log(`${path.relative(site, hedef)}: ${kb(r.file)} KB -> ${kb(hedef)} KB`);
    }
})().catch((e) => { console.error(e); process.exit(1); });
