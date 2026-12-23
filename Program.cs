using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("DSF")]
[assembly: AssemblyDescription("DSF — Cyberpunk Temalı Format Sonrası Kurulum ve DNS Aracı")]
[assembly: AssemblyCompany("İbrahim HD")]
[assembly: AssemblyProduct("DSF")]
[assembly: AssemblyCopyright("© 2026 İbrahim HD")]
[assembly: AssemblyVersion("4.1.0.0")]
[assembly: AssemblyFileVersion("4.1.0.0")]

namespace DSF
{
    public class AppItem
    {
        public string Category { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string WingetId { get; set; }
        public string Source { get; set; }
        public string DirectUrl { get; set; }
        public string DirectFileName { get; set; }
        public string BrowserUrl { get; set; }
        public string EmbeddedResourceName { get; set; }
        public string SilentArgs { get; set; }
        public int EstimatedSizeMB { get; set; }
        public bool DefaultChecked { get; set; }
        public CheckBox CheckBox { get; set; }
        public Label BadgeLabel { get; set; }

        public string SizeText
        {
            get
            {
                if (!string.IsNullOrEmpty(EmbeddedResourceName)) return "GÖMÜLÜ";
                if (!string.IsNullOrEmpty(BrowserUrl)) return "WEB LİNK";
                if (EstimatedSizeMB >= 1000) return string.Format("~{0:0.0} GB", EstimatedSizeMB / 1000.0);
                return string.Format("~{0} MB", EstimatedSizeMB);
            }
        }
    }

    public class CategorySection
    {
        public string Name { get; set; }
        public Color AccentColor { get; set; }
        public Button HeaderButton { get; set; }
        public FlowLayoutPanel ContentPanel { get; set; }
        public List<AppItem> Items { get; set; }
        public bool IsExpanded { get; set; }
    }

    public class HardwareInfo
    {
        public string Architecture { get; set; }
        public string Cpu { get; set; }
        public string Ram { get; set; }
        public string Gpu { get; set; }
        public string Motherboard { get; set; }
    }

    public class MainForm : Form
    {
        private static readonly CultureInfo TrCulture = new CultureInfo("tr-TR");
        // Cyberpunk 2077 / Synthwave Renk Paleti
        private static readonly Color BgDark = Color.FromArgb(9, 10, 20);
        private static readonly Color BgPanel = Color.FromArgb(16, 19, 36);
        private static readonly Color BgCard = Color.FromArgb(22, 26, 48);
        private static readonly Color BgHeader = Color.FromArgb(12, 13, 28);
        private static readonly Color BorderNeon = Color.FromArgb(46, 54, 92);
        private static readonly Color NeonCyan = Color.FromArgb(0, 240, 255);
        private static readonly Color NeonPink = Color.FromArgb(255, 0, 127);
        private static readonly Color NeonGreen = Color.FromArgb(0, 255, 156);
        private static readonly Color NeonPurple = Color.FromArgb(168, 85, 247);
        private static readonly Color NeonYellow = Color.FromArgb(250, 204, 21);
        private static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        private static readonly Color TextMuted = Color.FromArgb(148, 163, 184);

        private readonly List<AppItem> _apps = new List<AppItem>();
        private readonly List<CategorySection> _sections = new List<CategorySection>();
        private AppItem _winrarItem;
        private FlowLayoutPanel _listPanel;
        private TextBox _logBox;
        private ProgressBar _progressBar;
        private Label _statusLabel;
        private Label _stepDetailLabel;
        private Label _countLabel;
        private Label _hwLine1;
        private Label _hwLine2;
        private Button _btnInstall;
        private Button _btnCancel;
        private Button _btnWinrarQuick;
        private Button _btnDefaults;
        private Button _btnSelectAll;
        private Button _btnClearAll;
        private Button _btnExpandAll;
        private Button _btnCollapseAll;
        private readonly List<Button> _dnsButtons = new List<Button>();
        private CancellationTokenSource _cts;
        private bool _isRunning;

        public MainForm()
        {
            Text = "DSF v4.1 // CYBERPUNK KURULUM & DNS ARACI";
            Size = new Size(1020, 840);
            MinimumSize = new Size(900, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            try
            {
                var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) Icon = exeIcon;
            }
            catch { }

            InitAppCatalog();
            BuildUi();
            UpdateSelectedCount();
            Shown += MainForm_Shown;
        }

        private void InitAppCatalog()
        {
            _winrarItem = new AppItem
            {
                Category = "Arşiv, Dosya ve Donanım",
                Name = "WinRAR Türkçe",
                Description = "RAR / ZIP sıkıştırma ve açma aracı (resmi Winget kaynağı)",
                EmbeddedResourceName = "DSF.winrar_setup.exe",
                DirectFileName = "winrar-x64-723tr.exe",
                SilentArgs = "/S",
                EstimatedSizeMB = 0,
                DefaultChecked = true
            };

            _apps.AddRange(new[]
            {
                // 1. Temel Sistem Bileşenleri
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Visual C++ (x86 / 32-bit)", Description = "32-bit programların DLL hatası vermemesi için gerekli", WingetId = "Microsoft.VCRedist.2015+.x86", Source = "winget", EstimatedSizeMB = 14, DefaultChecked = true },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Visual C++ (x64 / 64-bit)", Description = "64-bit program ve oyunların temel çalışma kütüphanesi", WingetId = "Microsoft.VCRedist.2015+.x64", Source = "winget", EstimatedSizeMB = 24, DefaultChecked = true },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = ".NET 8 Masaüstü Altyapısı", Description = "Modern Windows masaüstü uygulamaları için gerekli", WingetId = "Microsoft.DotNet.DesktopRuntime.8", Source = "winget", EstimatedSizeMB = 55, DefaultChecked = true },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "DirectX Temel Bileşenleri", Description = "Video, grafik ve oyun araçları için DirectX paketleri", WingetId = "Microsoft.DirectX", Source = "winget", EstimatedSizeMB = 95, DefaultChecked = true },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Microsoft Edge WebView2", Description = "Modern uygulamaların dahili arayüzlerini açması için", WingetId = "Microsoft.EdgeWebView2Runtime", Source = "winget", EstimatedSizeMB = 160, DefaultChecked = true },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Java Çalışma Zamanı (JRE 21)", Description = "e-İmza, UYAP ve Java tabanlı araçlar için (opsiyonel)", WingetId = "EclipseAdoptium.Temurin.21.JRE", Source = "winget", EstimatedSizeMB = 45, DefaultChecked = false },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Access Database Engine (32-bit)", Description = "Resmi tam paket (accessdatabaseengine.exe — güvenlik yaması değil)", DirectUrl = "https://download.microsoft.com/download/3/5/c/35c84c36-661a-44e6-9324-8786b8dbe231/accessdatabaseengine.exe", DirectFileName = "accessdatabaseengine.exe", SilentArgs = "/quiet", EstimatedSizeMB = 78, DefaultChecked = false },
                new AppItem { Category = "Temel Sistem Bileşenleri", Name = "Access Database Engine (64-bit)", Description = "Resmi tam paket (accessdatabaseengine_X64.exe — güvenlik yaması değil)", DirectUrl = "https://download.microsoft.com/download/3/5/c/35c84c36-661a-44e6-9324-8786b8dbe231/accessdatabaseengine_X64.exe", DirectFileName = "accessdatabaseengine_X64.exe", SilentArgs = "/quiet", EstimatedSizeMB = 80, DefaultChecked = false },

                // 2. Arşiv, Dosya ve Donanım
                _winrarItem,
                new AppItem { Category = "Arşiv, Dosya ve Donanım", Name = "Rufus", Description = "Önyüklenebilir Windows / ISO USB belleği hazırlama aracı", WingetId = "Rufus.Rufus", Source = "winget", EstimatedSizeMB = 2, DefaultChecked = true },
                new AppItem { Category = "Arşiv, Dosya ve Donanım", Name = "Everything", Description = "Bilgisayardaki tüm dosyaları saliseler içinde bulur", WingetId = "voidtools.Everything", Source = "winget", EstimatedSizeMB = 2, DefaultChecked = true },
                new AppItem { Category = "Arşiv, Dosya ve Donanım", Name = "7-Zip", Description = "Ücretsiz ve çok hızlı dosya arşivleyici (opsiyonel)", WingetId = "7zip.7zip", Source = "winget", EstimatedSizeMB = 2, DefaultChecked = false },
                new AppItem { Category = "Arşiv, Dosya ve Donanım", Name = "HWiNFO", Description = "Detaylı donanım bilgisi, sıcaklık ve sistem sensör takibi", WingetId = "REALiX.HWiNFO", Source = "winget", EstimatedSizeMB = 14, DefaultChecked = true },

                // 3. Ofis, Metin ve PDF
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "Notepad++", Description = "Hızlı ve gelişmiş metin / kod düzenleyici", WingetId = "Notepad++.Notepad++", Source = "winget", EstimatedSizeMB = 5, DefaultChecked = true },
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "SumatraPDF", Description = "Ultra hafif, anında açılan PDF okuyucu (opsiyonel)", WingetId = "SumatraPDF.SumatraPDF", Source = "winget", EstimatedSizeMB = 12, DefaultChecked = false },
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "PDF24 Creator (Ücretsiz Düzenleyici)", Description = "%100 ücretsiz, Türkçe PDF birleştirme, bölme, düzenleme ve sıkıştırma", WingetId = "geeksoftwareGmbH.PDF24Creator", Source = "winget", EstimatedSizeMB = 220, DefaultChecked = true },
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "PDFgear (Ücretsiz Düzenleyici)", Description = "Modern ücretsiz PDF düzenleme, dönüştürme ve imzalama aracı (opsiyonel)", WingetId = "PDFgear.PDFgear", Source = "winget", EstimatedSizeMB = 160, DefaultChecked = false },
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "Adobe Acrobat Reader (64-bit)", Description = "Standart PDF görüntüleyici ve yazdırıcı", WingetId = "Adobe.Acrobat.Reader.64-bit", Source = "winget", EstimatedSizeMB = 380, DefaultChecked = true },
                new AppItem { Category = "Ofis, Metin ve PDF", Name = "Microsoft Office (365)", Description = "Word, Excel, PowerPoint, Outlook — büyük boyutlu olduğu için EN SON kurulur", WingetId = "Microsoft.Office", Source = "winget", EstimatedSizeMB = 3500, DefaultChecked = true },

                // 4. Tarayıcılar ve Mail
                new AppItem { Category = "Tarayıcılar ve Mail", Name = "Mozilla Thunderbird", Description = "Ücretsiz, güçlü ve reklamsız masaüstü e-posta istemcisi", WingetId = "Mozilla.Thunderbird", Source = "winget", EstimatedSizeMB = 65, DefaultChecked = true },
                new AppItem { Category = "Tarayıcılar ve Mail", Name = "Mozilla Firefox", Description = "Gizlilik odaklı hızlı Mozilla web tarayıcısı", WingetId = "Mozilla.Firefox", Source = "winget", EstimatedSizeMB = 68, DefaultChecked = false },
                new AppItem { Category = "Tarayıcılar ve Mail", Name = "Google Chrome", Description = "En popüler ve hızlı web tarayıcısı", WingetId = "Google.Chrome", Source = "winget", EstimatedSizeMB = 110, DefaultChecked = true },
                new AppItem { Category = "Tarayıcılar ve Mail", Name = "Opera Browser", Description = "Dahili reklam engelleyici ve yan menülü güncel Opera", WingetId = "Opera.Opera", Source = "winget", EstimatedSizeMB = 115, DefaultChecked = false },
                new AppItem { Category = "Tarayıcılar ve Mail", Name = "Maxthon Browser", Description = "Bulut senkronlu hafif ve hızlı Maxthon tarayıcı", WingetId = "Maxthon.Maxthon", Source = "winget", EstimatedSizeMB = 110, DefaultChecked = false },

                // 5. Ekran Görüntüsü, İndirme ve Yardımcı
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "Lightshot", Description = "Pratik ekran görüntüsü alma ve hızlı düzenleme", WingetId = "Skillbrains.Lightshot", Source = "winget", EstimatedSizeMB = 3, DefaultChecked = true },
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "AnyDesk", Description = "Hızlı uzaktan masaüstü bağlantısı (opsiyonel)", WingetId = "AnyDesk.AnyDesk", Source = "winget", EstimatedSizeMB = 6, DefaultChecked = false },
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "Free Download Manager (FDM)", Description = "IDM'in en popüler ücretsiz ve reklamsız indirme yöneticisi alternatifi", WingetId = "SoftDeluxe.FreeDownloadManager", Source = "winget", EstimatedSizeMB = 50, DefaultChecked = true },
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "ShareX", Description = "Gelişmiş ekran görüntüsü, GIF ve video yakalama (opsiyonel)", WingetId = "ShareX.ShareX", Source = "winget", EstimatedSizeMB = 120, DefaultChecked = false },
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "Microsoft PowerToys", Description = "Pencere bölme, ekrandan metin kopyalama, resim boyutlandırma", WingetId = "Microsoft.PowerToys", Source = "winget", EstimatedSizeMB = 250, DefaultChecked = true },
                new AppItem { Category = "Ekran Görüntüsü, İndirme ve Yardımcı", Name = "Google Drive", Description = "Bulut dosya senkronizasyonu (opsiyonel)", WingetId = "Google.GoogleDrive", Source = "winget", EstimatedSizeMB = 350, DefaultChecked = false },

                // 6. Sohbet ve İletişim
                new AppItem { Category = "Sohbet ve İletişim", Name = "WhatsApp Desktop", Description = "Resmi masaüstü WhatsApp uygulaması", WingetId = "9NKSQGP7F2NH", Source = "msstore", EstimatedSizeMB = 150, DefaultChecked = true },
                new AppItem { Category = "Sohbet ve İletişim", Name = "LINE Desktop", Description = "Resmi LINE masaüstü mesajlaşma uygulaması", WingetId = "XPFCC4CD725961", Source = "msstore", EstimatedSizeMB = 130, DefaultChecked = false },
                new AppItem { Category = "Sohbet ve İletişim", Name = "WeChat", Description = "Resmi WeChat masaüstü uygulaması", WingetId = "Tencent.WeChat", Source = "winget", EstimatedSizeMB = 220, DefaultChecked = false },
                new AppItem { Category = "Sohbet ve İletişim", Name = "imo Messenger Desktop", Description = "Resmi imo görüntülü görüşme ve sohbet uygulaması", WingetId = "XPFD8TKWZDH43M", Source = "msstore", EstimatedSizeMB = 90, DefaultChecked = false },

                // 7. Yapay Zekâ (AI) Masaüstü & Kodlama
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Claude Code (Anthropic)", Description = "Anthropic Claude terminal/kodlama asistanı", WingetId = "Anthropic.ClaudeCode", Source = "winget", EstimatedSizeMB = 35, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Codex CLI (OpenAI)", Description = "OpenAI Codex yerel geliştirme asistanı", WingetId = "OpenAI.Codex", Source = "winget", EstimatedSizeMB = 40, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Grok Build CLI (xAI)", Description = "xAI Grok Build geliştirici ve kodlama aracı", WingetId = "xAI.GrokBuild", Source = "winget", EstimatedSizeMB = 40, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Qwen Desktop", Description = "Alibaba Qwen resmi Windows masaüstü uygulaması", WingetId = "Alibaba.Qwen", Source = "winget", EstimatedSizeMB = 119, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Claude Desktop", Description = "Anthropic Claude resmi Windows masaüstü uygulaması", WingetId = "Anthropic.Claude", Source = "winget", EstimatedSizeMB = 120, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "ChatGPT Desktop", Description = "OpenAI ChatGPT resmi Windows masaüstü uygulaması", WingetId = "OpenAI.ChatGPT", Source = "winget", EstimatedSizeMB = 140, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "Google Antigravity", Description = "Google Antigravity yapay zekâ geliştirme platformu", WingetId = "Google.Antigravity", Source = "winget", EstimatedSizeMB = 220, DefaultChecked = false },
                new AppItem { Category = "Yapay Zekâ (AI) Masaüstü & Kodlama", Name = "DeepSeek Harness", Description = "DeepSeek resmi açık kaynak ajan (dsh) masaüstü uygulaması", WingetId = "DeepSeek.DeepSeekHarnessDesktop", Source = "winget", EstimatedSizeMB = 298, DefaultChecked = false },

                // 8. Android Emülatörler & Medya
                new AppItem { Category = "Android Emülatörler & Medya", Name = "VLC Media Player", Description = "Tüm video ve ses formatlarını sorunsuz açan oynatıcı", WingetId = "VideoLAN.VLC", Source = "winget", EstimatedSizeMB = 45, DefaultChecked = true },
                new AppItem { Category = "Android Emülatörler & Medya", Name = "K-Lite Codec Pack Full", Description = "Eksiksiz ses ve video çözücü (codec) paketi", WingetId = "CodecGuide.K-LiteCodecPack.Full", Source = "winget", EstimatedSizeMB = 65, DefaultChecked = true },
                new AppItem { Category = "Android Emülatörler & Medya", Name = "Google Play Games (PC)", Description = "Google'ın resmi Android oyun emülatörü (BlueStacks alternatifi)", WingetId = "Google.PlayGames", Source = "winget", EstimatedSizeMB = 260, DefaultChecked = false },
                new AppItem { Category = "Android Emülatörler & Medya", Name = "BlueStacks", Description = "En popüler Android oyun ve uygulama emülatörü", WingetId = "BlueStack.BlueStacks", Source = "winget", EstimatedSizeMB = 650, DefaultChecked = false },
                new AppItem { Category = "Android Emülatörler & Medya", Name = "MEmu Play (Resmi İndirme Sayfası)", Description = "Hafif Android oyun emülatörü — resmi indirme sayfasını tarayıcıda açar", BrowserUrl = "https://www.memuplay.com/download-memu-on-pc.html", EstimatedSizeMB = 5, DefaultChecked = false }
            });
        }

        private void BuildUi()
        {
            // 1. CYBERPUNK ÜST BAŞLIK BANDI
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = BgHeader,
                Padding = new Padding(20, 10, 20, 10)
            };
            header.Paint += (s, e) =>
            {
                using (var pen1 = new Pen(NeonCyan, 2))
                    e.Graphics.DrawLine(pen1, 0, header.Height - 2, header.Width / 2, header.Height - 2);
                using (var pen2 = new Pen(NeonPink, 2))
                    e.Graphics.DrawLine(pen2, header.Width / 2, header.Height - 2, header.Width, header.Height - 2);
            };

            var titleLbl = new Label
            {
                Text = "DSF // FORMAT SONRASI KURULUM MERKEZİ",
                ForeColor = NeonCyan,
                Font = new Font("Segoe UI", 14.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 11)
            };

            var subLbl = new Label
            {
                Text = "Kategorilere tıklayarak programları seçin — küçükten büyüğe otomatik sıralı kurulum + gömülü WinRAR + tek tık DNS.",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.9f),
                AutoSize = true,
                Location = new Point(22, 43)
            };

            var authorLbl = new Label
            {
                Text = "İbrahim HD",
                ForeColor = NeonPink,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                AutoSize = false,
                Dock = DockStyle.Right,
                Width = 140,
                Padding = new Padding(0, 6, 6, 0),
                TextAlign = ContentAlignment.TopRight
            };

            header.Controls.Add(titleLbl);
            header.Controls.Add(subLbl);
            header.Controls.Add(authorLbl);

            // 2. DONANIM ÖZETİ ŞERİDİ (CYBERPUNK)
            var hwPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = BgPanel,
                Padding = new Padding(18, 5, 18, 5)
            };
            hwPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderNeon))
                    e.Graphics.DrawLine(pen, 0, hwPanel.Height - 1, hwPanel.Width, hwPanel.Height - 1);
            };

            _hwLine1 = new Label
            {
                Text = "DONANIM TARANIYOR (Mimari, İşlemci, RAM)...",
                ForeColor = NeonGreen,
                Font = new Font("Consolas", 9f, FontStyle.Bold),
                AutoSize = false,
                Location = new Point(18, 5),
                Size = new Size(960, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _hwLine2 = new Label
            {
                Text = "Ekran kartı ve anakart bilgileri okunuyor...",
                ForeColor = Color.FromArgb(196, 181, 253),
                Font = new Font("Consolas", 8.7f),
                AutoSize = false,
                Location = new Point(18, 24),
                Size = new Size(960, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            hwPanel.Controls.Add(_hwLine1);
            hwPanel.Controls.Add(_hwLine2);

            // 3. TEK TIK DNS DEĞİŞTİRİCİ ŞERİDİ
            var dnsPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.FromArgb(14, 16, 32),
                Padding = new Padding(16, 6, 16, 6)
            };
            dnsPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderNeon))
                    e.Graphics.DrawLine(pen, 0, dnsPanel.Height - 1, dnsPanel.Width, dnsPanel.Height - 1);
            };

            var dnsTitle = new Label
            {
                Text = "HIZLI DNS:",
                ForeColor = NeonYellow,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            var btnDnsGoogle = CreateCyberButton("Google (8.8.8.8)", 98, 134, Color.FromArgb(20, 42, 66), NeonCyan);
            btnDnsGoogle.Click += (s, e) => ApplyDnsAsync("Google DNS", "8.8.8.8", "8.8.4.4");

            var btnDnsCloudflare = CreateCyberButton("Cloudflare (1.1.1.1)", 238, 152, Color.FromArgb(28, 30, 62), Color.FromArgb(251, 146, 60));
            btnDnsCloudflare.Click += (s, e) => ApplyDnsAsync("Cloudflare DNS (En Hızlı)", "1.1.1.1", "1.0.0.1");

            var btnDnsYandex = CreateCyberButton("Yandex (77.88.8.8)", 396, 144, Color.FromArgb(46, 22, 40), NeonPink);
            btnDnsYandex.Click += (s, e) => ApplyDnsAsync("Yandex DNS", "77.88.8.8", "77.88.8.1");

            var btnDnsReset = CreateCyberButton("Normal (Otomatik DNS)", 546, 166, Color.FromArgb(16, 44, 38), NeonGreen);
            btnDnsReset.Click += (s, e) => ApplyDnsAsync("Otomatik (DHCP)", null, null);

            _dnsButtons.AddRange(new[] { btnDnsGoogle, btnDnsCloudflare, btnDnsYandex, btnDnsReset });
            dnsPanel.Controls.AddRange(new Control[] { dnsTitle, btnDnsGoogle, btnDnsCloudflare, btnDnsYandex, btnDnsReset });

            // 4. ARAÇ ÇUBUĞU (SEÇİM + AKORDEON + GÖMÜLÜ WINRAR)
            var toolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = BgPanel,
                Padding = new Padding(16, 7, 16, 7)
            };
            toolbar.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderNeon))
                    e.Graphics.DrawLine(pen, 0, toolbar.Height - 1, toolbar.Width, toolbar.Height - 1);
            };

            _btnDefaults = CreateCyberButton("Temel Paket", 16, 94, BgCard, NeonCyan);
            _btnDefaults.Click += (s, e) => SetChecks(a => a.DefaultChecked);

            _btnSelectAll = CreateCyberButton("Tümünü Seç", 116, 92, BgCard, TextPrimary);
            _btnSelectAll.Click += (s, e) => SetChecks(a => true);

            _btnClearAll = CreateCyberButton("Temizle", 214, 74, BgCard, NeonPink);
            _btnClearAll.Click += (s, e) => SetChecks(a => false);

            _btnExpandAll = CreateCyberButton("Menüleri Aç", 296, 94, BgCard, NeonYellow);
            _btnExpandAll.Click += (s, e) => ToggleAllSections(true);

            _btnCollapseAll = CreateCyberButton("Daralt", 396, 68, BgCard, TextMuted);
            _btnCollapseAll.Click += (s, e) => ToggleAllSections(false);

            _btnWinrarQuick = CreateCyberButton("WinRAR Hızlı Kur (Gömülü)", 474, 186, Color.FromArgb(62, 24, 112), Color.White);
            _btnWinrarQuick.FlatAppearance.BorderColor = NeonPurple;
            _btnWinrarQuick.Click += BtnWinrarQuick_Click;

            _countLabel = new Label
            {
                AutoSize = true,
                ForeColor = NeonCyan,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(672, 13)
            };

            toolbar.Controls.AddRange(new Control[] { _btnDefaults, _btnSelectAll, _btnClearAll, _btnExpandAll, _btnCollapseAll, _btnWinrarQuick, _countLabel });

            // 5. ALT PANEL (KURULUM BUTONU + CANLI İLERLEYİŞ + TÜRKÇE GÜNLÜK)
            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 232,
                BackColor = BgPanel,
                Padding = new Padding(16, 10, 16, 12)
            };
            bottomPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(NeonPink, 1))
                    e.Graphics.DrawLine(pen, 0, 0, bottomPanel.Width, 0);
            };

            var actionRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44
            };

            _btnInstall = new Button
            {
                Text = "SEÇİLENLERİ İNDİR VE KUR",
                BackColor = NeonGreen,
                ForeColor = Color.FromArgb(9, 10, 20),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.8f, FontStyle.Bold),
                Size = new Size(234, 36),
                Location = new Point(0, 3),
                Cursor = Cursors.Hand
            };
            _btnInstall.FlatAppearance.BorderSize = 0;
            _btnInstall.Click += BtnInstall_Click;

            _btnCancel = new Button
            {
                Text = "DURDUR",
                BackColor = NeonPink,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Size = new Size(88, 36),
                Location = new Point(242, 3),
                Enabled = false,
                Cursor = Cursors.Hand
            };
            _btnCancel.FlatAppearance.BorderSize = 0;
            _btnCancel.Click += (s, e) =>
            {
                if (_cts != null && !_cts.IsCancellationRequested)
                {
                    _cts.Cancel();
                    AppendLog("Durdurma isteği alındı. Şu anki işlem sonlandırılıyor...");
                }
            };

            _statusLabel = new Label
            {
                Text = "Hazır. Kategori başlıklarına tıklayarak program seçebilirsiniz.",
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI", 9.4f, FontStyle.Bold),
                AutoSize = false,
                Location = new Point(344, 3),
                Size = new Size(620, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            _stepDetailLabel = new Label
            {
                Text = "Temel programlar hazır seçilidir; istediğinizi çıkarıp ekleyebilirsiniz. Küçükten büyüğe kurulur.",
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.6f),
                AutoSize = false,
                Location = new Point(344, 22),
                Size = new Size(620, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            actionRow.Controls.AddRange(new Control[] { _btnInstall, _btnCancel, _statusLabel, _stepDetailLabel });

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 14,
                Style = ProgressBarStyle.Continuous
            };

            var logHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Text = "TÜRKÇE İŞLEM GÜNLÜĞÜ // CANLI DURUM",
                ForeColor = NeonCyan,
                Font = new Font("Consolas", 8.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 4, 0, 2)
            };

            _logBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = BgDark,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Consolas", 8.9f),
                BorderStyle = BorderStyle.FixedSingle
            };

            bottomPanel.Controls.Add(_logBox);
            bottomPanel.Controls.Add(logHeader);
            bottomPanel.Controls.Add(_progressBar);
            bottomPanel.Controls.Add(actionRow);

            // 6. ORTA AÇILIR-KAPANIR (AKORDEON) KATEGORİ MENÜSÜ
            _listPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(16, 10, 16, 12),
                BackColor = BgDark
            };
            _listPanel.SizeChanged += (s, e) => AdjustItemWidths();

            var accentCycle = new[] { NeonCyan, NeonPink, NeonGreen, NeonPurple, NeonYellow, NeonCyan, NeonPink, NeonGreen };
            var grouped = _apps.GroupBy(a => a.Category).ToList();

            for (int gIdx = 0; gIdx < grouped.Count; gIdx++)
            {
                var grp = grouped[gIdx];
                Color accent = accentCycle[gIdx % accentCycle.Length];
                bool startExpanded = (gIdx < 2); // İlk 2 temel kategori açık başlar; diğerleri tek tıkla açılır

                var section = new CategorySection
                {
                    Name = grp.Key,
                    AccentColor = accent,
                    Items = grp.ToList(),
                    IsExpanded = startExpanded
                };

                var hdrBtn = new Button
                {
                    Width = 940,
                    Height = 38,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = BgPanel,
                    ForeColor = accent,
                    Font = new Font("Segoe UI", 9.6f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(12, 0, 12, 0),
                    Margin = new Padding(0, gIdx == 0 ? 2 : 8, 0, 2),
                    Cursor = Cursors.Hand,
                    Tag = "cat-header"
                };
                hdrBtn.FlatAppearance.BorderColor = BorderNeon;
                hdrBtn.FlatAppearance.MouseOverBackColor = Color.FromArgb(28, 32, 62);
                section.HeaderButton = hdrBtn;

                var contentPanel = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Width = 940,
                    Margin = new Padding(0, 0, 0, 2),
                    Padding = new Padding(8, 2, 0, 4),
                    BackColor = BgDark,
                    Visible = startExpanded,
                    Tag = "cat-body"
                };
                section.ContentPanel = contentPanel;

                foreach (var app in section.Items)
                {
                    var row = new Panel
                    {
                        Height = 35,
                        Width = 924,
                        BackColor = BgCard,
                        Margin = new Padding(0, 2, 0, 2),
                        Padding = new Padding(8, 5, 10, 5),
                        Tag = "app-row"
                    };

                    var cb = new CheckBox
                    {
                        Text = app.Name,
                        Checked = app.DefaultChecked,
                        AutoSize = false,
                        Width = 270,
                        Height = 24,
                        Location = new Point(10, 5),
                        Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                        ForeColor = TextPrimary,
                        Cursor = Cursors.Hand
                    };
                    cb.CheckedChanged += (s, e) => UpdateSelectedCount();
                    app.CheckBox = cb;

                    bool isEmbedded = !string.IsNullOrEmpty(app.EmbeddedResourceName);
                    bool isWeb = !string.IsNullOrEmpty(app.BrowserUrl);
                    var sizeLbl = new Label
                    {
                        Text = app.SizeText,
                        AutoSize = false,
                        Location = new Point(284, 7),
                        Width = 70,
                        Height = 20,
                        ForeColor = isEmbedded ? NeonPurple : (isWeb ? NeonYellow : NeonCyan),
                        Font = new Font("Consolas", 8.2f, FontStyle.Bold),
                        TextAlign = ContentAlignment.MiddleCenter,
                        BackColor = Color.FromArgb(14, 17, 34)
                    };

                    var descLbl = new Label
                    {
                        Text = app.Description,
                        AutoSize = false,
                        Location = new Point(362, 7),
                        Width = 445,
                        Height = 20,
                        ForeColor = TextMuted,
                        Font = new Font("Segoe UI", 8.6f),
                        Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                        Cursor = Cursors.Hand
                    };
                    descLbl.Click += (s, e) => { if (!_isRunning) cb.Checked = !cb.Checked; };

                    var badgeLbl = new Label
                    {
                        Text = "",
                        AutoSize = false,
                        Width = 104,
                        Height = 22,
                        Dock = DockStyle.Right,
                        TextAlign = ContentAlignment.MiddleRight,
                        Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                        ForeColor = TextMuted
                    };
                    app.BadgeLabel = badgeLbl;

                    row.Controls.Add(cb);
                    row.Controls.Add(sizeLbl);
                    row.Controls.Add(descLbl);
                    row.Controls.Add(badgeLbl);
                    contentPanel.Controls.Add(row);
                }

                hdrBtn.Click += (s, e) =>
                {
                    section.IsExpanded = !section.IsExpanded;
                    section.ContentPanel.Visible = section.IsExpanded;
                    UpdateSectionHeaderText(section);
                };

                _sections.Add(section);
                _listPanel.Controls.Add(hdrBtn);
                _listPanel.Controls.Add(contentPanel);
            }

            Controls.Add(_listPanel);
            Controls.Add(bottomPanel);
            Controls.Add(toolbar);
            Controls.Add(dnsPanel);
            Controls.Add(hwPanel);
            Controls.Add(header);
        }

        private Button CreateCyberButton(string text, int x, int w, Color bg, Color fg)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, 7),
                Size = new Size(w, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = fg,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = BorderNeon;
            return btn;
        }

        private void UpdateSectionHeaderText(CategorySection sec)
        {
            int selCount = sec.Items.Count(i => i.CheckBox != null && i.CheckBox.Checked);
            string arrow = sec.IsExpanded ? "▼" : "▶";
            sec.HeaderButton.Text = string.Format("{0}  {1}   [{2} / {3} seçili]",
                arrow, sec.Name.ToUpper(TrCulture), selCount, sec.Items.Count);
        }

        private void ToggleAllSections(bool expand)
        {
            _listPanel.SuspendLayout();
            foreach (var sec in _sections)
            {
                sec.IsExpanded = expand;
                sec.ContentPanel.Visible = expand;
                UpdateSectionHeaderText(sec);
            }
            _listPanel.ResumeLayout();
        }

        private void AdjustItemWidths()
        {
            int targetW = Math.Max(800, _listPanel.ClientSize.Width - 40);
            foreach (var sec in _sections)
            {
                sec.HeaderButton.Width = targetW;
                sec.ContentPanel.Width = targetW;
                foreach (Control c in sec.ContentPanel.Controls)
                {
                    if (c is Panel && Equals(c.Tag, "app-row"))
                        c.Width = targetW - 14;
                }
            }
        }

        private void SetChecks(Func<AppItem, bool> predicate)
        {
            if (_isRunning) return;
            foreach (var app in _apps)
                app.CheckBox.Checked = predicate(app);
            UpdateSelectedCount();
        }

        private void UpdateSelectedCount()
        {
            var sel = _apps.Where(a => a.CheckBox != null && a.CheckBox.Checked).ToList();
            int totalMb = sel.Sum(a => a.EstimatedSizeMB);
            string totalTxt = totalMb >= 1000
                ? string.Format("~{0:0.0} GB", totalMb / 1000.0)
                : string.Format("~{0} MB", totalMb);
            _countLabel.Text = string.Format("Seçili: {0} / {1} ({2})", sel.Count, _apps.Count, totalTxt);
            foreach (var sec in _sections)
                UpdateSectionHeaderText(sec);
        }

        private async void ApplyDnsAsync(string label, string primary, string secondary)
        {
            if (_isRunning) return;
            AppendLog("------------------------------------------------------------------------");
            if (primary == null)
                AppendLog("DNS sıfırlanıyor -> Otomatik (DHCP) normal haline döndürülüyor...");
            else
                AppendLog(string.Format("DNS değiştiriliyor -> {0} ({1} / {2})...", label, primary, secondary));

            _statusLabel.Text = string.Format("DNS güncelleniyor: {0}...", label);
            SetStepDetail("Yönetici izni (UAC) sorulursa lütfen 'Evet' diyerek onaylayın.");

            string psCmd;
            if (primary == null)
            {
                psCmd = "Get-NetAdapter | Where-Object {$_.Status -eq 'Up'} | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ResetServerAddresses }; Clear-DnsClientCache";
            }
            else
            {
                psCmd = string.Format(
                    "Get-NetAdapter | Where-Object {{$_.Status -eq 'Up'}} | ForEach-Object {{ Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ServerAddresses ('{0}','{1}') }}; Clear-DnsClientCache",
                    primary, secondary);
            }

            int code = await Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + psCmd + "\"")
                    {
                        UseShellExecute = true,
                        Verb = "runas",
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using (var p = Process.Start(psi))
                    {
                        p.WaitForExit(15000);
                        return p.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("  ! DNS değiştirme iptal edildi veya hata: " + ex.Message);
                    return -1;
                }
            });

            if (code == 0)
            {
                string okMsg = primary == null
                    ? "✓ DNS normal (Otomatik DHCP) haline döndürüldü ve önbellek temizlendi."
                    : string.Format("✓ DNS başarıyla {0} ({1} / {2}) olarak ayarlandı ve önbellek temizlendi.", label, primary, secondary);
                AppendLog("  " + okMsg);
                _statusLabel.Text = okMsg;
                SetStepDetail("Aktif tüm Wi-Fi / Ethernet bağlantıları güncellendi.");
            }
            else
            {
                AppendLog("  ✕ DNS değiştirilemedi (Yönetici izni iptal edilmiş olabilir).");
                _statusLabel.Text = "DNS değişikliği tamamlanamadı.";
            }
        }

        public static HardwareInfo ReadHardwareInfo()
        {
            var info = new HardwareInfo
            {
                Architecture = Environment.Is64BitOperatingSystem ? "64-bit Windows" : "32-bit Windows",
                Cpu = "Bilinmiyor",
                Ram = "Bilinmiyor",
                Gpu = "Bilinmiyor",
                Motherboard = "Bilinmiyor"
            };

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in s.Get())
                    {
                        var val = obj["Name"];
                        if (val != null) { info.Cpu = val.ToString().Trim(); break; }
                    }
                }
            }
            catch { }

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                {
                    foreach (ManagementObject obj in s.Get())
                    {
                        var val = obj["TotalPhysicalMemory"];
                        if (val != null)
                        {
                            double gb = Convert.ToDouble(val) / (1024.0 * 1024.0 * 1024.0);
                            info.Ram = string.Format("{0:0.#} GB", Math.Round(gb, 1));
                            break;
                        }
                    }
                }
            }
            catch { }

            try
            {
                var gpus = new List<string>();
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in s.Get())
                    {
                        var val = obj["Name"];
                        if (val != null && !string.IsNullOrWhiteSpace(val.ToString()))
                            gpus.Add(val.ToString().Trim());
                    }
                }
                if (gpus.Count > 0) info.Gpu = string.Join(" + ", gpus.Distinct());
            }
            catch { }

            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Manufacturer, Product FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject obj in s.Get())
                    {
                        string mf = obj["Manufacturer"] != null ? obj["Manufacturer"].ToString().Trim() : "";
                        string pr = obj["Product"] != null ? obj["Product"].ToString().Trim() : "";
                        string combined = (mf + " " + pr).Trim();
                        if (!string.IsNullOrWhiteSpace(combined))
                        {
                            info.Motherboard = combined;
                            break;
                        }
                    }
                }
            }
            catch { }

            return info;
        }

        private async void MainForm_Shown(object sender, EventArgs e)
        {
            AdjustItemWidths();
            AppendLog("DSF v4.1 Cyberpunk başlatıldı — Donanım ve Winget kontrol ediliyor...");

            var hwTask = Task.Run(() => ReadHardwareInfo());
            var wingetTask = Task.Run(() => CheckWingetAvailable());

            var hw = await hwTask;
            _hwLine1.Text = string.Format("SİSTEM: {0}   //   İŞLEMCİ: {1}   //   RAM: {2}", hw.Architecture, hw.Cpu, hw.Ram);
            _hwLine2.Text = string.Format("EKRAN KARTI: {0}   //   ANAKART: {1}", hw.Gpu, hw.Motherboard);

            AppendLog(string.Format("Donanım: {0} | İşlemci: {1} | RAM: {2}", hw.Architecture, hw.Cpu, hw.Ram));
            AppendLog(string.Format("Ekran Kartı: {0} | Anakart: {1}", hw.Gpu, hw.Motherboard));

            bool ok = await wingetTask;
            if (ok)
            {
                AppendLog("Sistem hazır! Kategori başlıklarına tıklayarak program seçebilir, üstten tek tıkla DNS değiştirebilirsiniz.");
            }
            else
            {
                AppendLog("UYARI: Winget bulunamadı. Gömülü WinRAR, DNS ve doğrudan linkler çalışır; diğerleri için Microsoft Store > Uygulama Yükleyicisi gerekir.");
                _statusLabel.Text = "Winget bulunamadı (Gömülü WinRAR ve DNS çalışır).";
                _statusLabel.ForeColor = NeonYellow;
            }
        }

        private bool CheckWingetAvailable()
        {
            try
            {
                var psi = new ProcessStartInfo("winget", "--version")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(5000);
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        private void SetRowBadge(AppItem app, string text, Color color)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<AppItem, string, Color>(SetRowBadge), app, text, color);
                return;
            }
            app.BadgeLabel.Text = text;
            app.BadgeLabel.ForeColor = color;
        }

        private void SetStepDetail(string text)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStepDetail), text);
                return;
            }
            _stepDetailLabel.Text = text;
        }

        private async void BtnWinrarQuick_Click(object sender, EventArgs e)
        {
            if (_isRunning) return;
            await RunBatchAsync(new List<AppItem> { _winrarItem });
        }

        private async void BtnInstall_Click(object sender, EventArgs e)
        {
            var selected = _apps
                .Where(a => a.CheckBox.Checked)
                .OrderBy(a => a.EstimatedSizeMB)
                .ThenBy(a => a.Name)
                .ToList();

            if (selected.Count == 0)
            {
                MessageBox.Show("Lütfen en az bir program seçin.", "Seçim Yapılmadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await RunBatchAsync(selected);
        }

        private async Task RunBatchAsync(List<AppItem> selected)
        {
            foreach (var app in _apps)
                SetRowBadge(app, "", TextMuted);
            foreach (var app in selected)
                SetRowBadge(app, "Sırada", TextMuted);

            SetRunningState(true);
            _cts = new CancellationTokenSource();
            _progressBar.Minimum = 0;
            _progressBar.Maximum = selected.Count;
            _progressBar.Value = 0;

            int okCount = 0;
            int alreadyCount = 0;
            int failCount = 0;

            AppendLog("------------------------------------------------------------------------");
            AppendLog(string.Format("Kurulum başlatıldı — Toplam {0} program (küçükten büyüğe sıralı):", selected.Count));
            for (int k = 0; k < selected.Count; k++)
                AppendLog(string.Format("  {0}. {1} ({2})", k + 1, selected[k].Name, selected[k].SizeText));
            AppendLog("------------------------------------------------------------------------");

            for (int i = 0; i < selected.Count; i++)
            {
                if (_cts.Token.IsCancellationRequested)
                {
                    AppendLog("Kurulum kullanıcı tarafından durduruldu.");
                    break;
                }

                var app = selected[i];
                int pct = (int)Math.Round((i * 100.0) / selected.Count);
                _statusLabel.Text = string.Format("Adım {0} / {1} (%{2}) — {3} ({4})...", i + 1, selected.Count, pct, app.Name, app.SizeText);
                SetRowBadge(app, "Kuruluyor...", NeonCyan);
                AppendLog(string.Format("\r\n[{0}/{1}] {2} ({3}) — işlem başlatıldı...", i + 1, selected.Count, app.Name, app.SizeText));

                int exitCode;
                if (!string.IsNullOrEmpty(app.EmbeddedResourceName))
                    exitCode = await RunEmbeddedInstallerAsync(app, _cts.Token);
                else if (!string.IsNullOrEmpty(app.BrowserUrl))
                    exitCode = OpenBrowserUrl(app);
                else if (!string.IsNullOrEmpty(app.DirectUrl))
                    exitCode = await RunDirectInstallerAsync(app, _cts.Token);
                else
                    exitCode = await RunWingetInstallAsync(app, _cts.Token);

                if (exitCode == 0)
                {
                    okCount++;
                    SetRowBadge(app, string.IsNullOrEmpty(app.BrowserUrl) ? "✓ Kuruldu" : "✓ Açıldı", NeonGreen);
                    AppendLog(string.Format("  ✓ TAMAMLANDI: {0}", app.Name));
                }
                else if (exitCode == -1978335189 || exitCode == -1978335135)
                {
                    alreadyCount++;
                    SetRowBadge(app, "✓ Güncel", NeonGreen);
                    AppendLog(string.Format("  ✓ ZATEN KURULU: {0} bilgisayarda zaten güncel.", app.Name));
                }
                else if (exitCode == -1)
                {
                    SetRowBadge(app, "Durduruldu", NeonYellow);
                    AppendLog(string.Format("  ! DURDURULDU: {0} iptal edildi.", app.Name));
                }
                else
                {
                    failCount++;
                    SetRowBadge(app, "✕ Hata", NeonPink);
                    AppendLog(string.Format("  ✕ KURULAMADI: {0} kurulumunda hata oluştu (Kod: {1}).", app.Name, exitCode));
                }

                _progressBar.Value = i + 1;
            }

            string summary = string.Format("Tamamlandı! Kurulan: {0} | Zaten Kurulu: {1} | Hatalı: {2}", okCount, alreadyCount, failCount);
            _statusLabel.Text = summary;
            SetStepDetail("Seçilen tüm işlemler tamamlandı.");
            AppendLog("\r\n------------------------------------------------------------------------");
            AppendLog(summary);
            SetRunningState(false);

            MessageBox.Show(summary, "DSF — Kurulum Özeti", MessageBoxButtons.OK,
                failCount == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private int OpenBrowserUrl(AppItem app)
        {
            try
            {
                AppendLog("    • Resmi indirme sayfası tarayıcıda açılıyor: " + app.BrowserUrl);
                Process.Start(new ProcessStartInfo(app.BrowserUrl) { UseShellExecute = true });
                return 0;
            }
            catch (Exception ex)
            {
                AppendLog("    ! Sayfa açılamadı: " + ex.Message);
                return -999;
            }
        }

        private Task<int> RunEmbeddedInstallerAsync(AppItem app, CancellationToken token)
        {
            return Task.Run(() =>
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "DSF_Kurulum");
                Directory.CreateDirectory(tempDir);
                string localPath = Path.Combine(tempDir, app.DirectFileName);

                try
                {
                    SetStepDetail(string.Format("{0}: Gömülü kurulum dosyası hazırlanıyor...", app.Name));
                    AppendLog("    • Gömülü resmi kurulum dosyası DSF içinden çıkarılıyor (internet gerekmez)...");

                    var asm = Assembly.GetExecutingAssembly();
                    using (var resStream = asm.GetManifestResourceStream(app.EmbeddedResourceName))
                    {
                        if (resStream == null)
                        {
                            AppendLog("    ! Hata: Gömülü kaynak bulunamadı.");
                            return -998;
                        }
                        using (var fs = new FileStream(localPath, FileMode.Create, FileAccess.Write, FileShare.None))
                            resStream.CopyTo(fs);
                    }

                    AppendLog(string.Format("    • Katılımsız kurulum başlatıldı ({0})...", app.SilentArgs ?? "/S"));
                    SetStepDetail(string.Format("{0}: Katılımsız kurulum sürüyor...", app.Name));

                    var psi = new ProcessStartInfo(localPath, app.SilentArgs ?? "/S")
                    {
                        UseShellExecute = true,
                        Verb = "runas",
                        WindowStyle = ProcessWindowStyle.Hidden
                    };

                    using (var proc = Process.Start(psi))
                    {
                        while (!proc.WaitForExit(250))
                        {
                            if (token.IsCancellationRequested) { try { proc.Kill(); } catch { } return -1; }
                        }
                        proc.WaitForExit();
                        return proc.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("    ! Gömülü kurulum hatası: " + ex.Message);
                    return -999;
                }
                finally
                {
                    try { if (File.Exists(localPath)) File.Delete(localPath); } catch { }
                }
            });
        }

        private Task<int> RunDirectInstallerAsync(AppItem app, CancellationToken token)
        {
            return Task.Run(() =>
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "DSF_Kurulum");
                Directory.CreateDirectory(tempDir);
                string localPath = Path.Combine(tempDir, app.DirectFileName);

                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                    SetStepDetail(string.Format("{0}: Microsoft resmi sunucusundan indiriliyor...", app.Name));
                    AppendLog(string.Format("    • Resmi bağlantıdan indiriliyor: {0}", app.DirectFileName));

                    var req = (HttpWebRequest)WebRequest.Create(app.DirectUrl);
                    req.UserAgent = "DSF-Installer/4.1";
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var stream = resp.GetResponseStream())
                    using (var fs = new FileStream(localPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        long totalBytes = resp.ContentLength;
                        byte[] buffer = new byte[81920];
                        long readTotal = 0;
                        int lastPct = -1;
                        int bytesRead;
                        while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (token.IsCancellationRequested)
                            {
                                fs.Close();
                                try { File.Delete(localPath); } catch { }
                                return -1;
                            }
                            fs.Write(buffer, 0, bytesRead);
                            readTotal += bytesRead;
                            if (totalBytes > 0)
                            {
                                int pct = (int)((readTotal * 100L) / totalBytes);
                                if (pct != lastPct && (pct % 10 == 0 || pct == 100))
                                {
                                    lastPct = pct;
                                    SetStepDetail(string.Format("{0}: İndiriliyor %{1} ({2:0.0} / {3:0.0} MB)...",
                                        app.Name, pct, readTotal / 1048576.0, totalBytes / 1048576.0));
                                }
                            }
                        }
                    }

                    AppendLog("    • İndirme tamamlandı. Sessiz kurulum başlatılıyor (/quiet)...");
                    SetStepDetail(string.Format("{0}: Sessiz kurulum sürüyor, lütfen bekleyin...", app.Name));

                    var psi = new ProcessStartInfo(localPath, app.SilentArgs ?? "/quiet")
                    {
                        UseShellExecute = true,
                        Verb = "runas",
                        WindowStyle = ProcessWindowStyle.Hidden
                    };

                    using (var proc = Process.Start(psi))
                    {
                        while (!proc.WaitForExit(300))
                        {
                            if (token.IsCancellationRequested) { try { proc.Kill(); } catch { } return -1; }
                        }
                        proc.WaitForExit();
                        return proc.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("    ! Doğrudan indirme/kurulum hatası: " + ex.Message);
                    return -999;
                }
                finally
                {
                    try { if (File.Exists(localPath)) File.Delete(localPath); } catch { }
                }
            });
        }

        private static string TranslateWingetLine(string rawLine)
        {
            if (string.IsNullOrWhiteSpace(rawLine)) return null;
            string line = rawLine.Trim();
            if (line.Length <= 2) return null;
            if (line.StartsWith("-") || line.StartsWith("\\") || line.StartsWith("|") || line.StartsWith("/")) return null;
            if (line.Contains("██") || line.Contains("▒▒") || line.Contains("MB /")) return null;

            string low = line.ToLowerInvariant();
            if (low.StartsWith("found ")) return "Resmi kurulum paketi bulundu, indirmeye hazırlanıyor...";
            if (low.Contains("this application is licensed")) return null;
            if (low.Contains("microsoft is not responsible")) return null;
            if (low.StartsWith("downloading ")) return "Kurulum dosyası resmi sunucudan indiriliyor...";
            if (low.Contains("successfully verified installer hash")) return "İndirilen kurulum dosyası güvenlik doğrulamasından geçti.";
            if (low.Contains("starting package install")) return "Sessiz kurulum başlatıldı, lütfen bekleyin...";
            if (low.Contains("successfully installed")) return "Kurulum başarıyla tamamlandı.";
            if (low.Contains("already installed") && low.Contains("no available upgrade")) return "Bu program bilgisayarda zaten güncel sürümde kurulu.";
            if (low.Contains("already installed")) return "Program zaten kurulu, sürüm kontrol ediliyor...";
            if (low.Contains("no package found")) return "Paket sunucuda bulunamadı.";
            if (low.Contains("reboot") || low.Contains("restart")) return "Kurulum sonrası bilgisayarın yeniden başlatılması öneriliyor.";
            if (low.Contains("installer failed")) return "Kurulum paketi hata ile sonlandı.";
            if (low.Contains("cancelled") || low.Contains("canceled")) return "Kurulum iptal edildi.";
            return null;
        }

        private Task<int> RunWingetInstallAsync(AppItem app, CancellationToken token)
        {
            return Task.Run(() =>
            {
                SetStepDetail(string.Format("{0}: Resmi sunucudan paket bilgileri kontrol ediliyor...", app.Name));
                string sourceArg = string.IsNullOrEmpty(app.Source) ? "" : string.Format(" --source {0}", app.Source);
                string args = string.Format(
                    "install --id \"{0}\" --exact{1} --silent --accept-package-agreements --accept-source-agreements --disable-interactivity",
                    app.WingetId, sourceArg);

                var psi = new ProcessStartInfo("winget", args)
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8,
                    CreateNoWindow = true
                };

                string lastLogged = "";
                try
                {
                    using (var proc = new Process { StartInfo = psi })
                    {
                        proc.OutputDataReceived += (s, ev) =>
                        {
                            string trMsg = TranslateWingetLine(ev.Data);
                            if (!string.IsNullOrEmpty(trMsg) && trMsg != lastLogged)
                            {
                                lastLogged = trMsg;
                                SetStepDetail(string.Format("{0}: {1}", app.Name, trMsg));
                                AppendLog("    • " + trMsg);
                            }
                        };
                        proc.ErrorDataReceived += (s, ev) =>
                        {
                            string trMsg = TranslateWingetLine(ev.Data);
                            if (!string.IsNullOrEmpty(trMsg) && trMsg != lastLogged)
                            {
                                lastLogged = trMsg;
                                AppendLog("    ! " + trMsg);
                            }
                        };

                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();

                        while (!proc.WaitForExit(300))
                        {
                            if (token.IsCancellationRequested) { try { proc.Kill(); } catch { } return -1; }
                        }
                        proc.WaitForExit();
                        return proc.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("    ! Beklenmeyen sistem hatası: " + ex.Message);
                    return -999;
                }
            });
        }

        private void SetRunningState(bool running)
        {
            _isRunning = running;
            _btnInstall.Enabled = !running;
            _btnCancel.Enabled = running;
            _btnWinrarQuick.Enabled = !running;
            _btnDefaults.Enabled = !running;
            _btnSelectAll.Enabled = !running;
            _btnClearAll.Enabled = !running;
            foreach (var b in _dnsButtons) b.Enabled = !running;
            foreach (var app in _apps) app.CheckBox.Enabled = !running;
        }

        private void AppendLog(string message)
        {
            if (_logBox.InvokeRequired)
            {
                _logBox.BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }
            _logBox.AppendText(message + Environment.NewLine);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
