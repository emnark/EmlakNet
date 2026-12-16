// Şehir seçilince ilçe dropdown'ını doldurur.
// Kullanım: <select data-city-select> ve <select data-district-select data-selected="..." data-placeholder="...">
// Sayfa, window.CITY_DISTRICTS = { "Ankara": ["Çankaya", ...], ... } tanımlamalıdır.
(function () {
    const data = window.CITY_DISTRICTS || {};

    document.querySelectorAll('select[data-city-select]').forEach(function (citySelect) {
        const scope = citySelect.closest('form') || document;
        const districtSelect = scope.querySelector('select[data-district-select]');
        if (!districtSelect) return;

        const placeholder = districtSelect.dataset.placeholder || 'İlçe seçiniz';

        function fill(selected) {
            districtSelect.innerHTML = '';
            const first = document.createElement('option');
            first.value = '';
            first.textContent = placeholder;
            districtSelect.appendChild(first);

            (data[citySelect.value] || []).forEach(function (d) {
                const opt = document.createElement('option');
                opt.value = d;
                opt.textContent = d;
                if (d === selected) opt.selected = true;
                districtSelect.appendChild(opt);
            });
        }

        citySelect.addEventListener('change', function () { fill(''); });
        fill(districtSelect.dataset.selected || '');
    });
})();