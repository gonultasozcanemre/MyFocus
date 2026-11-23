# MyFocus

ASP.NET Core MVC (.NET 10) + Entity Framework Core + SQL Server ile çok kullanıcılı görev (todo) uygulaması.

## Özellikler

- **Çok kullanıcı:** ASP.NET Core Identity ile kayıt, giriş, e-posta doğrulama, şifremi unuttum ve şifre değiştirme
- **Görevler:** Kategori (Özel, İş, Okul, Gündelik), öncelik (Öncelikli, Normal, Zamanı Var), durum (Yapılacak, Devam Ediyor, Tamamlandı), son tarih ve isteğe bağlı saat
- **Görünümler:** Tümü, Bugün, Gecikenler, Yaklaşanlar, Tamamlananlar; arama, filtre ve sıralama
- **Dashboard:** Özet kartlar, tamamlanma oranı, kategori grafiği, son 7 gün grafiği, önceliğe göre bekleyenler, bugünkü / geciken / yaklaşan görevler
- **Akşam hatırlatması:** Kullanıcının seçtiği saatte (varsayılan 20:00, Türkiye saati) tamamlanmamış ve geciken görevlerin özeti tek mail olarak gider. Günde en fazla bir kez gönderilir.

## Güvenlik

- Şifreler PBKDF2 ile hash'lenir, düz metin olarak saklanmaz.
- Şifre kuralı: en az 8 karakter; büyük harf, küçük harf ve rakam.
- 5 hatalı girişte hesap 15 dakika kilitlenir.
- Şifre sıfırlama ve doğrulama linkleri 1 saat geçerlidir.
- "Şifremi unuttum" ekranı, e-postanın kayıtlı olup olmadığını belli etmez.
- Her kullanıcı yalnızca kendi görevlerini görebilir.

## Kurulum

```powershell
dotnet ef database update
dotnet run --launch-profile https
```

Uygulama: https://localhost:7090

### Gmail ayarı (mail göndermek için)

1. Google hesabınızda **iki adımlı doğrulamayı** açın.
2. https://myaccount.google.com/apppasswords adresinden bir **uygulama şifresi** oluşturun (16 karakter).
3. Proje klasöründe şunları çalıştırın. Şifre User Secrets'ta, yani sadece sizin bilgisayarınızda saklanır, koda veya GitHub'a gitmez:

```powershell
dotnet user-secrets set "Smtp:UserName" "adresiniz@gmail.com"
dotnet user-secrets set "Smtp:Password" "uygulama-sifreniz"
```

Gmail ayarlanmadıysa mailler **gönderilmez**, içerikleri (doğrulama ve sıfırlama linkleri dahil) konsol loguna yazılır. Geliştirme sırasında linkleri oradan kopyalayabilirsiniz.

Ayarları kontrol etmek için: **Ayarlar → Test maili gönder**.

## Proje yapısı

```
Controllers/   Account, Dashboard, Tasks, Settings, Home
Data/          ApplicationDbContext (EF Core)
Models/        ApplicationUser, TodoTask, Enums
ViewModels/    Form ve sayfa modelleri
Services/      EmailSender (MailKit), DailyReminderService, EmailTemplates, Clock (Türkiye saati)
Views/         Razor görünümleri (Türkçe)
Migrations/    EF Core migration'ları
```
