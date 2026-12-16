// İlan haritası: /api/listings sonucunu pin olarak gösterir.
// #listings-map elemanı gerekir. data-use-location-query="true" ise sayfanın filtreleri (URL query) API'ye aktarılır.
(function () {
    const el = document.getElementById('listings-map');
    if (!el || typeof L === 'undefined') return;

    const statusEl = document.getElementById('map-status');
    const setStatus = (text) => { if (statusEl) statusEl.textContent = text; };

    const map = L.map(el).setView([39.0, 35.0], 6);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap'
    }).addTo(map);

    const COLORS = { 'Fırsat': '#198754', 'Adil fiyat': '#0d6efd', 'Piyasa üstü': '#dc3545' };
    const BADGES = { 'Fırsat': 'bg-success', 'Adil fiyat': 'bg-primary', 'Piyasa üstü': 'bg-danger' };
    const NO_DEAL = '#6c757d';
    const fmt = new Intl.NumberFormat('tr-TR');

    // Lejant
    const legend = L.control({ position: 'bottomleft' });
    legend.onAdd = function () {
        const div = L.DomUtil.create('div', 'map-legend');
        [['Fırsat', COLORS['Fırsat']], ['Adil fiyat', COLORS['Adil fiyat']],
         ['Piyasa üstü', COLORS['Piyasa üstü']], ['Tahmin yok', NO_DEAL]].forEach(function (x) {
            const row = document.createElement('div');
            const dot = document.createElement('span');
            dot.className = 'dot';
            dot.style.background = x[1];
            row.appendChild(dot);
            row.appendChild(document.createTextNode(x[0]));
            div.appendChild(row);
        });
        return div;
    };
    legend.addTo(map);

    // Popup'ı DOM ile kuruyoruz: ilan başlığı gibi kullanıcı verisi HTML olarak yorumlanmaz (XSS koruması)
    function buildPopup(item) {
        const suffix = item.listingType === 'Kiralık' ? ' TL/ay' : ' TL';
        const box = document.createElement('div');
        box.style.minWidth = '190px';

        const link = document.createElement('a');
        link.href = item.detailUrl;
        link.textContent = item.title;
        link.className = 'fw-semibold d-block mb-1';
        box.appendChild(link);

        const price = document.createElement('div');
        price.className = 'fw-bold';
        price.textContent = fmt.format(item.price) + suffix;
        box.appendChild(price);

        const info = document.createElement('div');
        info.className = 'small text-muted';
        info.textContent = item.roomCount + ' · ' + item.netSqm + ' m² · ' + item.district + ', ' + item.city;
        box.appendChild(info);

        if (item.estimatedFairPrice > 0) {
            const fair = document.createElement('div');
            fair.className = 'small mt-1';
            fair.textContent = 'ML adil değer: ' + fmt.format(item.estimatedFairPrice) + suffix + ' ';
            if (item.dealLabel) {
                const badge = document.createElement('span');
                badge.className = 'badge ' + (BADGES[item.dealLabel] || 'bg-secondary');
                badge.textContent = item.dealLabel;
                fair.appendChild(badge);
            }
            box.appendChild(fair);
        }

        const more = document.createElement('a');
        more.href = item.detailUrl;
        more.className = 'btn btn-primary btn-sm mt-2';
        more.textContent = 'Detay';
        box.appendChild(more);

        return box;
    }

    const params = new URLSearchParams(el.dataset.useLocationQuery === 'true' ? window.location.search : '');
    ['Page', 'page', 'PageSize', 'pageSize'].forEach(function (k) { params.delete(k); });
    params.set('pageSize', '200');

    setStatus('Harita yükleniyor...');

    fetch('/api/listings?' + params.toString())
        .then(function (res) {
            if (!res.ok) throw new Error('HTTP ' + res.status);
            return res.json();
        })
        .then(function (data) {
            const items = data.items || [];
            if (items.length === 0) {
                setStatus('Bu filtreyle haritada gösterilecek ilan yok.');
                return;
            }

            const bounds = [];
            items.forEach(function (item) {
                const color = COLORS[item.dealLabel] || NO_DEAL;
                const marker = L.circleMarker([item.latitude, item.longitude], {
                    radius: 9, color: '#ffffff', weight: 2, fillColor: color, fillOpacity: 0.9
                });
                marker.bindPopup(buildPopup(item));
                marker.addTo(map);
                bounds.push([item.latitude, item.longitude]);
            });

            map.fitBounds(bounds, { padding: [30, 30], maxZoom: 14 });

            let text = 'Haritada ' + items.length + ' ilan gösteriliyor.';
            if (data.totalCount > items.length) text += ' (Toplam ' + data.totalCount + ' ilan, ilk ' + items.length + ' tanesi)';
            setStatus(text);
        })
        .catch(function () {
            setStatus('Harita verisi yüklenemedi.');
        });
})();