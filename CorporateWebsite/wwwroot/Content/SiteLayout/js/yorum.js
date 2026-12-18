/* Blog detay sayfasındaki yorum formu (AJAX). Sonuç formun altında, ekran okuyucuya da duyurularak gösterilir.
   jQuery'siz (iletisim.js ile aynı yol); inline script yok, CSP ile uyumlu. Sunucu yanıtı: true = hata, false = başarılı. */
(function () {
    "use strict";

    var form = document.getElementById("yorumFormu");
    if (!form || !window.fetch) {
        return; // JavaScript yoksa form normal POST ile gider
    }

    var durum = document.getElementById("yorumDurum");
    var buton = form.querySelector("button[type=submit]");
    var butonMetni = buton ? buton.innerHTML : "";

    function goster(basarili, mesaj) {
        durum.className = "kw-alert mb-3 is-visible " + (basarili ? "kw-alert-success" : "kw-alert-error");
        durum.textContent = mesaj;
    }

    form.addEventListener("submit", function (e) {
        if (!form.checkValidity()) {
            return; // tarayıcı kendi alan uyarılarını göstersin
        }
        e.preventDefault();

        buton.disabled = true;
        buton.textContent = "Gönderiliyor…";
        durum.className = "kw-alert mb-3";

        fetch(form.action, {
            method: "POST",
            body: new URLSearchParams(new FormData(form)),
            headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" },
            credentials: "same-origin"
        }).then(function (yanit) {
            if (!yanit.ok) { throw new Error(); }
            return yanit.json();
        }).then(function (hata) {
            if (hata) {
                goster(false, "Yorumunuz gönderilemedi. Lütfen alanları kontrol edin ya da biraz sonra tekrar deneyin.");
            } else {
                goster(true, "Teşekkürler! Yorumunuz onaylandıktan sonra yayınlanacak.");
                form.reset();
            }
        }).catch(function () {
            goster(false, "Yorumunuz gönderilemedi. Lütfen sayfayı yenileyip tekrar deneyin.");
        }).finally(function () {
            buton.disabled = false;
            buton.innerHTML = butonMetni;
        });
    });
})();
