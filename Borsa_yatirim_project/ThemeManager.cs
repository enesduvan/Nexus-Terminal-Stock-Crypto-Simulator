using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Borsa_yatirim_project
{
    /// <summary>
    /// Nexus Terminal – Central design token registry.
    /// All colors are sourced directly from DESIGN.md to guarantee a single
    /// source of truth across every form and control in the application.
    /// </summary>
    public static class ThemeManager
    {
        // ──────────────────────────────────────────────────────────────
        // SURFACE HIERARCHY  (dark navy layering)
        // ──────────────────────────────────────────────────────────────

        /// <summary>Level 0 – deepest canvas  (#0b0e14)</summary>
        public static readonly Color SurfaceContainerLowest = ColorFromHex("#0b0e14");

        /// <summary>Level 0 – background / surface  (#10131a)</summary>
        public static readonly Color Background = ColorFromHex("#10131a");

        /// <summary>Level 0 – surface-dim  (#10131a)</summary>
        public static readonly Color Surface = ColorFromHex("#10131a");

        /// <summary>Level 1 – sidebar / header bar  (#151921)</summary>
        public static readonly Color SidebarBackground = ColorFromHex("#151921");

        /// <summary>Level 1 – surface-container-low  (#191c22)</summary>
        public static readonly Color SurfaceContainerLow = ColorFromHex("#191c22");

        /// <summary>Level 2 – primary card / bento panel  (#1d2026)</summary>
        public static readonly Color SurfaceContainer = ColorFromHex("#1d2026");

        /// <summary>Level 2 – table header row  (#181c24)</summary>
        public static readonly Color TableHeaderBackground = ColorFromHex("#181c24");

        /// <summary>Level 3 – elevated element  (#272a31)</summary>
        public static readonly Color SurfaceContainerHigh = ColorFromHex("#272a31");

        /// <summary>Level 4 – highest tonal surface / surface-variant  (#32353c)</summary>
        public static readonly Color SurfaceContainerHighest = ColorFromHex("#32353c");

        // ──────────────────────────────────────────────────────────────
        // TEXT / ON-SURFACE
        // ──────────────────────────────────────────────────────────────

        /// <summary>Primary text on dark surfaces  (#e1e2eb)</summary>
        public static readonly Color OnSurface = ColorFromHex("#e1e2eb");

        /// <summary>Secondary / variant text  (#b9cbbd)</summary>
        public static readonly Color OnSurfaceVariant = ColorFromHex("#b9cbbd");

        /// <summary>Muted / disabled text  (~slate-500 equivalent)</summary>
        public static readonly Color TextMuted = ColorFromHex("#64748b");

        // ──────────────────────────────────────────────────────────────
        // ACCENT COLORS
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// BUY / POSITIVE / PRIMARY ACTION – neon green (#00ffa3).
        /// Use for: buy buttons, upward price trends, active nav indicator,
        /// focus borders, sparkline bars.
        /// </summary>
        public static readonly Color PrimaryContainer = ColorFromHex("#00ffa3");

        /// <summary>Dim variant of primary (#00e290) – sparklines, tint overlays</summary>
        public static readonly Color PrimaryFixedDim = ColorFromHex("#00e290");

        /// <summary>Text placed on a PrimaryContainer background (#003920 – very dark green)</summary>
        public static readonly Color OnPrimaryContainer = ColorFromHex("#003920");

        /// <summary>
        /// SELL / NEGATIVE / ERROR – soft red (#ffb4ab).
        /// Use for: sell buttons, downward price changes, error states.
        /// </summary>
        public static readonly Color Error = ColorFromHex("#ffb4ab");

        /// <summary>Error container background (#93000a)</summary>
        public static readonly Color ErrorContainer = ColorFromHex("#93000a");

        // ──────────────────────────────────────────────────────────────
        // BORDERS / OUTLINES
        // ──────────────────────────────────────────────────────────────

        /// <summary>Subtle 1-px card border – white at ~6 % opacity</summary>
        public static readonly Color BorderSubtle = Color.FromArgb(15, 255, 255, 255);

        /// <summary>Focused / hover border – white at ~10 % opacity</summary>
        public static readonly Color BorderDefault = Color.FromArgb(25, 255, 255, 255);

        /// <summary>Outline (muted) – (#849588)</summary>
        public static readonly Color Outline = ColorFromHex("#849588");

        // ──────────────────────────────────────────────────────────────
        // GLOW OVERLAYS  (used for hover / active states)
        // ──────────────────────────────────────────────────────────────

        /// <summary>Primary glow at 12 % opacity – hover background highlight</summary>
        public static readonly Color PrimaryGlowLight = Color.FromArgb(30, 0, 255, 163);

        /// <summary>Primary glow at 5 % opacity – active sidebar item bg</summary>
        public static readonly Color PrimaryGlowFaint = Color.FromArgb(13, 0, 255, 163);

        // ──────────────────────────────────────────────────────────────
        // CORNER RADII  (4-px baseline grid)
        // ──────────────────────────────────────────────────────────────

        public const int RadiusSm = 4;    // badges / chips
        public const int RadiusMd = 8;    // buttons / inputs
        public const int RadiusLg = 12;   // main bento cards / modals

        // ──────────────────────────────────────────────────────────────
        // TYPOGRAPHY
        // ──────────────────────────────────────────────────────────────

        // Inter – workhorse UI font
        public static readonly Font HeadlineXl   = SafeFont("Inter",         40f, FontStyle.Bold);
        public static readonly Font HeadlineMd   = SafeFont("Inter",         18f, FontStyle.Bold);
        public static readonly Font BodyLg        = SafeFont("Inter",         12f, FontStyle.Regular);
        public static readonly Font BodySm        = SafeFont("Inter",         10f, FontStyle.Regular);

        // Space Grotesk – financial / mono data font
        public static readonly Font DataMono      = SafeFont("Space Grotesk", 10f, FontStyle.Regular);
        public static readonly Font LabelCaps     = SafeFont("Space Grotesk",  9f, FontStyle.Bold);

        // ──────────────────────────────────────────────────────────────
        // HELPER UTILITIES
        // ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Applies the Nexus Terminal dark theme to a Form:
        /// sets BackColor, ForeColor, and recursively styles child controls.
        /// Call this once in a Form's constructor after InitializeComponent().
        /// </summary>
        public static void ApplyTo(Form form)
        {
            form.BackColor = Background;
            form.ForeColor = OnSurface;
            ApplyToControls(form.Controls);
        }

        private static void ApplyToControls(Control.ControlCollection controls)
        {
            foreach (Control ctrl in controls)
            {
                ctrl.BackColor = SurfaceContainer;
                ctrl.ForeColor = OnSurface;

                if (ctrl is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderColor = BorderDefault;
                    btn.FlatAppearance.MouseOverBackColor = PrimaryGlowLight;
                    btn.Cursor = Cursors.Hand;
                }
                else if (ctrl is TextBox || ctrl is ComboBox)
                {
                    ctrl.BackColor = SurfaceContainerLowest;
                    ctrl.ForeColor = OnSurface;
                }
                else if (ctrl is DataGridView dgv)
                {
                    StyleDataGridView(dgv);
                }

                if (ctrl.HasChildren)
                    ApplyToControls(ctrl.Controls);
            }
        }

        /// <summary>
        /// Applies the full Nexus Terminal table style to a DataGridView.
        /// </summary>
        public static void StyleDataGridView(DataGridView dgv)
        {
            dgv.BackgroundColor     = SurfaceContainer;
            // WinForms GridColor does not support alpha channel transparency, using a solid fallback
            dgv.GridColor           = SurfaceContainerHigh;
            dgv.BorderStyle         = BorderStyle.None;
            dgv.CellBorderStyle     = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.RowHeadersVisible   = false;
            dgv.SelectionMode       = DataGridViewSelectionMode.FullRowSelect;
            dgv.EnableHeadersVisualStyles = false;

            // Column headers → label-caps style
            dgv.ColumnHeadersDefaultCellStyle.BackColor   = TableHeaderBackground;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor   = TextMuted;
            dgv.ColumnHeadersDefaultCellStyle.Font        = LabelCaps;
            dgv.ColumnHeadersDefaultCellStyle.Padding     = new Padding(8, 0, 8, 0);
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersHeight = 40;

            // Data rows
            dgv.DefaultCellStyle.BackColor       = SurfaceContainer;
            dgv.DefaultCellStyle.ForeColor       = OnSurface;
            dgv.DefaultCellStyle.Font            = DataMono;
            dgv.DefaultCellStyle.SelectionBackColor = PrimaryGlowFaint;
            dgv.DefaultCellStyle.SelectionForeColor = OnSurface;
            dgv.DefaultCellStyle.Padding         = new Padding(8, 0, 8, 0);
            dgv.RowTemplate.Height               = 52;

            dgv.AlternatingRowsDefaultCellStyle.BackColor = SurfaceContainer; // no row stripping per design
        }

        /// <summary>
        /// Draws a rounded-rectangle clip region on a panel/control.
        /// Call from the control's Paint event to apply card roundness.
        /// </summary>
        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X,                    bounds.Y,                    d, d, 180, 90);
            path.AddArc(bounds.Right - d,            bounds.Y,                    d, d, 270, 90);
            path.AddArc(bounds.Right - d,            bounds.Bottom - d,           d, d,   0, 90);
            path.AddArc(bounds.X,                    bounds.Bottom - d,           d, d,  90, 90);
            path.CloseFigure();
            return path;
        }

        // ──────────────────────────────────────────────────────────────
        // PRIVATE HELPERS
        // ──────────────────────────────────────────────────────────────

        private static Color ColorFromHex(string hex)
        {
            hex = hex.TrimStart('#');
            return Color.FromArgb(
                Convert.ToInt32(hex.Substring(0, 2), 16),
                Convert.ToInt32(hex.Substring(2, 2), 16),
                Convert.ToInt32(hex.Substring(4, 2), 16));
        }

        /// <summary>
        /// Tries to load the requested font family; falls back to Segoe UI
        /// if the font is not installed on the target machine.
        /// </summary>
        private static Font SafeFont(string family, float size, FontStyle style)
        {
            try
            {
                using (var test = new Font(family, size, style))
                {
                    // FontFamily.Name returns the actual installed name.
                    if (test.Name.Equals(family, StringComparison.OrdinalIgnoreCase))
                        return new Font(family, size, style);
                }
            }
            catch { /* ignore */ }

            // Fallback
            return new Font("Segoe UI", size, style);
        }
    }
}
