// Admin giriş ekranı (harici kütüphane yok, CSP uyumlu)
(() => {
    'use strict';
    const form = document.getElementById('loginForm');
    const card = document.getElementById('card');
    const btn = document.getElementById('btn');
    const user = document.getElementById('user');
    const pw = document.getElementById('pw');
    const eye = document.getElementById('eye');
    const caps = document.getElementById('capsHint');
    const alertBox = document.getElementById('alert');
    const alertText = document.getElementById('alertText');
    const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value ?? '';

    const showAlert = (message, type = 'error') => {
        alertText.textContent = message;
        alertBox.classList.toggle('warn', type === 'warn');
        alertBox.hidden = false;
    };
    const hideAlert = () => { alertBox.hidden = true; };

    const setFieldError = (input, message) => {
        const field = input.closest('.field');
        field.classList.toggle('invalid', !!message);
        field.querySelector('.field-error').textContent = message || '';
        input.setAttribute('aria-invalid', message ? 'true' : 'false');
    };

    const shake = () => {
        card.classList.remove('shake');
        void card.offsetWidth; // animasyonu yeniden başlat
        card.classList.add('shake');
    };

    // Şifreyi göster / gizle
    eye.addEventListener('click', () => {
        const show = pw.type === 'password';
        pw.type = show ? 'text' : 'password';
        eye.setAttribute('aria-pressed', String(show));
        eye.setAttribute('aria-label', show ? 'Şifreyi gizle' : 'Şifreyi göster');
        pw.focus({ preventScroll: true });
    });

    // Caps Lock uyarısı
    const checkCaps = e => { if (e.getModifierState) caps.hidden = !e.getModifierState('CapsLock'); };
    pw.addEventListener('keydown', checkCaps);
    pw.addEventListener('keyup', checkCaps);
    pw.addEventListener('blur', () => { caps.hidden = true; });

    [user, pw].forEach(input => input.addEventListener('input', () => { setFieldError(input, ''); hideAlert(); }));

    const setLoading = loading => {
        btn.disabled = loading;
        btn.classList.toggle('loading', loading);
    };

    form.addEventListener('submit', async e => {
        e.preventDefault();
        hideAlert();

        const emailOrUserName = user.value.trim();
        const password = pw.value;
        let valid = true;
        if (!emailOrUserName) { setFieldError(user, 'Kullanıcı adı veya e-posta girin.'); valid = false; }
        if (!password) { setFieldError(pw, 'Şifrenizi girin.'); valid = false; }
        if (!valid) {
            shake();
            (emailOrUserName ? pw : user).focus();
            return;
        }

        setLoading(true);
        const returnUrl = form.dataset.returnUrl || '/admin-panel';

        try {
            const res = await fetch('/login?returnUrl=' + encodeURIComponent(returnUrl), {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'Content-Type': 'application/json',
                    'Accept': 'application/json',
                    'X-CSRF-TOKEN': token
                },
                body: JSON.stringify({ emailOrUserName, password, rememberMe: form.rememberMe.checked })
            });
            const data = await res.json().catch(() => ({}));

            if (res.ok) {
                btn.classList.remove('loading');
                btn.classList.add('success');
                btn.querySelector('.btn-label').textContent = 'Giriş başarılı';
                window.location.assign(data.redirectUrl || '/admin-panel');
                return;
            }

            pw.value = '';
            switch (res.status) {
                case 400:
                    showAlert(data.message || 'Oturum doğrulaması başarısız oldu. Sayfayı yenileyip tekrar deneyin.', 'warn');
                    break;
                case 423:
                    showAlert(data.message || 'Hesap geçici olarak kilitlendi.', 'warn');
                    break;
                case 429: {
                    const wait = res.headers.get('Retry-After');
                    showAlert((data.message || 'Çok fazla deneme yapıldı.') + (wait ? ` (${Math.ceil(wait / 60)} dk)` : ''), 'warn');
                    break;
                }
                default:
                    showAlert(data.message || 'Giriş başarısız. Bilgilerinizi kontrol edin.');
                    pw.closest('.field').classList.add('invalid');
            }
            shake();
            pw.focus();
        } catch {
            showAlert('Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.');
        } finally {
            if (!btn.classList.contains('success')) setLoading(false);
        }
    });
})();
