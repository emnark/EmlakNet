// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// ---------------------------------------------------------------------------
// İlan karşılaştırma listesi (Aşama 4)
// Seçilen ilanlar tarayıcıda (localStorage) tutulur: { type: "Satılık", ids: [4, 9] }
// Sadece data-compare-* niteliği taşıyan elemanlarla çalışır.
// ---------------------------------------------------------------------------
(function () {
    'use strict';

    var KEY = 'emlaknet.compare';
    var MAX = 4;

    function read() {
        try {
            var data = JSON.parse(localStorage.getItem(KEY));
            if (data && Array.isArray(data.ids)) return data;
        } catch (e) { /* bozuk veri veya localStorage kapalı */ }
        return { type: null, ids: [] };
    }

    function write(data) {
        if (data.ids.length === 0) data.type = null;
        try { localStorage.setItem(KEY, JSON.stringify(data)); } catch (e) { /* yoksay */ }
        refresh();
    }

    function compareUrl(ids) {
        return '/Compare' + (ids.length ? '?ids=' + ids.join(',') : '');
    }

    // Menüdeki sayacı, karşılaştırma linkini ve kartlardaki butonları güncelle
    function refresh() {
        var data = read();

        document.querySelectorAll('[data-compare-count]').forEach(function (el) {
            el.textContent = data.ids.length;
            el.classList.toggle('d-none', data.ids.length === 0);
        });

        document.querySelectorAll('[data-compare-link]').forEach(function (el) {
            el.setAttribute('href', compareUrl(data.ids));
        });

        document.querySelectorAll('[data-compare-id]').forEach(function (btn) {
            var inList = data.ids.indexOf(Number(btn.dataset.compareId)) !== -1;
            btn.textContent = inList ? '✓ Listede' : 'Karşılaştır';
            btn.classList.toggle('btn-success', inList);
            btn.classList.toggle('btn-outline-secondary', !inList);
        });
    }

    function toggle(id, type) {
        var data = read();
        var index = data.ids.indexOf(id);

        if (index !== -1) {
            data.ids.splice(index, 1);
        } else {
            if (data.ids.length > 0 && data.type && data.type !== type) {
                alert('Satılık ve kiralık ilanlar birlikte karşılaştırılamaz.');
                return;
            }
            if (data.ids.length >= MAX) {
                alert('En fazla ' + MAX + ' ilan karşılaştırabilirsin.');
                return;
            }
            data.ids.push(id);
            data.type = type;
        }
        write(data);
    }

    document.addEventListener('click', function (e) {
        var addButton = e.target.closest('[data-compare-id]');
        if (addButton) {
            e.preventDefault();
            toggle(Number(addButton.dataset.compareId), addButton.dataset.compareType);
            return;
        }

        var removeButton = e.target.closest('[data-compare-remove]');
        if (removeButton) {
            var data = read();
            data.ids = data.ids.filter(function (x) { return x !== Number(removeButton.dataset.compareRemove); });
            write(data);
            window.location.href = compareUrl(data.ids);
            return;
        }

        if (e.target.closest('[data-compare-clear]')) {
            write({ type: null, ids: [] });   // link, ilanlar sayfasına gitmeye devam eder
        }
    });

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', refresh);
    } else {
        refresh();
    }
})();
