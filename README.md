# 📈 Nexus Terminal - Borsa ve Kripto Portföy Yönetim Simülatörü

[![C#](https://img.shields.io/badge/Dil-C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)](https://docs.microsoft.com/tr-tr/dotnet/csharp/)
[![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.7.2+-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Windows Forms](https://img.shields.io/badge/Arayüz-Koyu_Terminal_Teması-0078D7?style=for-the-badge&logo=windows&logoColor=white)](https://docs.microsoft.com/tr-tr/dotnet/desktop/winforms/)
[![Binance API](https://img.shields.io/badge/Canlı_Veri-Binance_REST_API-F3BA2F?style=for-the-badge&logo=binance&logoColor=black)](https://binance-docs.github.io/apidocs/spot/en/)
[![SQL Server](https://img.shields.io/badge/Veritabanı-SQL_Server_LocalDB-CC292B?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/tr-tr/sql-server/)

**Nexus Terminal v4.0**, kurumsal finans ve ticaret terminallerinden (Bloomberg Terminal / TradingView) ilham alınarak geliştirilmiş; **canlı kripto para verisi** ve **simüle edilmiş hisse senedi piyasası** sunan yüksek performanslı bir C# Windows Forms borsa & portföy yönetim simülatörüdür.

---

## 🌟 Öne Çıkan Yetenekler

### 1. Canlı Piyasa Veri Entegrasyonu (Binance REST API)
- `MarketDataService.cs` modülü üzerinden **Binance API** ile gerçek zamanlı kripto veri akışı:
  - **Kripto Varlıklar:** `BTC/USDT`, `ETH/USDT`, `SOL/USDT`, `BNB/USDT`, `XRP/USDT`, `ADA/USDT`
  - Anlık son fiyat (Last Price) ve 24 saatlik değişim oranı takibi.
  - Ağ kesintisi durumunda otomatik devreye giren **Hata Toleranslı Dalgalanma Motoru (Fallback Volatility Engine)**.
- **Hisse Senedi Drift Motoru:** `TSLA`, `NVDA`, `AAPL`, `MSFT`, `AMZN`, `GOOGL` için anlık rastgele dalgalanma ve piyasa simülasyonu.

### 2. Portföy ve Risk Yönetimi
- **Anlık Finansal Metrikler:**
  - **Available Cash (Kullanılabilir Bakiye):** Alım işlemleri için kullanılabilir anlık nakit.
  - **Invested Capital (Yatırılan Sermaye):** Ağırlıklı ortalama maliyet bazı.
  - **Market Exposure (Piyasa Maruziyeti):** Varlıkların canlı piyasa fiyatlarına göre güncel toplam değeri (Mark-to-Market).
  - **Open P&L (Açık Kâr / Zarar):** Gerçekleşmemiş net kâr/zarar ve yüzde getirisi.
- **Hızlı Emir Paneli (Quick Trade):**
  - Tek tıkla `BUY` (Alış) ve `SELL` (Satış) modu geçişi.
  - Dinamik bakiye kontrolü ve tek tuşla tüm bakiye ile işlem yapma ("ALL" butonu).
- **Görsel Grafikler ve Canlı Ticker:**
  - GDI+ ile özel çizilen anlık portföy performans grafiği (Sparkline).
  - Canlı akan piyasa haber ve fiyat bant akışı (Ticker).

### 3. Veritabanı ve İşlem Güvenliği (SQL Server)
- Varlık alış ve satış hareketlerinde bakiyelerin güvenliğini ve tutarlılığını sağlamak için **ACID uyumlu Stored Procedure (`sp_VarlikIslemi.sql`)** kullanılır.
- Detaylı işlem geçmişi kaydı (Transaction Ledger).
- CSV ve JSON formatında portföy dökümünü dışa aktarma (Export) desteği.

### 4. Özel Koyu Tema (Institutional Dark Theme)
- Standart WinForms kontrolleri yerine `ThemeManager.cs` ile oluşturulmuş, yüksek kontrastlı ve modern neon-dark kurumsal arayüz.
- Yumuşatılmış köşe çizimleri (Anti-aliased Rounded Corners) ve dinamik DataGridView stilleri.

---

## 🛠️ Kurulum ve Çalıştırma

### Gereksinimler
- Visual Studio 2019 / 2022
- .NET Framework 4.7.2+
- SQL Server LocalDB veya SQL Server Management Studio (SSMS)

### Adımlar
1. Repoyu bilgisayarınıza klonlayın:
   ```bash
   git clone https://github.com/enesduvan/Nexus-Terminal-Stock-Crypto-Simulator.git
   ```
2. SQL Server üzerinde `sp_VarlikIslemi.sql` scriptini çalıştırarak veritabanı yordamını oluşturun.
3. `Borsa_yatirim_project.sln` dosyasını Visual Studio ile açın.
4. `F5` tuşuna basarak projeyi başlatın.

---

## 📂 Dizin Yapısı
```
Borsa_yatirim_project/
├── Borsa_yatirim_project/
│   ├── MarketDataService.cs      # Binance API ve hisse simülasyon servisi
│   ├── DatabaseHelper.cs         # SQL Server CRUD ve işlem yönetim katmanı
│   ├── ThemeManager.cs           # Koyu tema ve arayüz yöneticisi
│   ├── MainForm.cs               # Ana terminal ekranı ve kontroller
│   ├── sp_VarlikIslemi.sql       # Alış / Satış Stored Procedure scripti
│   └── App.config                # Yapılandırma dosyası
├── Borsa_yatirim_project.sln     # Visual Studio Çözüm Dosyası
└── README.md
```

---

## 👨‍💻 Geliştirici
- **Enes Duvan** - [GitHub Profilim](https://github.com/enesduvan)
