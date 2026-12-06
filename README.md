# PersonalEngineeringPortfolio

ASP.NET Core **.NET 10 MVC** ile geliştirilmiş, tüm içeriği admin panelinden yönetilebilen kişisel mühendislik portfolyo sitesi.

## Özellikler

- **Ana sayfa**: monitör/daktilo efekti, kablo animasyonlu zaman çizelgesi, osiloskop yetenek ekranı, filtrelenebilir projeler, terminal tarzı iletişim formu
- **Admin paneli** (`/admin-panel`): dashboard, site profili (logo/fotoğraf yükleme), unvanlar, menü, sosyal medya, eğitim, çalışma geçmişi, yetenek kanalları ve yetenekler, proje kategorileri ve projeler, uzmanlık alanları, gelen mesajlar, hesap & şifre yönetimi
- Her kayıt için ekleme / düzenleme / silme, **yayınla–gizle** ve **sıralama (yukarı/aşağı)**
- Responsive tasarım (mobilde açılır menü, tablolar kart görünümüne geçer)

## Kurulum (yerel)

1. PostgreSQL çalışıyor olmalı.
2. `.env.example` dosyasını `.env` olarak kopyalayıp değerleri doldurun.
3. Çalıştırın:

   ```bash
   dotnet run --launch-profile https
   ```

   Açılışta migration'lar uygulanır, veritabanında kullanıcı yoksa `.env`'deki bilgilerle ilk admin oluşturulur
   ve içerik boşsa örnek içerik eklenir.
4. `https://localhost:7248/login` adresinden giriş yapın.

## Güvenlik önlemleri

| Alan | Önlem |
|---|---|
| Kimlik doğrulama | JWT, JS'in erişemediği `HttpOnly` + `Secure` + `SameSite=Strict` cookie'de; 8 saat (beni hatırla: 7 gün) |
| Oturum iptali | Token içinde security stamp; şifre değişince tüm eski oturumlar anında geçersiz |
| Kaba kuvvet | 5 hatalı denemede 15 dk hesap kilidi + IP başına login rate limit (5 dk'da 10) |
| Kullanıcı tespiti | Tek tip hata mesajı ve sabit süreli şifre kontrolü (user enumeration / timing koruması) |
| Şifre politikası | En az 10 karakter, büyük/küçük harf, rakam, özel karakter |
| CSRF | Tüm POST isteklerinde antiforgery token (form + `X-CSRF-TOKEN` header) |
| XSS | Razor otomatik encode, sıkı **Content-Security-Policy** (`script-src 'self'`), inline script yok |
| Clickjacking & diğer | `X-Frame-Options: DENY`, `nosniff`, `Referrer-Policy`, `Permissions-Policy`, COOP/CORP, HSTS (prod) |
| Over-posting | Formlardan yalnızca beyaz listedeki alanlar bağlanır |
| Dosya yükleme | Yalnızca JPG/PNG/WEBP/GIF, uzantı + dosya imzası kontrolü, 5 MB sınır, rastgele dosya adı, path traversal koruması (SVG kabul edilmez) |
| Bağlantılar | Proje/sosyal medya adreslerinde yalnızca `http/https` (javascript: engellenir), dış linklerde `noopener noreferrer` |
| Open redirect | Login sonrası yalnızca `/admin-panel` altındaki yerel adreslere yönlendirme |
| İletişim formu | Rate limit (10 dk'da 3), honeypot bot tuzağı, uzunluk doğrulaması |
| Gizli bilgiler | Tüm sırlar `.env`'de (repo dışında); kodda sabit şifre yok |
| Arama motorları | Admin ve login sayfaları `noindex` + `robots.txt` |

> Bir reverse proxy (Nginx, Cloudflare vb.) arkasında yayınlarken rate limit'in gerçek istemci IP'sini görmesi için
> `ForwardedHeaders` middleware'i eklenmelidir.
