# DSF — Format Sonrası Temel Kurulum & DNS Aracı

**Geliştirici:** İbrahim HD *(Google Antigravity ile geliştirilen açık kaynak başlangıç projesi)*

Format atılmış Windows 10/11 bilgisayarlarda günlük ihtiyaç duyulan temel sistem bileşenlerini ve programları tek ekrandan, resmi kaynaklardan (**Microsoft Winget** & resmi üretici bağlantıları) indirip sessizce kuran hafif ve açık kaynak Windows aracı.

## Neden Güvenli?
- **%100 Açık Kaynak:** Tüm kaynak kodu tek dosya olan [`Program.cs`](Program.cs) içindedir. İsteyen herkes kodu okuyabilir ve kendi bilgisayarında [`Derle.bat`](Derle.bat) ile kendisi derleyebilir.
- **Üçüncü Parti Site / Crack Yok:** Hiçbir program kırık veya güvenilmez sitelerden indirilmez; Windows'un kendi resmi paket yöneticisi `winget` aracılığıyla doğrudan Microsoft, Google, Mozilla, WinRAR vb. üreticilerin sunucularından indirilir.
- **Otomatik GitHub Actions Derlemesi:** Depodaki `.github/workflows/build.yml` üzerinden temiz Windows sunucusunda otomatik derlenebilir.

## Öne Çıkan Özellikler
- **Açılışta Donanım Özeti:** 64/32-bit mimari, İşlemci, RAM, Ekran Kartı ve Anakart modeli.
- **Tek Tık Hızlı DNS Değiştirici:** Google (`8.8.8.8`), Cloudflare (`1.1.1.1`), Yandex (`77.88.8.8`) ve Normal (Otomatik DHCP) sıfırlama.
- **Akıllı Küçükten Büyüğe Sıralama:** Küçük programlar ilk başta, Microsoft Office (~3.5 GB) en sonda kurulur.
- **8 Açılır-Kapanır Kategori (47 Program):** Temel Sistem Bileşenleri (C++ x86/x64, .NET 8, DirectX, WebView2, Java, Access Database Engine 32/64-bit), Arşiv & Donanım (WinRAR, Rufus, Everything, HWiNFO), Ofis & Ücretsiz PDF (Office, Notepad++, PDF24, PDFgear, Adobe Reader), Tarayıcılar & Mail (Chrome, Firefox, Opera, Maxthon, Thunderbird), Yardımcı Araçlar (Lightshot, FDM, PowerToys, ShareX, AnyDesk), Sohbet (WhatsApp, LINE, WeChat, imo), Yapay Zekâ (Qwen, Claude, Claude Code, ChatGPT, Codex, Antigravity, Grok Build, DeepSeek Harness) ve Android Emülatörler & Medya (BlueStacks, Google Play Games, MEmu, VLC, K-Lite Codec).

## SHA-256 Doğrulama Kodu (`v4.1`)
```text
09D2D7F5AD0E007D2BFFE0C6591895F3A93E51D32AB28A9C6AD272C9689046F6  DSF.exe
```
