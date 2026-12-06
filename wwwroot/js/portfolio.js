const $ = s => document.querySelector(s), $$ = s => [...document.querySelectorAll(s)];
const data = JSON.parse($('#portfolio-data')?.textContent || '{}');
const esc = s => String(s).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

$('#yr').textContent = new Date().getFullYear();

/* menu toggle + close + active link */
const menu = $('.menu'), burger = $('#burger');
burger?.addEventListener('click', () => {
    const open = menu.classList.toggle('open');
    burger.setAttribute('aria-expanded', open);
});
$$('.menu a').forEach(a => a.onclick = () => { menu.classList.remove('open'); burger?.setAttribute('aria-expanded', 'false'); });
const secs = $$('section');

/* typing */
const roles = (data.roles && data.roles.length) ? data.roles : [''];
let ri = 0, ci = 0, del = false;
(function t() {
    const w = roles[ri]; $('#type').textContent = w.slice(0, ci);
    if (!del && ci == w.length) { del = true; return setTimeout(t, 1600) }
    if (del && ci == 0) { del = false; ri = (ri + 1) % roles.length }
    ci += del ? -1 : 1; setTimeout(t, del ? 35 : 80)
})();

/* wires */
const wires = $$('[data-w]');
function onScroll() {
    const y = scrollY, h = innerHeight;
    $('#top').classList.toggle('show', y > 500);
    let cur = secs[0]; secs.forEach(s => { if (s.offsetTop - 120 <= y) cur = s });
    $$('.menu a').forEach(a => a.classList.toggle('on', a.hash == '#' + cur.id));
    wires.forEach(w => {
        const r = w.getBoundingClientRect();
        const p = Math.min(1, Math.max(0, (h * .75 - r.top) / r.height));
        const fg = w.querySelector('.fg'); fg.style.strokeDashoffset = 1 - p;
        let sp = w.querySelector('.spark');
        if (!sp) { sp = document.createElement('div'); sp.className = 'spark'; for (let k = 0; k < 9; k++) { const i = document.createElement('i'); i.style.setProperty('--a', (k * 40 - 160 + Math.random() * 25) + 'deg'); i.style.setProperty('--d', (k * 67 % 600) + 'ms'); sp.appendChild(i) } w.appendChild(sp) }
        const sv = w.querySelector('svg'), pt = fg.getPointAtLength(fg.getTotalLength() * p);
        sp.style.left = pt.x * sv.clientWidth / 44 + 'px'; sp.style.top = pt.y * sv.clientHeight / 400 + 'px'; sp.style.opacity = (p > 0.005 && p < 0.995) ? 1 : 0;
        w.querySelectorAll('.it').forEach((it, i, all) => it.classList.toggle('on', p > (i + .4) / all.length));
    });
}
addEventListener('scroll', onScroll, { passive: true }); onScroll();
$('#top').onclick = () => scrollTo({ top: 0, behavior: 'smooth' });

/* oscilloscope (kategoriler admin panelinden gelir) */
const cats = data.skills || [];
const cv = $('#wave');
if (cv && cats.length) {
    let cat = 0; const cx = cv.getContext('2d');
    const kn = $('#knobs');
    cats.forEach((c, i) => {
        const b = document.createElement('button');
        b.className = 'knob'; b.type = 'button';
        b.innerHTML = esc(c.channel) + '<span>' + esc(c.name) + '</span>';
        b.onclick = () => setCat(i); kn.appendChild(b)
    });
    function setCat(i) {
        cat = (i + cats.length) % cats.length;
        $$('.knob').forEach((k, j) => k.classList.toggle('on', j == cat));
        $('#sk').innerHTML = '<div class="ch">' + esc(cats[cat].channel + ' · ' + cats[cat].name) + '</div>' +
            cats[cat].items.map((s, j) => '<span style="animation-delay:' + j * 70 + 'ms">' + esc(s) + '</span>').join('')
    }
    $('#prev').onclick = () => setCat(cat - 1); $('#next').onclick = () => setCat(cat + 1); setCat(0);
    const wave = (type, t) => type == 'square' ? Math.sign(Math.sin(t)) * .8
        : type == 'triangle' ? (Math.asin(Math.sin(t)) * 2 / Math.PI)
        : type == 'complex' ? (Math.sin(t) + Math.sin(t * 3) / 3) * .8
        : Math.sin(t);
    let ph = 0;
    function draw() {
        const r = cv.getBoundingClientRect(), d = devicePixelRatio || 1;
        if (cv.width != r.width * d) { cv.width = r.width * d; cv.height = r.height * d }
        const W = cv.width, H = cv.height; cx.clearRect(0, 0, W, H); cx.lineWidth = 2 * d; cx.strokeStyle = '#00d4ff'; cx.shadowColor = '#00d4ff'; cx.shadowBlur = 10;
        cx.beginPath(); const f = (cat + 1) * 2.2;
        for (let x = 0; x <= W; x += 3) {
            const t = x / W * Math.PI * f + ph;
            const y = H * .78 + wave(cats[cat].wave, t) * H * .14; x ? cx.lineTo(x, y) : cx.moveTo(x, y)
        }
        cx.stroke(); ph += .05; requestAnimationFrame(draw)
    }
    draw();
}

/* projects filter (kartlar sunucuda oluşturulur) */
$('#filt').onclick = e => {
    const b = e.target.closest('button'); if (!b) return;
    $$('#filt button').forEach(x => x.classList.toggle('on', x == b));
    $$('#grid .card').forEach(c => c.classList.toggle('hide', b.dataset.f != 'all' && c.dataset.c != b.dataset.f))
};

/* terminal form: mesaj sunucuya kaydedilir, admin panelinden okunur */
const form = $('#form');
form.onsubmit = async e => {
    e.preventDefault();
    const o = $('#out'), btn = form.querySelector('button[type=submit]');
    const write = (lines, i = 0) => new Promise(res => {
        lines.forEach((l, k) => setTimeout(() => { o.textContent += (o.textContent ? '\n' : '') + l; if (k == lines.length - 1) res() }, (i + k) * 450));
    });
    const name = form.n.value.trim(), email = form.e.value.trim(), message = form.m.value.trim();
    o.textContent = '';
    if (name.length < 2 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) || message.length < 10) {
        o.textContent = '> hata: isim (en az 2), geçerli e-posta ve mesaj (en az 10 karakter) gerekli.';
        return;
    }
    btn.disabled = true;
    const anim = write(['> bağlantı kuruluyor...', '> paket hazırlanıyor...']);
    try {
        const res = await fetch('/contact', {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
                'Content-Type': 'application/json',
                'Accept': 'application/json',
                'X-CSRF-TOKEN': form.querySelector('input[name="__RequestVerificationToken"]')?.value || ''
            },
            body: JSON.stringify({ name, email, message, website: form.website.value })
        });
        const result = await res.json().catch(() => ({}));
        await anim;
        if (res.ok) {
            await write(['> gönderildi. Teşekkürler, ' + name + '!']);
            form.reset();
        } else {
            await write(['> hata: ' + (result.message || (res.status == 400 ? 'oturum süresi doldu, sayfayı yenileyin.' : 'mesaj gönderilemedi.'))]);
        }
    } catch {
        await anim;
        await write(['> hata: sunucuya ulaşılamadı.']);
    } finally {
        btn.disabled = false;
    }
};
