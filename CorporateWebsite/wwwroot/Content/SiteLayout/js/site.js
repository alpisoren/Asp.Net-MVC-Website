/* Ziyaretçi sitesi ortak davranışları (şablonun main.js dosyasının sadeleştirilmiş hali).
   Kullanılmayan Swiper/GLightbox/Isotope bağımlılıkları yok; CSP ile uyumlu (inline script yok). */
(function () {
    "use strict";

    var header = document.getElementById("header");
    var navbar = document.getElementById("navbar");
    var toggle = document.querySelector(".mobile-nav-toggle");
    var backToTop = document.querySelector(".back-to-top");

    // Kaydırınca başlığa gölge, "yukarı çık" düğmesini göster
    function kaydirmaDurumu() {
        var asagida = window.scrollY > 100;
        if (header) { header.classList.toggle("header-scrolled", asagida); }
        if (backToTop) { backToTop.classList.toggle("active", asagida); }
    }
    window.addEventListener("load", kaydirmaDurumu);
    document.addEventListener("scroll", kaydirmaDurumu, { passive: true });

    // Mobil menü: açıkken arkadaki içerik odaklanamaz ve kaymaz; dışına dokununca ya da Escape ile kapanır.
    var menuDisi = document.querySelectorAll(".kw-skip-link, #header .logo, .kw-theme-toggle, #main, #footer, #kw-cerez, .back-to-top");

    function menuAcikMi() {
        return navbar.classList.contains("navbar-mobile");
    }

    function menuyuAyarla(acik) {
        navbar.classList.toggle("navbar-mobile", acik);
        toggle.classList.toggle("bi-list", !acik);
        toggle.classList.toggle("bi-x", acik);
        toggle.setAttribute("aria-expanded", acik ? "true" : "false");
        document.documentElement.classList.toggle("kw-menu-acik", acik);
        menuDisi.forEach(function (el) { el.inert = acik; });
    }

    function menuyuKapat() {
        if (menuAcikMi()) { menuyuAyarla(false); }
    }

    if (toggle && navbar) {
        toggle.setAttribute("aria-expanded", "false");
        toggle.addEventListener("click", function () { menuyuAyarla(!menuAcikMi()); });

        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape" && menuAcikMi()) { menuyuKapat(); toggle.focus(); }
        });

        // Açık menüde #navbar ekranı kaplayan perdedir; doğrudan ona dokunmak "dışarı" demektir
        navbar.addEventListener("click", function (e) {
            if (e.target === navbar && menuAcikMi()) { menuyuKapat(); toggle.focus(); }
        });

        navbar.querySelectorAll("ul a").forEach(function (a) {
            a.addEventListener("click", menuyuKapat);
        });

        // Menü açıkken ekran genişlerse (tablet döndürme) sayfa kilitli kalmasın
        window.matchMedia("(min-width: 992px)").addEventListener("change", function (e) {
            if (e.matches) { menuyuKapat(); }
        });
    }

    // Yukarı çık
    if (backToTop) {
        backToTop.addEventListener("click", function (e) {
            e.preventDefault();
            var azHareket = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
            window.scrollTo({ top: 0, behavior: azHareket ? "auto" : "smooth" });
            var main = document.getElementById("main");
            if (main) { main.focus({ preventScroll: true }); }
        });
    }
})();
