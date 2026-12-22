/* Yönetim paneli ortak betikleri.
   Inline <script> ve onclick/onsubmit kullanılmaz; böylece Content-Security-Policy ile uyumlu kalır. */
(function ($) {
    "use strict";

    var turkce = {
        decimal: ",",
        emptyTable: "Tabloda kayıt yok",
        info: "_TOTAL_ kayıttan _START_ - _END_ arası gösteriliyor",
        infoEmpty: "Kayıt yok",
        infoFiltered: "(_MAX_ kayıt içinden filtrelendi)",
        thousands: ".",
        lengthMenu: "Sayfada _MENU_ kayıt göster",
        loadingRecords: "Yükleniyor...",
        processing: "İşleniyor...",
        search: "Ara:",
        zeroRecords: "Eşleşen kayıt bulunamadı",
        paginate: { first: "İlk", last: "Son", next: "Sonraki", previous: "Önceki" },
        aria: { sortAscending: ": artan sırala", sortDescending: ": azalan sırala" }
    };

    // Mobil kart görünümü için: her hücreye sütun başlığını data-label olarak yaz (bkz. panel.css).
    // Başlığı yalnızca ekran okuyucuya yönelik olan (sr-only) sütun etiketsiz kalır.
    function hucreleriEtiketle(tablo) {
        var basliklar = $(tablo).find("> thead > tr:first > th").map(function () {
            return $(this).find(".sr-only").length ? "" : $.trim($(this).text());
        }).get();
        $(tablo).find("> tbody > tr").each(function () {
            $(this).children("td").each(function (i) {
                if (basliklar[i]) {
                    $(this).attr("data-label", basliklar[i]);
                }
            });
        });
    }

    // Tablo araması Türkçe harfleri tanır: "ışık", "IŞIK" ve "isik" hepsi "Işık" kaydını bulur.
    // (DataTables'ın kendi araması I/ı ve İ/i eşleşmesini bilmez.)
    var harfler = { "ı": "i", "ş": "s", "ğ": "g", "ü": "u", "ö": "o", "ç": "c", "â": "a", "î": "i", "û": "u" };
    function sadelestir(metin) {
        return String(metin).toLocaleLowerCase("tr-TR").replace(/[ışğüöçâîû]/g, function (h) { return harfler[h]; });
    }

    function turkceArama(tablo) {
        var api = $(tablo).DataTable();
        $(api.table().container()).find(".dataTables_filter input").off(".DT").on("input", function () {
            $(tablo).data("kpArama", $.trim(sadelestir(this.value)).split(/\s+/).filter(Boolean));
            api.draw();
        });
    }

    // Kaydedilmemiş değişiklik varken sayfadan çıkılırsa tarayıcı sorar.
    var kirliForm = null;
    window.addEventListener("beforeunload", function (e) {
        if (kirliForm) {
            e.preventDefault();
            e.returnValue = "";
        }
    });

    // Sunucudan hatayla dönen alanları işaretle, mesajı alana bağla ve ilk hataya odaklan.
    function hatalariBagla() {
        var ilk = null;
        $("#main .field-validation-error[data-valmsg-for]").each(function (i) {
            var ad = $(this).attr("data-valmsg-for").toLowerCase();
            var $alan = $(this).closest("form").find("input, select, textarea").not("[type=hidden]").filter(function () {
                return (this.name || "").toLowerCase() === ad;
            }).first();
            if (!$alan.length) {
                return;
            }
            this.id = this.id || "alanHatasi" + i;
            $alan.addClass("input-validation-error")
                .attr("aria-invalid", "true")
                .attr("aria-describedby", $.trim(($alan.attr("aria-describedby") || "") + " " + this.id));
            ilk = ilk || $alan;
        });
        if (ilk) {
            var editor = ilk.data("kpEditor");
            if (editor) { editor.focus(); } else { ilk.trigger("focus"); }
        } else {
            $("#main .validation-summary-errors").first().attr("tabindex", "-1").trigger("focus");
        }
    }

    $(function () {
        $("table.kp-table").each(function () { hucreleriEtiketle(this); });

        // data-tablo özniteliği olan tablolar DataTables ile zenginleştirilir (her sayfa çiziminde etiketler yenilenir).
        if ($.fn.DataTable) {
            $.fn.dataTable.ext.search.push(function (ayarlar, hucreler) {
                var kelimeler = $(ayarlar.nTable).data("kpArama");
                if (!kelimeler || !kelimeler.length) {
                    return true;
                }
                var metin = sadelestir(hucreler.join(" "));
                return kelimeler.every(function (k) { return metin.indexOf(k) !== -1; });
            });
            $("table[data-tablo]")
                .on("draw.dt", function () { hucreleriEtiketle(this); })
                .DataTable({ language: turkce, order: [] });
            $("table[data-tablo]").each(function () { turkceArama(this); });
        }

        var $formlar = $("#main form").filter(function () { return $(this).find(".form-control, .kp-tema").length > 0; });
        $formlar.on("input change", function () { kirliForm = this; });
        $formlar.on("submit", function (e) {
            if (!e.isDefaultPrevented()) {
                kirliForm = null;
            }
        });
        // Hatayla geri dönen formdaki bilgiler henüz kaydedilmedi
        kirliForm = $formlar.filter(function () { return $(this).find(".field-validation-error, .validation-summary-errors").length > 0; })[0] || null;

        // "12/30" sayacı: <span data-sayac="AlanId">
        $("[data-sayac]").each(function () {
            var $sayac = $(this);
            var alan = document.getElementById($sayac.attr("data-sayac"));
            if (!alan || alan.maxLength < 1) {
                return;
            }
            function yaz() { $sayac.text(alan.value.length + "/" + alan.maxLength); }
            $(alan).on("input", yaz);
            yaz();
        });

        // Zengin metin editörü (Jodit, MIT lisanslı). Kaydedilen HTML sunucuda HtmlTemizleyici'den geçer.
        if (window.Jodit) {
            // Resimler /Medya/Yukle'ye gönderilir (CSRF belirteci sayfadaki herhangi bir formdan alınır).
            var csrf = $("input[name=__RequestVerificationToken]").first().val();
            $("textarea.kp-zengin-editor").each(function () {
                var alan = this;
                var etiket = $("label[for='" + alan.id + "']");
                var editor = window.Jodit.make(alan, {
                    language: "tr",
                    theme: document.documentElement.getAttribute("data-theme") === "dark" ? "dark" : "default",
                    height: 420,
                    minHeight: 260,
                    toolbarAdaptive: false,
                    showCharsCounter: false,
                    showWordsCounter: false,
                    showXPathInStatusbar: false,
                    askBeforePasteHTML: false,
                    askBeforePasteFromWord: false,
                    defaultActionOnPaste: "insert_clear_html",
                    uploader: {
                        url: "/Medya/Yukle",
                        insertImageAsBase64URI: false,
                        imagesExtensions: ["jpg", "jpeg", "png"],
                        filesVariableName: function (i) { return "dosya" + i; },
                        prepareData: function (formData) {
                            if (csrf) {
                                formData.append("__RequestVerificationToken", csrf);
                            }
                            return formData;
                        }
                    },
                    buttons: [
                        "paragraph", "|",
                        "bold", "italic", "underline", "strikethrough", "|",
                        "ul", "ol", "|",
                        "link", "image", "table", "hr", "|",
                        "align", "|",
                        "undo", "redo", "|",
                        "source", "fullsize"
                    ],
                    controls: {
                        paragraph: {
                            list: { p: "Paragraf", h2: "Başlık 2", h3: "Başlık 3", h4: "Başlık 4", blockquote: "Alıntı" }
                        }
                    }
                });
                $(alan).data("kpEditor", editor);

                // Asıl textarea gizlidir: etiketi yazma alanına bağla
                editor.editor.setAttribute("aria-label", $.trim(etiket.text().replace("*", "")) || "Metin");
                etiket.on("click", function (e) {
                    e.preventDefault();
                    editor.focus();
                });

                // Editör açılırken içeriği kendisi düzeltebilir; yalnızca kullanıcının değişikliği sayılır
                var ilkDeger = editor.value;
                editor.events.on("change", function () {
                    if (editor.value !== ilkDeger) {
                        kirliForm = alan.form;
                    }
                });
            });
        }

        hatalariBagla();

        // data-onay="Mesaj" olan formlar gönderilmeden önce onay ister (silme işlemleri).
        $(document).on("submit", "form[data-onay]", function (e) {
            if (!window.confirm($(this).data("onay"))) {
                e.preventDefault();
            }
        });

        // Mobilde kenar menüsünü aç/kapat (dışına tıklayınca, kapat düğmesiyle ya da Esc ile kapanır).
        // Açıkken arkadaki sayfa odaklanamaz (inert); odak menüye geçer, kapanınca düğmeye döner.
        var $govde = $("body");
        var $dugme = $("#kpMenuToggle");
        var $kapat = $("#kpMenuKapat");
        var arka = document.querySelector(".kp-main");
        function menu(acik) {
            $govde.toggleClass("kp-menu-acik", acik);
            $dugme.attr("aria-expanded", acik ? "true" : "false");
            arka.inert = acik;
            (acik ? $kapat : $dugme).trigger("focus");
        }
        $dugme.on("click", function (e) {
            e.stopPropagation();
            menu(true);
        });
        $kapat.on("click", function () { menu(false); });
        $(document).on("click", function (e) {
            if ($govde.hasClass("kp-menu-acik") && !$(e.target).closest("#kpSidebar").length) {
                menu(false);
            }
        }).on("keydown", function (e) {
            if (e.key === "Escape" && $govde.hasClass("kp-menu-acik")) {
                menu(false);
            }
        });
        // Menü açıkken ekran genişlerse (tablet döndürme) sayfa kilitli kalmasın
        window.matchMedia("(min-width: 992px)").addEventListener("change", function (e) {
            if (e.matches && $govde.hasClass("kp-menu-acik")) {
                menu(false);
            }
        });

        // Rozetlerde 0 ise gizle (CSS data-sayi ile)
        $(".kp-badge").each(function () {
            var sayi = $.trim($(this).text());
            $(this).attr("data-sayi", sayi).text(sayi === "0" ? "" : sayi);
        });
    });
})(jQuery);
