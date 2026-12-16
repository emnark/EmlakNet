// Canlı ML fiyat önerisi: form alanları değiştikçe POST /api/valuation/predict çağrılır ve sağ panel güncellenir.
// Nihan'ın endpoint'i henüz yoksa (404/405) otomatik olarak /api/listings/estimate (IValuationService) kullanılır.
(function () {
    const form = document.getElementById('listing-form');
    const panel = document.getElementById('valuation-panel');
    if (!form || !panel) return;

    const primaryUrl = panel.dataset.url || '/api/valuation/predict';
    const fallbackUrl = panel.dataset.fallbackUrl || '/api/listings/estimate';
    const fmt = new Intl.NumberFormat('tr-TR');

    const $ = (id) => document.getElementById(id);
    const statusEl = $('val-status');
    const resultEl = $('val-result');

    let useFallback = false;
    let controller = null;
    let timer = null;
    let lastData = null;

    const val = (id) => { const e = $(id); return e ? e.value : ''; };
    const num = (id) => { const n = parseInt(val(id), 10); return isNaN(n) ? 0 : n; };
    const chk = (id) => { const e = $(id); return !!(e && e.checked); };
    // Yanıt camelCase ya da PascalCase gelebilir
    const pick = (d, name) => d[name] ?? d[name.charAt(0).toUpperCase() + name.slice(1)];

    function buildRequest() {
        return {
            city: val('City'),
            district: val('District'),
            grossSqm: num('GrossSqm'),
            netSqm: num('NetSqm'),
            roomCount: val('RoomCount'),
            buildingAge: num('BuildingAge'),
            floorNumber: num('FloorNumber'),
            totalFloors: num('TotalFloors'),
            heatingType: val('HeatingType'),
            bathroomCount: num('BathroomCount'),
            hasBalcony: chk('HasBalcony'),
            hasElevator: chk('HasElevator'),
            hasParking: chk('HasParking'),
            inComplex: chk('InComplex')
        };
    }

    function showStatus(text) {
        statusEl.textContent = text;
        statusEl.classList.remove('d-none');
        resultEl.classList.add('d-none');
    }

    function post(url, body, signal) {
        return fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(body),
            signal: signal
        });
    }

    function render(d) {
        lastData = d;
        const isRent = val('ListingType') === 'Kiralık';
        const sale = pick(d, 'estimatedFairPrice') ?? pick(d, 'predictedFairPrice') ?? pick(d, 'predictedSalePrice') ?? 0;
        const rent = pick(d, 'estimatedMonthlyRent') || 0;
        const fair = isRent ? rent : sale;
        const min = isRent ? fair * 0.925 : (pick(d, 'minEstimate') || 0);
        const max = isRent ? fair * 1.075 : (pick(d, 'maxEstimate') || 0);
        const suffix = isRent ? ' TL/ay' : ' TL';

        $('val-label').textContent = isRent ? 'Önerilen aylık kira' : 'Önerilen satış fiyatı';
        $('val-price').textContent = fmt.format(Math.round(fair)) + suffix;
        $('val-range').textContent = 'Aralık: ' + fmt.format(Math.round(min)) + ' – ' + fmt.format(Math.round(max)) + suffix;
        const net = num('NetSqm');
        const perSqm = pick(d, 'pricePerSqm') ?? (net > 0 ? sale / net : 0);
        $('val-sqm').textContent = fmt.format(Math.round(perSqm)) + ' TL/m²';
        $('val-rent').textContent = fmt.format(Math.round(rent)) + ' TL/ay';
        $('val-rent-row').classList.toggle('d-none', isRent);

        // Girilen fiyatla karşılaştırma
        const cmp = $('val-compare');
        const price = parseFloat(val('Price'));
        cmp.classList.remove('alert-success', 'alert-danger', 'alert-secondary');
        if (price > 0 && fair > 0) {
            const diff = (fair - price) / fair * 100;
            if (diff >= 5) {
                cmp.classList.add('alert-success');
                cmp.textContent = 'Girdiğiniz fiyat adil değerin %' + Math.round(diff) + ' altında (fırsat).';
            } else if (diff <= -5) {
                cmp.classList.add('alert-danger');
                cmp.textContent = 'Girdiğiniz fiyat adil değerin %' + Math.round(-diff) + ' üstünde.';
            } else {
                cmp.classList.add('alert-secondary');
                cmp.textContent = 'Girdiğiniz fiyat adil değere yakın.';
            }
            cmp.classList.remove('d-none');
        } else {
            cmp.classList.add('d-none');
        }

        statusEl.classList.add('d-none');
        resultEl.classList.remove('d-none');
    }

    async function refresh() {
        const req = buildRequest();
        if (!req.city || !req.district || req.grossSqm <= 0 || req.netSqm <= 0) {
            showStatus('Şehir, ilçe, brüt ve net m² girin; öneri burada görünecek.');
            return;
        }

        if (controller) controller.abort();
        controller = new AbortController();
        showStatus('Hesaplanıyor...');

        try {
            let res = await post(useFallback ? fallbackUrl : primaryUrl, req, controller.signal);
            if (!useFallback && (res.status === 404 || res.status === 405)) {
                useFallback = true;
                res = await post(fallbackUrl, req, controller.signal);
            }
            if (!res.ok) throw new Error('HTTP ' + res.status);
            render(await res.json());
        } catch (e) {
            if (e.name === 'AbortError') return;
            console.error('Canlı tahmin hatası:', e);
            showStatus('Tahmin şu an alınamadı (' + e.message + ').');
        }
    }

    function onChange(e) {
        const id = e.target && e.target.id;
        // Fiyat ve ilan tipi değişince yeniden istek atmadan karşılaştırmayı güncelle
        if ((id === 'Price' || id === 'ListingType') && lastData) {
            render(lastData);
            return;
        }
        clearTimeout(timer);
        timer = setTimeout(refresh, 500);
    }

    form.addEventListener('input', onChange);
    form.addEventListener('change', onChange);

    // Düzenleme sayfası: mevcut değerlerle ilk tahmini göster
    setTimeout(refresh, 300);
})();