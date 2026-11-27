# Local Chat

TCP istemci-sunucu mimarisiyle aynı bilgisayar veya yerel ağ üzerinde mesajlaşma uygulaması. Tek çalıştırılabilir dosya hem sunucu hem istemci rolünü sunar.

**Ders:** YMH 219 - Nesne Tabanlı Programlama  
**Öğrenci:** Efecan Önal  
**Öğrenci numarası:** 250541093

## Teknolojiler

C# · .NET 10 · Windows Forms · Windows x64

Harici NuGet paketi gerektirmez.

## Kurulum ve çalıştırma

Windows 10/11 x64 ve .NET 10 SDK gerekir. Visual Studio kullanacaksan .NET 10 destekleyen bir sürümde **.NET masaüstü geliştirme** iş yükü kurulu olmalı.

```powershell
git clone https://github.com/efecan10/YMH219-ChatApp.git
cd YMH219-ChatApp
dotnet restore
dotnet build -c Release
dotnet run --project src/ChatApp/ChatApp.csproj -c Release
```

Visual Studio'da `YMH219-ChatApp.sln` dosyasını aç; `ChatApp` projesini başlangıç projesi seç ve F5 ile çalıştır. NuGet sürümleri `packages.lock.json` içinde sabitlenmiştir. `bin/`, `obj/` ve `.vs/` depoya dahil edilmez.

## Temel özellikler

- TcpListener / TcpClient ile gerçek TCP iletişimi
- Kullanıcı adıyla bağlantı
- Zaman damgalı gelen/giden mesajlar
- Bağlan, Gönder ve Bağlantıyı kes
- Sunucuda istemci adı ve bağlantı adresinin listelenmesi
- Birden fazla istemciye mesaj yayını
- Bağlantı hataları, zaman aşımı ve bağlantı kesilmesi geri bildirimi
- Sohbet geçmişini TXT kaydetme

## Kullanım

1. İlk pencerede portu seç (varsayılan 5219) ve Sunucu başlat düğmesine bas.
2. Aynı pencerede kullanıcı adını yaz; 127.0.0.1 adresine Bağlan.
3. Uygulamayı ikinci kez aç. Farklı kullanıcı adıyla aynı adres/porta bağlan.
4. Bir pencereden mesaj gönder; diğerinde zamanıyla görünür.
5. Yerel ağda istemcinin adres alanına sunucu bilgisayarın yerel IP adresini yaz. Güvenlik duvarında sunucu uygulamasına izin verilmesi gerekebilir.
6. Bağlantıyı kes istemciyi ayırır; Sunucu durdur tüm sunucu bağlantılarını kapatır.

## Nesne tabanlı tasarım

| Sınıf | Sorumluluk |
|---|---|
| `ChatConnection` | UTF-8 JSON satır protokolü, sınırlı okuma ve eşzamanlı gönderim kilidi. |
| `ChatServer` | İstemci kabulü, kullanıcı listesi ve mesaj yayını. |
| `ChatClient` | Bağlanma, mesaj gönderme ve asenkron alma döngüsü. |
| `MainForm` | Sunucu/istemci kontrolleri; BeginInvoke ile güvenli arayüz güncellemesi. |
| `StudioForm / Ui` | Ortak görünüm, durum bildirimi ve arayüz yardımcıları. |
| `SelfTests` | Donanıma bağlı olmayan temel davranışların doğrulanması. |

## Ekran görüntüleri

Gerçek Windows Forms arayüzünden uygulamanın ekran görüntüsü modu ile alınmıştır.

![Ana ekran](docs/screen-1.png)

![İkinci durum](docs/screen-2.png)

## Doğrulama

```powershell
powershell -ExecutionPolicy Bypass -File scripts/verify.ps1
```

Betik Release derlemesini ve `--self-test` kontrollerini çalıştırır. Sonuç `test-results.txt` dosyasına yazılır; başarısızlıkta sıfırdan farklı çıkış kodu döner. Doğrulama kapsamı ve ortamı [test raporunda](docs/TEST-REPORT.md) açıklanmıştır.

### Elle kontrol listesi

- [ ] İki pencereden karşılıklı Türkçe mesaj gönder.
- [ ] Sunucudaki istemci listesini kontrol et.
- [ ] Sunucuyu kapat ve istemci durumunun değiştiğini gör.
- [ ] Kapalı porta bağlanmayı dene; uygulama açık kalmalı.
- [ ] Aynı portta ikinci sunucu açmayı dene.
- [ ] Boş ve 2000 karakteri aşan mesaj sınırlarını kontrol et.

## Bilinen sınırlamalar / geliştirme notları

Ders amaçlı yerel ağ uygulamasıdır; TLS, kullanıcı doğrulaması ve internet sunucusu sertleştirmesi içermez. Kullanıcı adı en fazla 30, mesaj en fazla 2000 karakterdir. Sunucu, mesaj gönderen adını oturumdan belirler. Bağlantı 5 saniye, ilk kullanıcı tanıtımı 10 saniye ile sınırlıdır. Her pencere aynı anda bir sunucu ve bir istemci çalıştırabilir.

Kaynak kodda yorum satırı kullanılmamıştır. İşleyiş açıklamaları bu README ve [kod anlatım notlarında](docs/CODE-WALKTHROUGH.md) yer alır.

## Geliştirme geçmişi

Commitler çözüm iskeleti, temel işlevler, düzeltmeler ve teslim belgeleri aşamalarında oluşturulmuştur. Commit zamanları gerçek geliştirme zamanlarıdır.
