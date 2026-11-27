# Kod anlatım notları

## Başlangıç akışı

`Program.Main` Windows Forms altyapısını başlatır. Normal kullanımda `MainForm` gösterilir. `--self-test` işlev kontrollerini; `--screenshots docs` arayüzün iki durumunu üretir. Ekran görüntüsü modu üretim uygulamasının kendi kontrollerini çizer.

## Sorumluluklar

| Sınıf | Görev |
|---|---|
| `ChatConnection` | UTF-8 JSON satır protokolü, sınırlı okuma ve eşzamanlı gönderim kilidi. |
| `ChatServer` | İstemci kabulü, kullanıcı listesi ve mesaj yayını. |
| `ChatClient` | Bağlanma, mesaj gönderme ve asenkron alma döngüsü. |
| `MainForm` | Sunucu/istemci kontrolleri; BeginInvoke ile güvenli arayüz güncellemesi. |

## Açıklayabilmen gereken noktalar

- Formdaki olayların iş mantığına nasıl aktarıldığını göster.
- Durum alanlarını ve bu alanların hangi metotlarda değiştiğini açıkla.
- Hata yakalama ile kullanıcıya durum mesajı verme arasındaki ilişkiyi göster.
- `IDisposable` kaynakların neden kapatıldığını açıkla.
- `SelfTests.Run` içindeki bir kontrolü çalıştır ve hangi bozulmayı yakaladığını anlat.
- Küçük bir özellik değişikliği yapıp derlemeyi ve ilgili testi yeniden çalıştır.

## Gereksinim eşleştirmesi

- TcpListener / TcpClient ile gerçek TCP iletişimi
- Kullanıcı adıyla bağlantı
- Zaman damgalı gelen/giden mesajlar
- Bağlan, Gönder ve Bağlantıyı kes
- Sunucuda istemci adı ve bağlantı adresinin listelenmesi
- Birden fazla istemciye mesaj yayını
- Bağlantı hataları, zaman aşımı ve bağlantı kesilmesi geri bildirimi
- Sohbet geçmişini TXT kaydetme

Uygulamayı anlatmadan önce README'deki elle kontrol listesini kendi bilgisayarında uygula.
