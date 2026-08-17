using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Borsa_yatirim_project
{
    public partial class MainForm : Form
    {
        private const int CurrentUserId = 1;

        private readonly DatabaseHelper _db = new DatabaseHelper();
        private readonly List<decimal> _sparkValues = new List<decimal>();
        private readonly string[] _defaultSymbols = { "BTC", "ETH", "SOL", "TSLA", "NVDA", "AAPL" };

        private Panel _sidebar;
        private Panel _header;
        private Panel _contentHost;
        private Label _tickerLabel;
        private Timer _tickerTimer;
        private Timer _marketTimer;
        private string _tickerText = "MARKET DATA   CONNECTING LIVE FEED";
        private int _tickerIndex;

        private Label _lblUserName;
        private Label _lblPortfolioName;
        private Label _lblPortfolioBalance;
        private Label _lblPortfolioChange;
        private Label _lblCashValue;
        private Label _lblInvestedValue;
        private Label _lblExposureValue;
        private Label _lblPnlValue;
        private Label _lblPnlHint;
        private Label _lblQuickTradeMax;
        private Label _lblModeHint;
        private Label _lblSystemStatus;
        private Label _lblLastSync;

        private TextBox _txtSearch;
        private TextBox _txtAmount;
        private ComboBox _cboAsset;
        private Button _btnBuy;
        private Button _btnSell;
        private Button _btnExecute;

        private DataGridView _holdingsGrid;
        private DataGridView _transactionsGrid;
        private DataGridView _leaderboardGrid;
        private Panel _sparkPanel;

        private bool _isBuyMode = true;
        private decimal _cashBalance;
        private decimal _investedValue;
        private decimal _portfolioMarketValue;
        private List<MarketData> _lastMarketData = new List<MarketData>();
        private DataTable _portfolioTable;
        private DataView _portfolioView;

        public MainForm()
        {
            InitializeForm();
            BuildLayout();
            LoadDashboardData();
            StartTicker();
            StartMarketUpdates();
        }

        private void InitializeForm()
        {
            Text = "NEXUS TERMINAL - Institutional Grade v4.0";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1380, 860);
            Size = new Size(1580, 980);
            BackColor = ThemeManager.Background;
            ForeColor = ThemeManager.OnSurface;
            DoubleBuffered = true;
        }

        private void BuildLayout()
        {
            SuspendLayout();

            BuildSidebar();

            var workspace = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Background
            };

            BuildHeader();
            BuildContent();

            workspace.Controls.Add(_contentHost);
            workspace.Controls.Add(_header);

            Controls.Add(workspace);
            Controls.Add(_sidebar);

            ResumeLayout();
        }

        private void BuildSidebar()
        {
            _sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 290,
                BackColor = ThemeManager.SidebarBackground
            };

            _sidebar.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(ThemeManager.BorderDefault))
                {
                    e.Graphics.DrawLine(pen, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
                }
            };

            var brandPanel = new Panel
            {
                Left = 24,
                Top = 20,
                Width = 220,
                Height = 110,
                BackColor = Color.Transparent
            };

            var brandIcon = new Panel
            {
                Left = 0,
                Top = 0,
                Width = 48,
                Height = 48,
                BackColor = ThemeManager.SurfaceContainerLow
            };
            StyleRounded(brandIcon, ThemeManager.RadiusLg);
            brandIcon.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var path = ThemeManager.RoundedRect(new Rectangle(0, 0, brandIcon.Width - 1, brandIcon.Height - 1), ThemeManager.RadiusLg))
                using (var fill = new LinearGradientBrush(brandIcon.ClientRectangle, Color.FromArgb(10, 16, 19, 26), Color.FromArgb(18, 0, 255, 163), 45f))
                using (var pen = new Pen(Color.FromArgb(35, 255, 255, 255)))
                using (var font = new Font("Segoe UI Semibold", 16f, FontStyle.Bold))
                using (var brush = new SolidBrush(ThemeManager.PrimaryContainer))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(pen, path);
                    TextRenderer.DrawText(e.Graphics, "N", font, brandIcon.ClientRectangle, ThemeManager.PrimaryContainer,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };

            var lblBrand = new Label
            {
                Text = "NEXUS TERMINAL",
                Left = 0,
                Top = 74,
                AutoSize = true,
                Font = new Font("Inter", 18f, FontStyle.Bold),
                ForeColor = ThemeManager.PrimaryContainer
            };

            var lblSubBrand = new Label
            {
                Text = "Institutional Grade v4.0",
                Left = 0,
                Top = 104,
                AutoSize = true,
                Font = new Font("Inter", 10.5f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted
            };

            brandPanel.Controls.Add(brandIcon);
            brandPanel.Controls.Add(lblBrand);
            brandPanel.Controls.Add(lblSubBrand);

            var btnNewTrade = CreateAccentButton("+   New Trade", 24, 154, 230, 52);
            btnNewTrade.Click += delegate
            {
                _txtAmount.Focus();
            };

            _sidebar.Controls.Add(brandPanel);
            _sidebar.Controls.Add(btnNewTrade);

            string[] navItems = { "Dashboard", "My Portfolio", "Trade", "Leaderboard", "System Logs" };
            for (int i = 0; i < navItems.Length; i++)
            {
                _sidebar.Controls.Add(CreateNavItem(navItems[i], 250 + (i * 58), i == 0));
            }

            var profilePanel = new Panel
            {
                Left = 0,
                Height = 92,
                Width = _sidebar.Width,
                Top = _sidebar.Height - 92,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                BackColor = Color.Transparent
            };

            profilePanel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(ThemeManager.BorderDefault))
                {
                    e.Graphics.DrawLine(pen, 0, 0, profilePanel.Width, 0);
                }
            };

            var avatar = new Panel
            {
                Left = 24,
                Top = 28,
                Width = 36,
                Height = 36,
                BackColor = ThemeManager.SurfaceContainerHigh
            };
            StyleRounded(avatar, 18);
            avatar.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(Color.FromArgb(38, 0, 255, 163)))
                using (var font = new Font("Segoe UI", 12f, FontStyle.Bold))
                {
                    e.Graphics.FillEllipse(brush, 0, 0, avatar.Width - 1, avatar.Height - 1);
                    TextRenderer.DrawText(e.Graphics, "A", font, avatar.ClientRectangle, ThemeManager.PrimaryContainer,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };

            _lblUserName = new Label
            {
                Text = "Alex Chen",
                Left = 76,
                Top = 25,
                AutoSize = true,
                Font = new Font("Inter", 11f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface
            };

            var lblUserId = new Label
            {
                Text = "ID: NX-7741",
                Left = 76,
                Top = 48,
                AutoSize = true,
                Font = new Font("Space Grotesk", 9f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted
            };

            profilePanel.Controls.Add(avatar);
            profilePanel.Controls.Add(_lblUserName);
            profilePanel.Controls.Add(lblUserId);
            _sidebar.Controls.Add(profilePanel);
        }

        private Control CreateNavItem(string text, int top, bool active)
        {
            var panel = new Panel
            {
                Left = 16,
                Top = top,
                Width = 246,
                Height = 46,
                Cursor = Cursors.Hand,
                BackColor = active ? Color.FromArgb(18, 0, 255, 163) : Color.Transparent
            };
            StyleRounded(panel, ThemeManager.RadiusMd);

            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                if (active)
                {
                    using (var brush = new SolidBrush(ThemeManager.PrimaryContainer))
                    {
                        e.Graphics.FillRectangle(brush, panel.Width - 3, 0, 3, panel.Height);
                    }
                }
            };

            var lbl = new Label
            {
                Text = text.ToUpperInvariant(),
                Left = 20,
                Top = 14,
                AutoSize = true,
                Font = new Font("Inter", 10.5f, FontStyle.Bold),
                ForeColor = active ? ThemeManager.PrimaryContainer : ThemeManager.TextMuted
            };

            panel.MouseEnter += delegate
            {
                if (!active)
                {
                    panel.BackColor = ThemeManager.PrimaryGlowFaint;
                    lbl.ForeColor = ThemeManager.OnSurface;
                }
            };

            panel.MouseLeave += delegate
            {
                if (!active)
                {
                    panel.BackColor = Color.Transparent;
                    lbl.ForeColor = ThemeManager.TextMuted;
                }
            };

            panel.Controls.Add(lbl);
            return panel;
        }

        private void BuildHeader()
        {
            _header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = ThemeManager.SidebarBackground
            };

            _header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(ThemeManager.BorderDefault))
                {
                    e.Graphics.DrawLine(pen, 0, _header.Height - 1, _header.Width, _header.Height - 1);
                }
            };

            _tickerLabel = new Label
            {
                Left = 24,
                Top = 20,
                Width = 720,
                Height = 20,
                Font = new Font("Space Grotesk", 10f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = _tickerText
            };

            _txtSearch = new TextBox
            {
                Width = 240,
                Height = 34,
                Top = 14,
                Font = new Font("Inter", 10f, FontStyle.Regular),
                BackColor = ThemeManager.SurfaceContainerLowest,
                ForeColor = ThemeManager.TextMuted,
                BorderStyle = BorderStyle.FixedSingle,
                Text = "Search holdings..."
            };
            StyleRounded(_txtSearch, ThemeManager.RadiusMd);
            _txtSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _txtSearch.Enter += SearchBoxEnter;
            _txtSearch.Leave += SearchBoxLeave;
            _txtSearch.TextChanged += delegate
            {
                ApplyHoldingsFilter();
            };

            var btnNotify = CreateHeaderIconButton("O");
            btnNotify.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var btnSettings = CreateHeaderIconButton("[]");
            btnSettings.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            _lblSystemStatus = new Label
            {
                AutoSize = true,
                Font = new Font("Inter", 9.5f, FontStyle.Bold),
                ForeColor = ThemeManager.PrimaryContainer,
                Text = "SIMULATOR READY",
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            _header.Resize += delegate
            {
                _txtSearch.Left = _header.Width - 408;
                btnNotify.Left = _header.Width - 144;
                btnSettings.Left = _header.Width - 94;
                _lblSystemStatus.Left = _header.Width - 600;
                _lblSystemStatus.Top = 22;
            };

            _txtSearch.Left = _header.Width - 408;
            btnNotify.Left = _header.Width - 144;
            btnSettings.Left = _header.Width - 94;
            btnNotify.Top = 13;
            btnSettings.Top = 13;
            _lblSystemStatus.Left = _header.Width - 600;
            _lblSystemStatus.Top = 22;

            _header.Controls.Add(_tickerLabel);
            _header.Controls.Add(_lblSystemStatus);
            _header.Controls.Add(_txtSearch);
            _header.Controls.Add(btnNotify);
            _header.Controls.Add(btnSettings);
        }

        private Button CreateHeaderIconButton(string text)
        {
            var btn = new Button
            {
                Width = 36,
                Height = 36,
                Text = text,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                BackColor = ThemeManager.SurfaceContainerLowest,
                ForeColor = ThemeManager.OnSurface,
                FlatStyle = FlatStyle.Flat
            };
            btn.FlatAppearance.BorderColor = ThemeManager.BorderDefault;
            btn.FlatAppearance.MouseOverBackColor = ThemeManager.PrimaryGlowLight;
            btn.FlatAppearance.BorderSize = 1;
            StyleRounded(btn, ThemeManager.RadiusMd);
            return btn;
        }

        private void BuildContent()
        {
            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ThemeManager.Background,
                Padding = new Padding(28)
            };

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Width = 1200,
                BackColor = Color.Transparent
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            var topRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 18)
            };
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            topRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            topRow.Controls.Add(BuildPortfolioCard(), 0, 0);
            topRow.Controls.Add(BuildQuickTradeCard(), 1, 0);

            var metricsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 0, 18)
            };
            metricsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            metricsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            metricsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            metricsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            metricsRow.Controls.Add(CreateMetricCard("Available Cash", out _lblCashValue, out Label cashHint, "Ready for new orders"), 0, 0);
            metricsRow.Controls.Add(CreateMetricCard("Invested Capital", out _lblInvestedValue, out Label investedHint, "Weighted cost basis"), 1, 0);
            metricsRow.Controls.Add(CreateMetricCard("Market Exposure", out _lblExposureValue, out Label exposureHint, "Live mark-to-market"), 2, 0);
            metricsRow.Controls.Add(CreateMetricCard("Open P&L", out _lblPnlValue, out _lblPnlHint, "Unrealized performance"), 3, 0);

            var bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                BackColor = Color.Transparent
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            bottomRow.Controls.Add(BuildHoldingsCard(), 0, 0);
            bottomRow.Controls.Add(BuildRightRail(), 1, 0);

            root.Controls.Add(topRow);
            root.Controls.Add(metricsRow);
            root.Controls.Add(bottomRow);
            _contentHost.Controls.Add(root);
        }

        private Panel BuildPortfolioCard()
        {
            var card = CreateCard(360);

            var lblSection = CreateCardLabel("PORTFOLIO OVERVIEW", 30, 28, ThemeManager.TextMuted, ThemeManager.LabelCaps);
            _lblPortfolioName = new Label
            {
                Left = 30,
                Top = 56,
                AutoSize = true,
                Font = new Font("Inter", 24f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = "Alex Chen"
            };

            var liveChip = CreateChip("Live Simulator", 0, 26, ThemeManager.PrimaryContainer, Color.FromArgb(16, 0, 255, 163));
            liveChip.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            liveChip.Left = card.Width - 190;
            card.Resize += delegate
            {
                liveChip.Left = card.Width - 190;
            };

            var lblCaption = new Label
            {
                Left = 30,
                Top = 238,
                AutoSize = true,
                Font = new Font("Inter", 11f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted,
                Text = "Total Virtual Balance"
            };

            _lblPortfolioBalance = new Label
            {
                Left = 30,
                Top = 266,
                AutoSize = true,
                Font = new Font("Space Grotesk", 32f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = "$124,500.00"
            };

            _lblPortfolioChange = new Label
            {
                Left = 30,
                Top = 314,
                AutoSize = true,
                Font = new Font("Space Grotesk", 13f, FontStyle.Bold),
                ForeColor = ThemeManager.PrimaryContainer,
                Text = "+2.50% today"
            };

            _sparkPanel = new Panel
            {
                Width = 250,
                Height = 120,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Left = card.Width - 290,
                Top = card.Height - 148
            };
            _sparkPanel.Paint += SparkPanelPaint;

            var overlay = new Panel
            {
                Left = 24,
                Top = 120,
                Width = card.Width - 48,
                Height = 72,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                BackColor = Color.FromArgb(10, 255, 255, 255)
            };
            StyleRounded(overlay, ThemeManager.RadiusMd);

            _lblLastSync = new Label
            {
                Left = 18,
                Top = 16,
                AutoSize = true,
                Font = new Font("Inter", 10f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = "Waiting for market data..."
            };

            var lblOverlayHint = new Label
            {
                Left = 18,
                Top = 40,
                AutoSize = true,
                Font = new Font("Inter", 9.5f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted,
                Text = "Blended feed: crypto live, equities simulated with drift"
            };

            overlay.Controls.Add(_lblLastSync);
            overlay.Controls.Add(lblOverlayHint);

            card.Controls.Add(lblSection);
            card.Controls.Add(_lblPortfolioName);
            card.Controls.Add(liveChip);
            card.Controls.Add(overlay);
            card.Controls.Add(lblCaption);
            card.Controls.Add(_lblPortfolioBalance);
            card.Controls.Add(_lblPortfolioChange);
            card.Controls.Add(_sparkPanel);

            return card;
        }

        private Panel BuildQuickTradeCard()
        {
            var card = CreateCard(360);

            var lblTitle = CreateCardLabel("QUICK TRADE", 26, 28, ThemeManager.OnSurface, ThemeManager.LabelCaps);
            var btnMore = CreateSecondaryButton("...", 0, 22, 42, 30);
            btnMore.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMore.Left = card.Width - 68;
            card.Resize += delegate
            {
                btnMore.Left = card.Width - 68;
            };

            var toggleHost = new Panel
            {
                Left = 26,
                Top = 74,
                Width = card.Width - 52,
                Height = 58,
                BackColor = ThemeManager.SurfaceContainerLowest,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            StyleRounded(toggleHost, ThemeManager.RadiusMd);

            _btnBuy = CreateModeButton("BUY", true);
            _btnSell = CreateModeButton("SELL", false);
            _btnBuy.Left = 6;
            _btnBuy.Top = 6;
            _btnSell.Left = toggleHost.Width / 2;
            _btnSell.Top = 6;
            _btnBuy.Width = (toggleHost.Width / 2) - 12;
            _btnSell.Width = (toggleHost.Width / 2) - 12;
            _btnBuy.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _btnSell.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            toggleHost.Resize += delegate
            {
                _btnBuy.Width = (toggleHost.Width / 2) - 12;
                _btnSell.Left = toggleHost.Width / 2 + 6;
                _btnSell.Width = (toggleHost.Width / 2) - 12;
            };

            _btnBuy.Click += delegate { SetTradeMode(true); };
            _btnSell.Click += delegate { SetTradeMode(false); };
            toggleHost.Controls.Add(_btnBuy);
            toggleHost.Controls.Add(_btnSell);

            var lblAsset = CreateCardLabel("SELECT ASSET", 26, 152, ThemeManager.TextMuted, ThemeManager.LabelCaps);

            _cboAsset = new ComboBox
            {
                Left = 26,
                Top = 176,
                Width = card.Width - 52,
                Height = 42,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Space Grotesk", 10.5f, FontStyle.Regular),
                BackColor = ThemeManager.SurfaceContainerLowest,
                ForeColor = ThemeManager.OnSurface,
                FlatStyle = FlatStyle.Flat
            };

            var lblAmount = CreateCardLabel("AMOUNT (USD)", 26, 238, ThemeManager.TextMuted, ThemeManager.LabelCaps);
            _lblQuickTradeMax = new Label
            {
                Top = 238,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Space Grotesk", 9f, FontStyle.Bold),
                ForeColor = ThemeManager.PrimaryContainer,
                Text = "MAX: $0.00"
            };
            _lblQuickTradeMax.Left = card.Width - 150;
            card.Resize += delegate
            {
                _lblQuickTradeMax.Left = card.Width - 150;
            };

            var amountHost = new Panel
            {
                Left = 26,
                Top = 262,
                Width = card.Width - 52,
                Height = 54,
                BackColor = ThemeManager.SurfaceContainerLowest,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top
            };
            StyleRounded(amountHost, ThemeManager.RadiusMd);

            var lblDollar = new Label
            {
                Left = 16,
                Top = 17,
                AutoSize = true,
                Font = new Font("Space Grotesk", 12f, FontStyle.Bold),
                ForeColor = ThemeManager.TextMuted,
                Text = "$"
            };

            _txtAmount = new TextBox
            {
                Left = 36,
                Top = 14,
                Width = amountHost.Width - 106,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                BorderStyle = BorderStyle.None,
                Font = new Font("Space Grotesk", 14f, FontStyle.Regular),
                BackColor = ThemeManager.SurfaceContainerLowest,
                ForeColor = ThemeManager.OnSurface,
                Text = string.Empty
            };

            var btnAll = CreateSecondaryButton("ALL", 0, 10, 52, 34);
            btnAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAll.Left = amountHost.Width - 62;
            btnAll.Click += delegate
            {
                _txtAmount.Text = _cashBalance.ToString("N2", CultureInfo.InvariantCulture);
            };
            amountHost.Resize += delegate
            {
                _txtAmount.Width = amountHost.Width - 106;
                btnAll.Left = amountHost.Width - 62;
            };

            amountHost.Controls.Add(lblDollar);
            amountHost.Controls.Add(_txtAmount);
            amountHost.Controls.Add(btnAll);

            _lblModeHint = new Label
            {
                Left = 26,
                Top = 328,
                Width = card.Width - 52,
                Height = 34,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                Font = new Font("Inter", 9.5f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted,
                Text = "Buy mode uses your available cash balance."
            };

            _btnExecute = CreateAccentButton("EXECUTE TRADE", 26, 0, card.Width - 52, 48);
            _btnExecute.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            _btnExecute.Top = card.Height - 74;
            card.Resize += delegate
            {
                _btnExecute.Top = card.Height - 74;
                _btnExecute.Width = card.Width - 52;
            };
            _btnExecute.Click += BtnExecuteClick;

            card.Controls.Add(lblTitle);
            card.Controls.Add(btnMore);
            card.Controls.Add(toggleHost);
            card.Controls.Add(lblAsset);
            card.Controls.Add(_cboAsset);
            card.Controls.Add(lblAmount);
            card.Controls.Add(_lblQuickTradeMax);
            card.Controls.Add(amountHost);
            card.Controls.Add(_lblModeHint);
            card.Controls.Add(_btnExecute);

            SetTradeMode(true);

            return card;
        }

        private Panel BuildHoldingsCard()
        {
            var card = CreateCard(560);
            card.Margin = new Padding(0, 0, 18, 0);

            var header = BuildCardHeader(card, "CURRENT ASSET HOLDINGS");
            var btnExport = CreateSecondaryButton("EXPORT", 0, 18, 84, 32);
            btnExport.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnExport.Left = header.Width - 104;
            header.Resize += delegate
            {
                btnExport.Left = header.Width - 104;
            };
            btnExport.Click += ExportPortfolioClick;
            header.Controls.Add(btnExport);

            _holdingsGrid = CreateGrid();
            _holdingsGrid.Dock = DockStyle.Fill;
            _holdingsGrid.AutoGenerateColumns = false;
            _holdingsGrid.Columns.Add(CreateTextColumn("AssetDisplay", "Asset Name", 190));
            _holdingsGrid.Columns.Add(CreateTextColumn("Quantity", "Quantity", 100, DataGridViewContentAlignment.MiddleRight));
            _holdingsGrid.Columns.Add(CreateTextColumn("AvgPrice", "Avg. Price", 120, DataGridViewContentAlignment.MiddleRight));
            _holdingsGrid.Columns.Add(CreateTextColumn("CurrentValue", "Current Value", 130, DataGridViewContentAlignment.MiddleRight));
            _holdingsGrid.Columns.Add(CreateTextColumn("Change24h", "24H Change", 110, DataGridViewContentAlignment.MiddleRight));

            _holdingsGrid.CellFormatting += HoldingsGridCellFormatting;
            _holdingsGrid.DataBindingComplete += delegate
            {
                ClearGridSelection(_holdingsGrid);
            };

            card.Controls.Add(_holdingsGrid);
            card.Controls.Add(header);
            return card;
        }

        private Panel BuildRightRail()
        {
            var rail = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                BackColor = Color.Transparent
            };
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 54f));
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 46f));

            stack.Controls.Add(BuildTransactionsCard(), 0, 0);
            stack.Controls.Add(BuildLeaderboardCard(), 0, 1);

            rail.Controls.Add(stack);
            return rail;
        }

        private Panel BuildTransactionsCard()
        {
            var card = CreateCard(270);
            card.Margin = new Padding(0, 0, 0, 18);

            var header = BuildCardHeader(card, "RECENT EXECUTIONS");
            _transactionsGrid = CreateGrid();
            _transactionsGrid.Dock = DockStyle.Fill;
            _transactionsGrid.AutoGenerateColumns = false;
            _transactionsGrid.Columns.Add(CreateTextColumn("Date", "Time", 120));
            _transactionsGrid.Columns.Add(CreateTextColumn("Side", "Side", 70));
            _transactionsGrid.Columns.Add(CreateTextColumn("Symbol", "Asset", 70));
            _transactionsGrid.Columns.Add(CreateTextColumn("Total", "Total", 100, DataGridViewContentAlignment.MiddleRight));
            _transactionsGrid.CellFormatting += TransactionsGridCellFormatting;
            _transactionsGrid.DataBindingComplete += delegate
            {
                ClearGridSelection(_transactionsGrid);
            };

            card.Controls.Add(_transactionsGrid);
            card.Controls.Add(header);
            return card;
        }

        private Panel BuildLeaderboardCard()
        {
            var card = CreateCard(230);

            var header = BuildCardHeader(card, "SIMULATOR LEADERBOARD");
            _leaderboardGrid = CreateGrid();
            _leaderboardGrid.Dock = DockStyle.Fill;
            _leaderboardGrid.AutoGenerateColumns = false;
            _leaderboardGrid.Columns.Add(CreateTextColumn("Rank", "#", 40, DataGridViewContentAlignment.MiddleCenter));
            _leaderboardGrid.Columns.Add(CreateTextColumn("Trader", "Trader", 120));
            _leaderboardGrid.Columns.Add(CreateTextColumn("TotalWealth", "Total Wealth", 130, DataGridViewContentAlignment.MiddleRight));
            _leaderboardGrid.CellFormatting += LeaderboardGridCellFormatting;
            _leaderboardGrid.DataBindingComplete += delegate
            {
                ClearGridSelection(_leaderboardGrid);
            };

            card.Controls.Add(_leaderboardGrid);
            card.Controls.Add(header);
            return card;
        }

        private Panel CreateMetricCard(string title, out Label valueLabel, out Label hintLabel, string hint)
        {
            var card = CreateCard(112);
            card.Margin = new Padding(0, 0, 18, 0);

            var lblTitle = new Label
            {
                Left = 20,
                Top = 18,
                AutoSize = true,
                Font = ThemeManager.LabelCaps,
                ForeColor = ThemeManager.TextMuted,
                Text = title.ToUpperInvariant()
            };

            valueLabel = new Label
            {
                Left = 20,
                Top = 46,
                AutoSize = true,
                Font = new Font("Space Grotesk", 17f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = "$0.00"
            };

            hintLabel = new Label
            {
                Left = 20,
                Top = 78,
                AutoSize = true,
                Font = new Font("Inter", 9.5f, FontStyle.Regular),
                ForeColor = ThemeManager.TextMuted,
                Text = hint
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(valueLabel);
            card.Controls.Add(hintLabel);
            return card;
        }

        private Panel BuildCardHeader(Control owner, string title)
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 66,
                BackColor = ThemeManager.TableHeaderBackground
            };

            header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(ThemeManager.BorderDefault))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }
            };

            var lblTitle = new Label
            {
                Left = 24,
                Top = 24,
                AutoSize = true,
                Font = new Font("Space Grotesk", 10f, FontStyle.Bold),
                ForeColor = ThemeManager.OnSurface,
                Text = title
            };

            header.Controls.Add(lblTitle);
            return header;
        }

        private Panel CreateCard(int minHeight)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.SurfaceContainer,
                Margin = new Padding(0),
                MinimumSize = new Size(0, minHeight),
                Padding = new Padding(0)
            };

            StyleRounded(panel, ThemeManager.RadiusLg);

            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                using (var path = ThemeManager.RoundedRect(bounds, ThemeManager.RadiusLg))
                using (var fill = new SolidBrush(ThemeManager.SurfaceContainer))
                using (var border = new Pen(ThemeManager.BorderDefault))
                using (var glow = new LinearGradientBrush(bounds, Color.FromArgb(12, 0, 255, 163), Color.Transparent, 35f))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.FillRectangle(glow, 1, 1, Math.Max(1, panel.Width - 2), Math.Min(panel.Height / 3, 130));
                    e.Graphics.DrawPath(border, path);
                }
            };

            return panel;
        }

        private Button CreateAccentButton(string text, int left, int top, int width, int height)
        {
            var button = new Button
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                Font = new Font("Space Grotesk", 10f, FontStyle.Bold),
                BackColor = ThemeManager.PrimaryContainer,
                ForeColor = ThemeManager.OnPrimaryContainer,
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, ThemeManager.PrimaryContainer);
            StyleRounded(button, ThemeManager.RadiusMd);
            return button;
        }

        private Button CreateSecondaryButton(string text, int left, int top, int width, int height)
        {
            var button = new Button
            {
                Text = text,
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                Font = new Font("Space Grotesk", 9.5f, FontStyle.Bold),
                BackColor = ThemeManager.SurfaceContainerLowest,
                ForeColor = ThemeManager.OnSurface,
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderColor = ThemeManager.BorderDefault;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = ThemeManager.PrimaryGlowLight;
            StyleRounded(button, ThemeManager.RadiusMd);
            return button;
        }

        private Button CreateModeButton(string text, bool active)
        {
            var button = new Button
            {
                Text = text,
                Height = 44,
                Font = new Font("Space Grotesk", 10f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            button.FlatAppearance.BorderSize = 1;
            StyleRounded(button, ThemeManager.RadiusMd);

            if (active)
            {
                button.BackColor = Color.FromArgb(22, 0, 255, 163);
                button.ForeColor = ThemeManager.PrimaryContainer;
                button.FlatAppearance.BorderColor = ThemeManager.PrimaryContainer;
            }
            else
            {
                button.BackColor = Color.Transparent;
                button.ForeColor = ThemeManager.TextMuted;
                button.FlatAppearance.BorderColor = ThemeManager.BorderDefault;
            }

            return button;
        }

        private Control CreateChip(string text, int left, int top, Color textColor, Color background)
        {
            var panel = new Panel
            {
                Left = left,
                Top = top,
                Width = 160,
                Height = 34,
                BackColor = background
            };
            StyleRounded(panel, ThemeManager.RadiusMd);

            panel.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (var pen = new Pen(Color.FromArgb(55, textColor)))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };

            var dot = new Panel
            {
                Left = 14,
                Top = 13,
                Width = 8,
                Height = 8,
                BackColor = textColor
            };
            StyleRounded(dot, 4);

            var lbl = new Label
            {
                Left = 28,
                Top = 8,
                AutoSize = true,
                Font = new Font("Space Grotesk", 10f, FontStyle.Bold),
                ForeColor = textColor,
                Text = text
            };

            panel.Controls.Add(dot);
            panel.Controls.Add(lbl);
            return panel;
        }

        private Label CreateCardLabel(string text, int left, int top, Color color, Font font)
        {
            return new Label
            {
                Left = left,
                Top = top,
                AutoSize = true,
                Text = text,
                ForeColor = color,
                Font = font
            };
        }

        private DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                BackgroundColor = ThemeManager.SurfaceContainer,
                BorderStyle = BorderStyle.None,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical
            };
            ThemeManager.StyleDataGridView(grid);
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            return grid;
        }

        private DataGridViewTextBoxColumn CreateTextColumn(string propertyName, string headerText, int fillWeight, DataGridViewContentAlignment alignment)
        {
            var column = new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = headerText,
                FillWeight = fillWeight,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            column.DefaultCellStyle.Alignment = alignment;
            return column;
        }

        private DataGridViewTextBoxColumn CreateTextColumn(string propertyName, string headerText, int fillWeight)
        {
            return CreateTextColumn(propertyName, headerText, fillWeight, DataGridViewContentAlignment.MiddleLeft);
        }

        private void LoadDashboardData()
        {
            string userName = _db.GetUserName(CurrentUserId);
            _lblUserName.Text = userName;
            _lblPortfolioName.Text = userName;
            _cashBalance = _db.GetUserBalance(CurrentUserId);

            LoadPortfolioTable();
            LoadTransactions();
            LoadLeaderboard();
            RefreshPortfolioSummary();
            FillTradeAssets();
        }

        private void LoadPortfolioTable()
        {
            DataTable raw = _db.GetPortfolio(CurrentUserId);
            _portfolioTable = BuildPortfolioViewTable(raw);
            _portfolioView = new DataView(_portfolioTable);
            _holdingsGrid.DataSource = _portfolioView;
            ApplyHoldingsFilter();
        }

        private void LoadTransactions()
        {
            DataTable transactions = _db.GetTransactionHistory(CurrentUserId, 8);
            var view = new DataView(BuildTransactionsViewTable(transactions));
            _transactionsGrid.DataSource = view;
        }

        private void LoadLeaderboard()
        {
            DataTable leaderboard = _db.GetLeaderboard(6);
            _leaderboardGrid.DataSource = new DataView(BuildLeaderboardViewTable(leaderboard));
        }

        private void RefreshPortfolioSummary()
        {
            if (_portfolioTable == null)
            {
                return;
            }

            _investedValue = 0m;
            _portfolioMarketValue = 0m;
            decimal weightedChange = 0m;
            int positions = 0;

            foreach (DataRow row in _portfolioTable.Rows)
            {
                decimal quantity = Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture);
                decimal avgPrice = Convert.ToDecimal(row["AvgPrice"], CultureInfo.InvariantCulture);
                decimal currentValue = Convert.ToDecimal(row["CurrentValue"], CultureInfo.InvariantCulture);
                decimal change24h = Convert.ToDecimal(row["Change24h"], CultureInfo.InvariantCulture);

                _investedValue += quantity * avgPrice;
                _portfolioMarketValue += currentValue;
                weightedChange += currentValue * (change24h / 100m);
                positions++;
            }

            decimal totalBalance = _cashBalance + _portfolioMarketValue;
            decimal pnl = _portfolioMarketValue - _investedValue;
            decimal pnlPercent = _investedValue <= 0m ? 0m : (pnl / _investedValue) * 100m;
            decimal dailyPercent = _portfolioMarketValue <= 0m ? 0m : (weightedChange / _portfolioMarketValue) * 100m;

            _lblPortfolioBalance.Text = FormatCurrency(totalBalance);
            _lblPortfolioChange.Text = string.Format(CultureInfo.InvariantCulture, "{0}{1:F2}% today", dailyPercent >= 0m ? "+" : string.Empty, dailyPercent);
            _lblPortfolioChange.ForeColor = dailyPercent >= 0m ? ThemeManager.PrimaryContainer : ThemeManager.Error;

            _lblCashValue.Text = FormatCurrency(_cashBalance);
            _lblInvestedValue.Text = FormatCurrency(_investedValue);
            _lblExposureValue.Text = FormatCurrency(_portfolioMarketValue);
            _lblPnlValue.Text = string.Format(CultureInfo.InvariantCulture, "{0}{1}", pnl >= 0m ? "+" : "-", FormatCurrency(Math.Abs(pnl)));
            _lblPnlValue.ForeColor = pnl >= 0m ? ThemeManager.PrimaryContainer : ThemeManager.Error;
            _lblPnlHint.Text = string.Format(CultureInfo.InvariantCulture, "{0}{1:F2}% unrealized | {2} positions", pnlPercent >= 0m ? "+" : string.Empty, pnlPercent, positions);
            _lblPnlHint.ForeColor = pnl >= 0m ? ThemeManager.PrimaryContainer : ThemeManager.Error;
            _lblQuickTradeMax.Text = "MAX: " + FormatCurrency(_cashBalance);

            _sparkValues.Add(totalBalance);
            while (_sparkValues.Count > 14)
            {
                _sparkValues.RemoveAt(0);
            }

            _sparkPanel.Invalidate();
        }

        private DataTable BuildPortfolioViewTable(DataTable raw)
        {
            var table = new DataTable();
            table.Columns.Add("Symbol");
            table.Columns.Add("AssetName");
            table.Columns.Add("AssetDisplay");
            table.Columns.Add("Quantity", typeof(decimal));
            table.Columns.Add("AvgPrice", typeof(decimal));
            table.Columns.Add("CurrentValue", typeof(decimal));
            table.Columns.Add("Change24h", typeof(decimal));

            foreach (DataRow row in raw.Rows)
            {
                string symbol = GetColumnValue(row, "Asset");
                string assetName = GetColumnValue(row, "Asset Name");
                if (string.IsNullOrWhiteSpace(assetName))
                {
                    assetName = symbol;
                }

                decimal quantity = GetDecimalValue(row, "Quantity");
                decimal avgPrice = GetDecimalValue(row, "Avg. Price");
                decimal currentValue = GetDecimalValue(row, "Current Value");
                decimal change24h = GetDecimalValue(row, "24h Change");

                table.Rows.Add(
                    symbol,
                    assetName,
                    assetName + Environment.NewLine + symbol,
                    quantity,
                    avgPrice,
                    currentValue,
                    change24h);
            }

            return table;
        }

        private DataTable BuildTransactionsViewTable(DataTable raw)
        {
            var table = new DataTable();
            table.Columns.Add("Date");
            table.Columns.Add("Side");
            table.Columns.Add("Symbol");
            table.Columns.Add("Total", typeof(decimal));

            foreach (DataRow row in raw.Rows)
            {
                DateTime date = DateTime.MinValue;
                if (HasColumn(row.Table, "Date"))
                {
                    date = Convert.ToDateTime(row["Date"], CultureInfo.InvariantCulture);
                }
                else if (HasColumn(row.Table, "Tarih"))
                {
                    date = Convert.ToDateTime(row["Tarih"], CultureInfo.InvariantCulture);
                }

                string side = HasColumn(row.Table, "Side") ? GetColumnValue(row, "Side") : GetColumnValue(row, "Islem");
                string symbol = HasColumn(row.Table, "Symbol") ? GetColumnValue(row, "Symbol") : GetColumnValue(row, "Sembol");
                decimal total = HasColumn(row.Table, "Total") ? GetDecimalValue(row, "Total") : GetDecimalValue(row, "Toplam");

                table.Rows.Add(date.ToString("dd MMM  HH:mm", CultureInfo.InvariantCulture), side, symbol, total);
            }

            return table;
        }

        private DataTable BuildLeaderboardViewTable(DataTable raw)
        {
            var table = new DataTable();
            table.Columns.Add("Rank", typeof(int));
            table.Columns.Add("Trader");
            table.Columns.Add("TotalWealth", typeof(decimal));

            foreach (DataRow row in raw.Rows)
            {
                int rank = HasColumn(row.Table, "Rank") ? Convert.ToInt32(row["Rank"], CultureInfo.InvariantCulture) : Convert.ToInt32(row["Sira"], CultureInfo.InvariantCulture);
                string trader = HasColumn(row.Table, "Trader") ? GetColumnValue(row, "Trader") : GetColumnValue(row, "Kullanici");
                decimal wealth = HasColumn(row.Table, "Total Wealth") ? GetDecimalValue(row, "Total Wealth") : GetDecimalValue(row, "Toplam Varlik");
                table.Rows.Add(rank, trader, wealth);
            }

            return table;
        }

        private void FillTradeAssets()
        {
            string selected = _cboAsset.SelectedItem as string;
            var assets = new List<string>();

            foreach (string symbol in _defaultSymbols)
            {
                assets.Add(symbol);
            }

            if (_portfolioTable != null)
            {
                foreach (DataRow row in _portfolioTable.Rows)
                {
                    string symbol = GetColumnValue(row, "Symbol");
                    if (!assets.Contains(symbol))
                    {
                        assets.Add(symbol);
                    }
                }
            }

            if (_lastMarketData != null)
            {
                foreach (MarketData market in _lastMarketData)
                {
                    if (!assets.Contains(market.Symbol))
                    {
                        assets.Add(market.Symbol);
                    }
                }
            }

            assets = assets.Distinct().ToList();
            _cboAsset.BeginUpdate();
            _cboAsset.Items.Clear();
            foreach (string symbol in assets)
            {
                string name = ResolveAssetName(symbol);
                _cboAsset.Items.Add(symbol + " - " + name);
            }
            _cboAsset.EndUpdate();

            if (_cboAsset.Items.Count == 0)
            {
                return;
            }

            int selectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(selected))
            {
                for (int i = 0; i < _cboAsset.Items.Count; i++)
                {
                    if (string.Equals(Convert.ToString(_cboAsset.Items[i]), selected, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = i;
                        break;
                    }
                }
            }

            _cboAsset.SelectedIndex = selectedIndex;
        }

        private void StartTicker()
        {
            _tickerTimer = new Timer { Interval = 140 };
            _tickerTimer.Tick += delegate
            {
                if (string.IsNullOrWhiteSpace(_tickerText))
                {
                    return;
                }

                _tickerIndex = (_tickerIndex + 1) % _tickerText.Length;
                string left = _tickerText.Substring(_tickerIndex);
                string right = _tickerText.Substring(0, _tickerIndex);
                _tickerLabel.Text = left + "     " + right;
            };
            _tickerTimer.Start();
        }

        private void StartMarketUpdates()
        {
            _marketTimer = new Timer { Interval = 8000 };
            _marketTimer.Tick += async delegate
            {
                await UpdateMarketDataAsync();
            };

            Shown += async delegate
            {
                await UpdateMarketDataAsync();
            };

            _marketTimer.Start();
        }

        private async System.Threading.Tasks.Task UpdateMarketDataAsync()
        {
            try
            {
                var prices = await MarketDataService.GetLivePricesAsync();
                if (prices == null || prices.Count == 0)
                {
                    return;
                }

                _lastMarketData = prices;
                UpdateTickerText(prices);
                ApplyMarketPrices(prices);
                FillTradeAssets();
                _lblLastSync.Text = "Last sync: " + DateTime.Now.ToString("dd MMM yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                _lblSystemStatus.Text = _db.IsOnline ? "LIVE FEED + SQL ONLINE" : "LIVE FEED + OFFLINE SIM";
            }
            catch (Exception ex)
            {
                _lblSystemStatus.Text = "FALLBACK FEED ACTIVE";
                _lblLastSync.Text = "Feed warning: " + ex.Message;
            }
        }

        private void UpdateTickerText(List<MarketData> prices)
        {
            var parts = new List<string>();
            parts.Add("MARKET DATA");

            foreach (MarketData data in prices.Take(8))
            {
                string sign = data.ChangePercent >= 0m ? "+" : string.Empty;
                parts.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} {1}{2:F2}%",
                    data.Symbol,
                    sign,
                    data.ChangePercent));
            }

            _tickerText = "   " + string.Join("       ", parts) + "   ";
        }

        private void ApplyMarketPrices(List<MarketData> prices)
        {
            if (_portfolioTable == null)
            {
                return;
            }

            foreach (DataRow row in _portfolioTable.Rows)
            {
                string symbol = GetColumnValue(row, "Symbol");
                MarketData live = prices.FirstOrDefault(delegate(MarketData item)
                {
                    return string.Equals(item.Symbol, symbol, StringComparison.OrdinalIgnoreCase);
                });

                if (live == null)
                {
                    continue;
                }

                decimal quantity = Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture);
                row["CurrentValue"] = Math.Round(quantity * live.Price, 2);
                row["Change24h"] = Math.Round(live.ChangePercent, 2);
            }

            RefreshPortfolioSummary();
            _holdingsGrid.Refresh();
        }

        private void ApplyHoldingsFilter()
        {
            if (_portfolioView == null)
            {
                return;
            }

            string query = _txtSearch.Text.Trim();
            if (string.Equals(query, "Search holdings...", StringComparison.Ordinal))
            {
                query = string.Empty;
            }

            if (string.IsNullOrWhiteSpace(query))
            {
                _portfolioView.RowFilter = string.Empty;
                return;
            }

            string safe = query.Replace("'", "''");
            _portfolioView.RowFilter =
                "AssetDisplay LIKE '%" + safe + "%' OR Symbol LIKE '%" + safe + "%' OR AssetName LIKE '%" + safe + "%'";
        }

        private void SetTradeMode(bool buy)
        {
            _isBuyMode = buy;

            ApplyModeButtonStyle(_btnBuy, buy, ThemeManager.PrimaryContainer);
            ApplyModeButtonStyle(_btnSell, !buy, ThemeManager.Error);

            if (buy)
            {
                _btnExecute.Text = "EXECUTE BUY";
                _btnExecute.BackColor = ThemeManager.PrimaryContainer;
                _btnExecute.ForeColor = ThemeManager.OnPrimaryContainer;
                _lblModeHint.Text = "Buy mode uses your available cash balance.";
                _lblModeHint.ForeColor = ThemeManager.TextMuted;
            }
            else
            {
                _btnExecute.Text = "EXECUTE SELL";
                _btnExecute.BackColor = ThemeManager.Error;
                _btnExecute.ForeColor = Color.FromArgb(28, 16, 16);
                _lblModeHint.Text = "Sell mode closes part of your existing position value.";
                _lblModeHint.ForeColor = ThemeManager.Error;
            }
        }

        private void ApplyModeButtonStyle(Button button, bool active, Color accent)
        {
            if (active)
            {
                button.BackColor = Color.FromArgb(24, accent);
                button.ForeColor = accent;
                button.FlatAppearance.BorderColor = accent;
            }
            else
            {
                button.BackColor = Color.Transparent;
                button.ForeColor = ThemeManager.TextMuted;
                button.FlatAppearance.BorderColor = ThemeManager.BorderDefault;
            }
        }

        private void BtnExecuteClick(object sender, EventArgs e)
        {
            decimal amount = ParseAmount(_txtAmount.Text);
            if (amount <= 0m)
            {
                MessageBox.Show("Enter a valid USD amount before submitting the trade.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string symbol = GetSelectedSymbol();
            if (string.IsNullOrWhiteSpace(symbol))
            {
                MessageBox.Show("Select an asset first.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_isBuyMode && amount > _cashBalance)
            {
                MessageBox.Show("The amount is higher than your available cash balance.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                bool ok = _db.ExecuteTrade(CurrentUserId, symbol, amount, _isBuyMode ? "BUY" : "SELL");
                if (!ok)
                {
                    return;
                }

                MessageBox.Show(
                    string.Format(CultureInfo.InvariantCulture, "{0} order for {1} was executed successfully.", _isBuyMode ? "Buy" : "Sell", symbol),
                    "Trade Confirmed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                _txtAmount.Clear();
                LoadDashboardData();

                if (_lastMarketData != null && _lastMarketData.Count > 0)
                {
                    ApplyMarketPrices(_lastMarketData);
                }
            }
            catch (ApplicationException ex)
            {
                MessageBox.Show(ex.Message, "Trade Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unexpected trade error: " + ex.Message, "Trade Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportPortfolioClick(object sender, EventArgs e)
        {
            if (_portfolioTable == null || _portfolioTable.Rows.Count == 0)
            {
                MessageBox.Show("There is no portfolio data to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string fileName = "portfolio-export-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv";
            string filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);

            using (var writer = new StreamWriter(filePath, false))
            {
                writer.WriteLine("Symbol,AssetName,Quantity,AvgPrice,CurrentValue,Change24h");
                foreach (DataRow row in _portfolioTable.Rows)
                {
                    writer.WriteLine(string.Join(",",
                        EscapeCsv(GetColumnValue(row, "Symbol")),
                        EscapeCsv(GetColumnValue(row, "AssetName")),
                        Convert.ToDecimal(row["Quantity"], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                        Convert.ToDecimal(row["AvgPrice"], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                        Convert.ToDecimal(row["CurrentValue"], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
                        Convert.ToDecimal(row["Change24h"], CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)));
                }
            }

            MessageBox.Show("Portfolio exported to:\n" + filePath, "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void HoldingsGridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (_holdingsGrid.Columns[e.ColumnIndex].DataPropertyName == "AssetDisplay" && e.Value != null)
            {
                e.CellStyle.WrapMode = DataGridViewTriState.True;
                e.CellStyle.Font = new Font("Inter", 10.5f, FontStyle.Bold);
            }

            if (_holdingsGrid.Columns[e.ColumnIndex].DataPropertyName == "Quantity" && e.Value != null)
            {
                decimal value = Convert.ToDecimal(e.Value, CultureInfo.InvariantCulture);
                e.Value = value >= 10m ? value.ToString("N2", CultureInfo.InvariantCulture) : value.ToString("N4", CultureInfo.InvariantCulture);
                e.FormattingApplied = true;
            }

            if ((_holdingsGrid.Columns[e.ColumnIndex].DataPropertyName == "AvgPrice" ||
                 _holdingsGrid.Columns[e.ColumnIndex].DataPropertyName == "CurrentValue") && e.Value != null)
            {
                e.Value = FormatCurrency(Convert.ToDecimal(e.Value, CultureInfo.InvariantCulture));
                e.FormattingApplied = true;
            }

            if (_holdingsGrid.Columns[e.ColumnIndex].DataPropertyName == "Change24h" && e.Value != null)
            {
                decimal value = Convert.ToDecimal(e.Value, CultureInfo.InvariantCulture);
                e.Value = string.Format(CultureInfo.InvariantCulture, "{0}{1:F2}%", value >= 0m ? "+" : string.Empty, value);
                e.CellStyle.ForeColor = value >= 0m ? ThemeManager.PrimaryContainer : ThemeManager.Error;
                e.FormattingApplied = true;
            }
        }

        private void TransactionsGridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string property = _transactionsGrid.Columns[e.ColumnIndex].DataPropertyName;
            if (property == "Side" && e.Value != null)
            {
                string side = Convert.ToString(e.Value);
                e.CellStyle.ForeColor = string.Equals(side, "BUY", StringComparison.OrdinalIgnoreCase) ? ThemeManager.PrimaryContainer : ThemeManager.Error;
                e.CellStyle.Font = new Font("Space Grotesk", 9.5f, FontStyle.Bold);
            }

            if (property == "Total" && e.Value != null)
            {
                e.Value = FormatCurrency(Convert.ToDecimal(e.Value, CultureInfo.InvariantCulture));
                e.FormattingApplied = true;
            }
        }

        private void LeaderboardGridCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            string property = _leaderboardGrid.Columns[e.ColumnIndex].DataPropertyName;
            if (property == "TotalWealth" && e.Value != null)
            {
                e.Value = FormatCurrency(Convert.ToDecimal(e.Value, CultureInfo.InvariantCulture));
                e.FormattingApplied = true;
            }

            if (property == "Rank" && e.Value != null)
            {
                int rank = Convert.ToInt32(e.Value, CultureInfo.InvariantCulture);
                e.CellStyle.ForeColor = rank == 1 ? ThemeManager.PrimaryContainer : ThemeManager.OnSurface;
                e.CellStyle.Font = new Font("Space Grotesk", 9.5f, FontStyle.Bold);
            }
        }

        private void SparkPanelPaint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.Clear(Color.Transparent);

            if (_sparkValues.Count == 0)
            {
                return;
            }

            decimal min = _sparkValues.Min();
            decimal max = _sparkValues.Max();
            decimal range = Math.Max(1m, max - min);
            int count = _sparkValues.Count;
            int gap = 8;
            int barWidth = Math.Max(10, (_sparkPanel.Width - ((count - 1) * gap)) / count);

            for (int i = 0; i < count; i++)
            {
                decimal normalized = (_sparkValues[i] - min) / range;
                int height = 22 + (int)((_sparkPanel.Height - 30) * normalized);
                int x = i * (barWidth + gap);
                int y = _sparkPanel.Height - height;
                bool isLast = i == count - 1;

                using (var brush = new SolidBrush(isLast ? ThemeManager.PrimaryContainer : Color.FromArgb(46, ThemeManager.PrimaryContainer)))
                {
                    e.Graphics.FillRectangle(brush, x, y, barWidth, height);
                }
            }
        }

        private void SearchBoxEnter(object sender, EventArgs e)
        {
            if (string.Equals(_txtSearch.Text, "Search holdings...", StringComparison.Ordinal))
            {
                _txtSearch.Text = string.Empty;
                _txtSearch.ForeColor = ThemeManager.OnSurface;
            }
        }

        private void SearchBoxLeave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtSearch.Text))
            {
                _txtSearch.Text = "Search holdings...";
                _txtSearch.ForeColor = ThemeManager.TextMuted;
            }
        }

        private string GetSelectedSymbol()
        {
            string selected = _cboAsset.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(selected))
            {
                return string.Empty;
            }

            string[] parts = selected.Split('-');
            return parts.Length == 0 ? string.Empty : parts[0].Trim();
        }

        private decimal ParseAmount(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return 0m;
            }

            string cleaned = input.Replace("$", string.Empty).Replace(",", string.Empty).Trim();
            decimal amount;
            if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out amount))
            {
                return amount;
            }

            if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.CurrentCulture, out amount))
            {
                return amount;
            }

            return 0m;
        }

        private string ResolveAssetName(string symbol)
        {
            DataRow row = null;
            if (_portfolioTable != null)
            {
                row = _portfolioTable.AsEnumerable().FirstOrDefault(delegate(DataRow item)
                {
                    return string.Equals(GetColumnValue(item, "Symbol"), symbol, StringComparison.OrdinalIgnoreCase);
                });
            }

            if (row != null)
            {
                return GetColumnValue(row, "AssetName");
            }

            MarketData live = _lastMarketData.FirstOrDefault(delegate(MarketData item)
            {
                return string.Equals(item.Symbol, symbol, StringComparison.OrdinalIgnoreCase);
            });

            if (live != null)
            {
                return live.Name;
            }

            switch ((symbol ?? string.Empty).ToUpperInvariant())
            {
                case "BTC":
                    return "Bitcoin";
                case "ETH":
                    return "Ethereum";
                case "SOL":
                    return "Solana";
                case "TSLA":
                    return "Tesla Inc.";
                case "NVDA":
                    return "NVIDIA Corp.";
                case "AAPL":
                    return "Apple Inc.";
                default:
                    return symbol;
            }
        }

        private static string FormatCurrency(decimal value)
        {
            return value.ToString("$#,##0.00", CultureInfo.InvariantCulture);
        }

        private static string GetColumnValue(DataRow row, string columnName)
        {
            if (!HasColumn(row.Table, columnName))
            {
                return string.Empty;
            }

            return Convert.ToString(row[columnName], CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static decimal GetDecimalValue(DataRow row, string columnName)
        {
            if (!HasColumn(row.Table, columnName) || row[columnName] == DBNull.Value)
            {
                return 0m;
            }

            return Convert.ToDecimal(row[columnName], CultureInfo.InvariantCulture);
        }

        private static bool HasColumn(DataTable table, string columnName)
        {
            return table != null && table.Columns.Contains(columnName);
        }

        private static string EscapeCsv(string value)
        {
            if (value == null)
            {
                return "\"\"";
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void ClearGridSelection(DataGridView grid)
        {
            if (grid.Rows.Count > 0)
            {
                grid.ClearSelection();
                grid.CurrentCell = null;
            }
        }

        private static void StyleRounded(Control control, int radius)
        {
            control.Resize += delegate
            {
                if (control.Width <= 0 || control.Height <= 0)
                {
                    return;
                }

                using (GraphicsPath path = ThemeManager.RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
                {
                    control.Region = new Region(path);
                }
            };

            if (control.Width > 0 && control.Height > 0)
            {
                using (GraphicsPath path = ThemeManager.RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
                {
                    control.Region = new Region(path);
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_marketTimer != null)
            {
                _marketTimer.Stop();
                _marketTimer.Dispose();
            }

            if (_tickerTimer != null)
            {
                _tickerTimer.Stop();
                _tickerTimer.Dispose();
            }

            base.OnFormClosed(e);
        }
    }
}
