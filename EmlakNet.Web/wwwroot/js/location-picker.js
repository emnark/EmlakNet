// Konum seçici: haritaya tıkla ya da pini sürükle → Latitude / Longitude alanları dolar.
// Şehir değişince harita ve pin o şehrin merkezine gider.
(function () {
    const mapEl = document.getElementById('location-map');
    if (!mapEl || typeof L === 'undefined') return;

    const latEl = document.getElementById('Latitude');
    const lngEl = document.getElementById('Longitude');
    const citySel = document.getElementById('City');
    if (!latEl || !lngEl) return;

    // Türkiye sınırları (form doğrulamasıyla aynı)
    const inTurkey = (lat, lng) => lat >= 35.5 && lat <= 42.5 && lng >= 25.5 && lng <= 45.0;

    let lat = parseFloat(latEl.value);
    let lng = parseFloat(lngEl.value);
    const hasPoint = isFinite(lat) && isFinite(lng);
    if (!hasPoint) { lat = 39.0; lng = 35.0; }

    const map = L.map(mapEl).setView([lat, lng], hasPoint ? 12 : 6);
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap'
    }).addTo(map);

    const marker = L.marker([lat, lng], { draggable: true }).addTo(map);

    function writeInputs(la, ln) {
        latEl.value = la.toFixed(6);
        lngEl.value = ln.toFixed(6);
        latEl.dispatchEvent(new Event('change', { bubbles: true }));
        lngEl.dispatchEvent(new Event('change', { bubbles: true }));
    }

    map.on('click', function (e) {
        if (!inTurkey(e.latlng.lat, e.latlng.lng)) return;
        marker.setLatLng(e.latlng);
        writeInputs(e.latlng.lat, e.latlng.lng);
    });

    marker.on('dragend', function () {
        const p = marker.getLatLng();
        if (!inTurkey(p.lat, p.lng)) return;
        writeInputs(p.lat, p.lng);
    });

    // Alanlara elle yazılınca pin güncellensin
    function syncFromInputs() {
        const la = parseFloat(latEl.value);
        const ln = parseFloat(lngEl.value);
        if (isFinite(la) && isFinite(ln) && inTurkey(la, ln)) {
            marker.setLatLng([la, ln]);
            map.panTo([la, ln]);
        }
    }
    latEl.addEventListener('change', syncFromInputs);
    lngEl.addEventListener('change', syncFromInputs);

    // Şehir seçilince şehre odaklan ve pini şehir merkezine taşı
    if (citySel) {
        citySel.addEventListener('change', function () {
            if (!citySel.value) return;
            fetch('/api/cities/' + encodeURIComponent(citySel.value))
                .then(function (res) { return res.ok ? res.json() : null; })
                .then(function (city) {
                    if (!city) return;
                    map.setView([city.lat, city.lng], 11);
                    marker.setLatLng([city.lat, city.lng]);
                    writeInputs(city.lat, city.lng);
                })
                .catch(function () { /* sessizce geç */ });
        });
    }
})();