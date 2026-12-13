// @ts-nocheck
(function () {
    const STORAGE_KEY = 'wt-theme';

    function aktifTemayiAl() {
        return document.documentElement.getAttribute('data-bs-theme') || 'light';
    }

    function butonuGuncelle(tema) {
        const buton = document.getElementById('wtThemeToggle');
        const ikon = document.getElementById('wtThemeIcon');
        if (!buton || !ikon) return;

        if (tema === 'dark') {
            ikon.className = 'bi bi-sun-fill';
            buton.setAttribute('title', 'Açık Temaya Geç');
            buton.setAttribute('aria-label', 'Açık Temaya Geç');
        } else {
            ikon.className = 'bi bi-moon-stars-fill';
            buton.setAttribute('title', 'Koyu Temaya Geç');
            buton.setAttribute('aria-label', 'Koyu Temaya Geç');
        }
    }

    function temayiUygula(tema) {
        document.documentElement.setAttribute('data-bs-theme', tema);
        localStorage.setItem(STORAGE_KEY, tema);
        butonuGuncelle(tema);
        window.dispatchEvent(new CustomEvent('wt-theme-changed', { detail: { tema: tema } }));
    }

    document.addEventListener('DOMContentLoaded', function () {
        butonuGuncelle(aktifTemayiAl());

        const buton = document.getElementById('wtThemeToggle');
        if (buton) {
            buton.addEventListener('click', function () {
                const yeniTema = aktifTemayiAl() === 'dark' ? 'light' : 'dark';
                temayiUygula(yeniTema);
            });
        }
    });
})();