// @ts-nocheck
(function () {
    let ciroChart = null;
    let randevuChart = null;
    let sonVeri = null;

    const renkPaleti = ['#14b8a6', '#3b82f6', '#f59e0b', '#8b5cf6', '#ec4899', '#10b981'];

    function temaRenkleriniAl() {
        const koyuMu = document.documentElement.getAttribute('data-bs-theme') === 'dark';
        return {
            yazi: koyuMu ? '#e2e8f0' : '#334155',
            izgara: koyuMu ? 'rgba(148, 163, 184, 0.16)' : 'rgba(148, 163, 184, 0.22)',
            kenar: koyuMu ? '#0f172a' : '#ffffff'
        };
    }

    function grafikleriCiz(veri) {
        if (!veri || veri.length === 0) return;

        const renk = temaRenkleriniAl();
        const etiketler = veri.map(x => x.hizmetAdi);
        const cirolar = veri.map(x => x.toplamCiro);
        const adetler = veri.map(x => x.toplamRandevuSayisi);

        if (ciroChart) ciroChart.destroy();
        if (randevuChart) randevuChart.destroy();

        ciroChart = new Chart(document.getElementById('ciroGrafigi'), {
            type: 'bar',
            data: {
                labels: etiketler,
                datasets: [{
                    label: 'Toplam Ciro (₺)',
                    data: cirolar,
                    backgroundColor: etiketler.map((_, i) => renkPaleti[i % renkPaleti.length]),
                    borderRadius: 8
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false }
                },
                scales: {
                    x: {
                        ticks: { color: renk.yazi },
                        grid: { display: false }
                    },
                    y: {
                        beginAtZero: true,
                        ticks: { color: renk.yazi },
                        grid: { color: renk.izgara }
                    }
                }
            }
        });

        randevuChart = new Chart(document.getElementById('randevuGrafigi'), {
            type: 'doughnut',
            data: {
                labels: etiketler,
                datasets: [{
                    data: adetler,
                    backgroundColor: etiketler.map((_, i) => renkPaleti[i % renkPaleti.length]),
                    borderColor: renk.kenar,
                    borderWidth: 2
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: { color: renk.yazi }
                    }
                }
            }
        });
    }

    async function raporuYukle() {
        const baslangicEl = document.getElementById('raporBaslangic');
        const bitisEl = document.getElementById('raporBitis');
        const uyariEl = document.getElementById('raporUyari');
        const grafikEl = document.getElementById('grafikAlani');

        if (!baslangicEl || !bitisEl || !uyariEl || !grafikEl) return;

        const baslangic = baslangicEl.value;
        const bitis = bitisEl.value;

        const params = new URLSearchParams();
        if (baslangic) params.append('baslangic', baslangic);
        if (bitis) params.append('bitis', bitis);

        const url = '/api/raporlar/hizmet-ciro' + (params.toString() ? '?' + params.toString() : '');

        try {
            const yanit = await fetch(url);
            const veri = await yanit.json();

            if (!yanit.ok) {
                sonVeri = null;
                uyariEl.className = 'alert alert-danger mb-0';
                uyariEl.textContent = veri.hata || 'Rapor yüklenirken hata oluştu.';
                grafikEl.classList.add('d-none');
                return;
            }

            if (!veri || veri.length === 0) {
                sonVeri = null;
                uyariEl.className = 'alert alert-info mb-0';
                uyariEl.textContent = 'Seçilen tarih aralığında aktif randevu verisi bulunamadı.';
                grafikEl.classList.add('d-none');
                return;
            }

            sonVeri = veri;
            uyariEl.classList.add('d-none');
            grafikEl.classList.remove('d-none');
            grafikleriCiz(sonVeri);
        } catch (err) {
            sonVeri = null;
            uyariEl.className = 'alert alert-danger mb-0';
            uyariEl.textContent = 'API bağlantısı sırasında bir hata oluştu.';
            grafikEl.classList.add('d-none');
        }
    }

    document.getElementById('raporFiltreleBtn')?.addEventListener('click', raporuYukle);
    document.getElementById('raporSifirlaBtn')?.addEventListener('click', function () {
        const baslangicEl = document.getElementById('raporBaslangic');
        const bitisEl = document.getElementById('raporBitis');
        if (baslangicEl) baslangicEl.value = '';
        if (bitisEl) bitisEl.value = '';
        raporuYukle();
    });

    window.addEventListener('wt-theme-changed', function () {
        if (sonVeri) {
            grafikleriCiz(sonVeri);
        }
    });

    raporuYukle();
})();