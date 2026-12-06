// Yönetim paneli etkileşimleri (harici kütüphane yok, CSP uyumlu)
(() => {
    'use strict';
    const $ = (s, r = document) => r.querySelector(s);
    const $$ = (s, r = document) => [...r.querySelectorAll(s)];

    /* ---------- Mobil sidebar ---------- */
    const openNav = () => document.body.classList.add('nav-open');
    const closeNav = () => document.body.classList.remove('nav-open');
    $$('[data-sidebar-open]').forEach(b => b.addEventListener('click', openNav));
    $$('[data-sidebar-close]').forEach(b => b.addEventListener('click', closeNav));
    document.addEventListener('keydown', e => { if (e.key === 'Escape') closeNav(); });

    /* ---------- Toast ---------- */
    const dismiss = t => { t.classList.add('out'); setTimeout(() => t.remove(), 300); };
    $$('.toast').forEach(t => {
        const timer = setTimeout(() => dismiss(t), 4500);
        $('.toast-close', t)?.addEventListener('click', () => { clearTimeout(timer); dismiss(t); });
    });

    /* ---------- Onay penceresi ---------- */
    const modal = $('#confirmModal');
    let pendingForm = null;
    const closeModal = () => { modal.hidden = true; pendingForm = null; };

    $$('form[data-confirm]').forEach(form => form.addEventListener('submit', e => {
        if (form.dataset.confirmed) return;
        e.preventDefault();
        pendingForm = form;
        $('#confirmText').textContent = form.dataset.confirm;
        modal.hidden = false;
        $('[data-modal-cancel]', modal).focus();
    }));
    $('[data-modal-cancel]', modal)?.addEventListener('click', closeModal);
    $('[data-modal-ok]', modal)?.addEventListener('click', () => {
        if (!pendingForm) return;
        pendingForm.dataset.confirmed = '1';
        pendingForm.requestSubmit();
        closeModal();
    });
    modal?.addEventListener('click', e => { if (e.target === modal) closeModal(); });
    document.addEventListener('keydown', e => { if (e.key === 'Escape' && modal && !modal.hidden) closeModal(); });

    /* ---------- Tablo arama ---------- */
    $$('[data-table-search]').forEach(input => {
        const table = $(input.dataset.tableSearch);
        if (!table) return;
        const empty = table.parentElement.querySelector('.no-results');
        input.addEventListener('input', () => {
            const q = input.value.trim().toLocaleLowerCase('tr');
            let visible = 0;
            $$('tbody tr', table).forEach(tr => {
                const show = !q || tr.dataset.search.includes(q);
                tr.hidden = !show;
                if (show) visible++;
            });
            if (empty) empty.hidden = visible > 0;
        });
    });

    /* ---------- Karakter sayacı ---------- */
    $$('[data-counter][maxlength]').forEach(el => {
        const max = +el.getAttribute('maxlength');
        const counter = document.createElement('span');
        counter.className = 'counter';
        el.insertAdjacentElement('afterend', counter);
        const update = () => {
            counter.textContent = `${el.value.length}/${max}`;
            counter.classList.toggle('warn', el.value.length > max * .9);
        };
        el.addEventListener('input', update);
        update();
    });

    /* ---------- Görsel yükleme önizleme + sürükle bırak ---------- */
    $$('[data-upload]').forEach(box => {
        const input = $('input[type=file]', box);
        const img = $('[data-preview]', box);
        const placeholder = $('[data-placeholder]', box);
        const name = $('[data-filename]', box);
        const remove = $('[data-remove]', box);
        const max = +input.dataset.max || 5 * 1024 * 1024;
        const original = img.getAttribute('src');

        const show = file => {
            if (!file) return;
            if (!/^image\/(jpeg|png|webp|gif)$/.test(file.type)) {
                name.textContent = 'Yalnızca JPG, PNG, WEBP veya GIF seçebilirsiniz.';
                input.value = '';
                return;
            }
            if (file.size > max) {
                name.textContent = `Dosya çok büyük (${(file.size / 1048576).toFixed(1)} MB). En fazla 5 MB.`;
                input.value = '';
                return;
            }
            img.src = URL.createObjectURL(file);
            img.hidden = false;
            img.classList.remove('removed');
            placeholder?.remove();
            name.textContent = `${file.name} · ${(file.size / 1024).toFixed(0)} KB`;
            if (remove) remove.checked = false;
        };

        input.addEventListener('change', () => show(input.files[0]));
        remove?.addEventListener('change', () => {
            img.classList.toggle('removed', remove.checked);
            if (remove.checked) { input.value = ''; img.src = original; name.textContent = 'Kaydedince görsel kaldırılacak'; }
            else name.textContent = 'Dosya seçilmedi';
        });

        ['dragenter', 'dragover'].forEach(ev => box.addEventListener(ev, e => { e.preventDefault(); box.classList.add('dragover'); }));
        ['dragleave', 'drop'].forEach(ev => box.addEventListener(ev, e => { e.preventDefault(); box.classList.remove('dragover'); }));
        box.addEventListener('drop', e => {
            const file = e.dataTransfer.files[0];
            if (!file) return;
            const dt = new DataTransfer();
            dt.items.add(file);
            input.files = dt.files;
            show(file);
        });
    });

    /* ---------- Kaydedilmemiş değişiklik uyarısı + gönderim durumu ---------- */
    $$('form').forEach(form => {
        let dirty = false;
        if (form.hasAttribute('data-dirty-check')) {
            form.addEventListener('input', () => { dirty = true; });
            form.addEventListener('change', () => { dirty = true; });
            window.addEventListener('beforeunload', e => { if (dirty) { e.preventDefault(); e.returnValue = ''; } });
        }
        form.addEventListener('submit', e => {
            if (e.defaultPrevented) return;
            dirty = false;
            const btn = $('button[type=submit][data-loading-text]', form);
            if (btn) {
                btn.classList.add('is-loading');
                const label = $('span', btn);
                if (label) label.textContent = btn.dataset.loadingText;
            }
        });
    });

    /* ---------- Şifre göster/gizle ---------- */
    $$('[data-pw-toggle]').forEach(btn => btn.addEventListener('click', () => {
        const input = btn.parentElement.querySelector('input');
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        btn.setAttribute('aria-label', show ? 'Şifreyi gizle' : 'Şifreyi göster');
        $('use', btn).setAttribute('href', show ? '#i-eye-off' : '#i-eye');
    }));

    /* ---------- Şifre gücü ---------- */
    $$('[data-strength]').forEach(input => {
        const box = $(input.dataset.strength);
        if (!box) return;
        const bar = $('.strength-bar span', box);
        const rules = {
            len: v => v.length >= 10,
            upper: v => /[A-ZÇĞİÖŞÜ]/.test(v),
            lower: v => /[a-zçğıöşü]/.test(v),
            digit: v => /\d/.test(v),
            symbol: v => /[^A-Za-z0-9ÇĞİÖŞÜçğıöşü]/.test(v)
        };
        const colors = ['#ff5470', '#ff5470', '#ffb547', '#ffb547', '#00d4ff', '#2ee6a6'];
        input.addEventListener('input', () => {
            const v = input.value;
            let score = 0;
            for (const [key, test] of Object.entries(rules)) {
                const ok = test(v);
                $(`[data-rule=${key}]`, box).classList.toggle('ok', ok);
                if (ok) score++;
            }
            bar.style.width = `${score * 20}%`;
            bar.style.background = colors[score];
        });
    });

    /* ---------- Sayaç animasyonu (dashboard) ---------- */
    if (!matchMedia('(prefers-reduced-motion: reduce)').matches) {
        $$('[data-count]').forEach(el => {
            const target = +el.dataset.count;
            if (!target) return;
            const start = performance.now(), duration = 700;
            const tick = now => {
                const p = Math.min(1, (now - start) / duration);
                el.textContent = Math.round(target * (1 - Math.pow(1 - p, 3)));
                if (p < 1) requestAnimationFrame(tick);
            };
            requestAnimationFrame(tick);
        });
        $$('.chart .bar').forEach((b, i) => b.style.setProperty('--i', i));
    }
})();
