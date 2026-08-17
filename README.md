# 📈 Nexus Terminal - Institutional Grade Stock & Crypto Trading Simulator

[![C#](https://img.shields.io/badge/Language-C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.7.2+-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Windows Forms](https://img.shields.io/badge/UI-Custom_Dark_Terminal-0078D7?style=for-the-badge&logo=windows&logoColor=white)](https://docs.microsoft.com/en-us/dotnet/desktop/winforms/)
[![Binance API](https://img.shields.io/badge/Live_Data-Binance_REST_API-F3BA2F?style=for-the-badge&logo=binance&logoColor=black)](https://binance-docs.github.io/apidocs/spot/en/)
[![SQL Server](https://img.shields.io/badge/Database-SQL_Server_LocalDB-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server/)

**Nexus Terminal v4.0**, kurumsal finans ve ticaret terminallerinden (Bloomberg Terminal / TradingView) ilham alınarak geliştirilmiş, **canlı kripto verisi** ve **simüle edilmiş hisse senedi piyasası** sunan yüksek performanslı bir C# Windows Forms borsa & portföy yönetim simülatörüdür.

---

## 🌟 Öne Çıkan Özellikler

### 1. Canlı Piyasa Entegrasyonu (Binance REST API)
- `MarketDataService.cs` modülü üzerinden **Binance API** ile gerçek zamanlı veri akışı:
  - **Kripto Varlıklar:** `BTC/USDT`, `ETH/USDT`, `SOL/USDT`, `BNB/USDT`, `XRP/USDT`, `ADA/USDT`
  - Anlık son fiyat (Last Price) ve 24 saatlik yüzde değişim hesaplaması.
  - Ağ kesintilerinde otomatik devreye giren **Fallback Volatility Engine (Hata Toleransı)**.
- **Hisse Senedi Drift Motoru:** `TSLA`, `NVDA`, `AAPL`, `MSFT`, `AMZN`, `GOOGL` için gerçekçi fiyat dalgalanması ve piyasa simülasyonu.

### 2. Gelişmiş Portföy & Risk Yönetimi
- **Gerçek Zamanlı Metrikler:**
  - **Available Cash:** Emirler için kullanılabilir anlık nakit bakiye.
  - **Invested Capital:** Ağırlıklı ortalama maliyet bazı.
  - **Market Exposure:** Canlı piyasa fiyatlarına göre varlıkların anlık toplam piyasa değeri (Mark-to-Market).
  - **Open P&L (Kâr / Zarar):** Gerçekleşmemiş net kâr/zarar ve yüzde getirisi.
- **Quick Trade (Hızlı Emir İletimi):**
  - Tek tıkla `BUY` / `SELL` modu geçişi.
  - Portföydeki varlık miktarına veya nakit bakiyeye göre dinamik doğrulama ve "ALL" butonu.
- **Sparkline & Ticker:**
  - Özel çizim (GDI+) ile görselleştirilen dinamik portföy performans grafiği (Sparkline).
  - Canlı akan piyasa haber ve fiyat ticker bandı.

### 3. Veritabanı ve İşlem Güvenliği (SQL Server)
- Varlık alış/satış işlemlerinde bakiyelerin tutarlılığını sağlamak için **ACID uyumlu Stored Procedure (`sp_VarlikIslemi.sql`)** kullanılır.
- Detaylı işlem geçmişi (Order History / Transaction Ledger).
- CSV ve JSON formatında anlık portföy dökümü dışa aktarma (Export Engine).

### 4. Özel UI / UX Tasarımı (Custom Dark Theme)
- Standart WinForms kontrolleri yerine `ThemeManager.cs` ile oluşturulmuş, yüksek kontrastlı ve modern neon-dark kurumsal arayüz.
- Anti-aliased yuvarlatılmış paneller, dinamik DataGridView stilleri ve duyarlı (responsive) layout.

---

## 🛠️ Kurulum ve Çalıştırma

### Gereksinimler
- Visual Studio 2019 / 2022
- .NET Framework 4.7.2+
- SQL Server LocalDB veya SQL Server Management Studio (SSMS)

### Adımlar
1. Repoyu klonlayın:
   ```bash
   git clone https://github.com/<KULLANICI_ADI>/Nexus-Terminal-Stock-Crypto-Simulator.git
   ```
2. SQL Server üzerinde `sp_VarlikIslemi.sql` scriptini çalıştırın:
   - Veritabanı bağlantısı `DatabaseHelper.cs` içerisinde `(localdb)\MSSQLLocalDB` olarak yapılandırılmıştır.
3. `Borsa_yatirim_project.sln` dosyasını Visual Studio ile açın.
4. `F5` tuşuna basarak projeyi başlatın.

---

## 📂 Dizin Yapısı
```
Borsa_yatirim_project/
├── Borsa_yatirim_project/
│   ├── MarketDataService.cs      # Binance API & hisse drift simülasyon servisi
│   ├── DatabaseHelper.cs         # SQL Server CRUD ve işlem yönetim katmanı
│   ├── ThemeManager.cs           # Koyu tema, renk paleti ve özel UI yardımcıları
│   ├── MainForm.cs               # Ana terminal ekranı, kontroller ve veri bağlama
│   ├── sp_VarlikIslemi.sql       # Alış / Satış Stored Procedure scripti
│   └── App.config                # Yapılandırma dosyası
├── Borsa_yatirim_project.sln     # Visual Studio Çözüm Dosyası
└── README.md
```

---

## 👨‍💻 Geliştirici
- **Enes Duvan** - [GitHub](https://github.com/enesduvan)
