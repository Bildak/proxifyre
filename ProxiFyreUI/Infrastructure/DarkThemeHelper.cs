using Microsoft.Win32;
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ProxiFyreUI.Infrastructure
{
    public static class DarkThemeHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        public static readonly Color BackgroundColor = Color.FromArgb(32, 32, 32);
        public static readonly Color HeaderColor = Color.FromArgb(25, 25, 25);
        public static readonly Color SurfaceColor = Color.FromArgb(43, 43, 43);
        public static readonly Color SurfaceHoverColor = Color.FromArgb(56, 56, 56);
        public static readonly Color DisabledSurfaceColor = Color.FromArgb(36, 36, 36);
        public static readonly Color BorderColor = Color.FromArgb(68, 68, 68);
        public static readonly Color TextColor = Color.FromArgb(240, 240, 240);
        public static readonly Color MutedTextColor = Color.FromArgb(150, 150, 150);
        public static readonly Color AccentColor = Color.FromArgb(0, 120, 212);

        public static Color SuccessTextColor => IsDarkActive ? Color.FromArgb(108, 203, 95) : Color.DarkGreen;
        public static Color ErrorTextColor => IsDarkActive ? Color.FromArgb(255, 153, 164) : Color.DarkRed;
        public static Color WarningTextColor => IsDarkActive ? Color.FromArgb(252, 225, 0) : Color.DarkGoldenrod;
        public static Color DefaultTextColor => IsDarkActive ? TextColor : SystemColors.ControlText;
        public static Color DisabledRowTextColor => IsDarkActive ? MutedTextColor : SystemColors.GrayText;
        public static Color WarningRowBackColor => IsDarkActive ? Color.FromArgb(66, 56, 24) : Color.FromArgb(255, 249, 222);

        public static bool IsDarkActive { get; private set; }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        public static bool IsSystemDarkModeEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key?.GetValue("AppsUseLightTheme");
                    if (value is int intValue)
                        return intValue == 0;
                }
            }
            catch { }
            return false;
        }

        public static void ApplyIfSystemDark(Form form)
        {
            IsDarkActive = IsSystemDarkModeEnabled();
            if (form == null || !IsDarkActive)
                return;

            EnableDarkTitleBar(form.Handle);
            ApplyToControl(form);
        }

        public static void ApplyToContextMenu(ContextMenuStrip menu)
        {
            if (!IsDarkActive || menu == null) return;
            menu.Renderer = new DarkToolStripRenderer();
            menu.ForeColor = TextColor;
        }

        private static void EnableDarkTitleBar(IntPtr handle)
        {
            int useDark = 1;
            if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
            }
        }

        private static void ApplyToControl(Control parent)
        {
            parent.BackColor = BackgroundColor;
            parent.ForeColor = TextColor;

            foreach (Control control in parent.Controls)
            {
                if (control is Button btn)
                {
                    StyleButton(btn);
                }
                else if (control is ComboBox cb)
                {
                    StyleComboBox(cb);
                }
                else if (control is NumericUpDown nud)
                {
                    nud.BackColor = SurfaceColor;
                    nud.ForeColor = TextColor;
                    nud.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is TextBox || control is RichTextBox || control is ListBox)
                {
                    StyleTextInput(control);
                }
                else if (control is DataGridView dgv)
                {
                    StyleDataGridView(dgv);
                }
                else if (control is TabControl tabControl)
                {
                    StyleTabControl(tabControl);
                }
                else if (control is StatusStrip statusStrip)
                {
                    statusStrip.Renderer = new DarkToolStripRenderer();
                    statusStrip.BackColor = HeaderColor;
                    statusStrip.ForeColor = TextColor;
                }
                else if (control is Label lbl)
                {
                    StyleLabel(lbl);
                }
                else if (control is CheckBox chk)
                {
                    if (chk.ForeColor == Color.DarkRed)
                        chk.ForeColor = ErrorTextColor;
                    chk.EnabledChanged -= Control_EnabledChanged;
                    chk.EnabledChanged += Control_EnabledChanged;
                }
                else if (control is GroupBox || control is Panel || control is FlowLayoutPanel || control is TabPage)
                {
                    control.BackColor = (control.Name == "headerPanel" || control.Name == "actionPanel")
                        ? HeaderColor
                        : BackgroundColor;
                    control.ForeColor = TextColor;
                }

                if (control.HasChildren && !(control is NumericUpDown))
                {
                    ApplyToControl(control);
                }
            }
        }

        private static void StyleButton(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = BorderColor;
            btn.FlatAppearance.MouseOverBackColor = SurfaceHoverColor;
            btn.BackColor = btn.Enabled ? SurfaceColor : DisabledSurfaceColor;
            btn.ForeColor = btn.Enabled ? TextColor : MutedTextColor;

            btn.EnabledChanged -= Button_EnabledChanged;
            btn.EnabledChanged += Button_EnabledChanged;
            btn.Paint -= Button_Paint;
            btn.Paint += Button_Paint;
        }

        private static void Button_EnabledChanged(object sender, EventArgs e)
        {
            if (sender is Button btn)
            {
                btn.BackColor = btn.Enabled ? SurfaceColor : DisabledSurfaceColor;
                btn.ForeColor = btn.Enabled ? TextColor : MutedTextColor;
                btn.Invalidate();
            }
        }

        private static void Button_Paint(object sender, PaintEventArgs e)
        {
            if (sender is Button btn && !btn.Enabled)
            {
                using (var brush = new SolidBrush(DisabledSurfaceColor))
                    e.Graphics.FillRectangle(brush, btn.ClientRectangle);
                using (var pen = new Pen(BorderColor))
                    e.Graphics.DrawRectangle(pen, 0, 0, btn.Width - 1, btn.Height - 1);

                TextRenderer.DrawText(
                    e.Graphics,
                    btn.Text,
                    btn.Font,
                    btn.ClientRectangle,
                    MutedTextColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.Mnemonic);
            }
        }

        private static void StyleTextInput(Control control)
        {
            control.BackColor = control.Enabled ? SurfaceColor : DisabledSurfaceColor;
            control.ForeColor = control.Enabled ? TextColor : MutedTextColor;
            if (control is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
            if (control is RichTextBox rtb) rtb.BorderStyle = BorderStyle.FixedSingle;
            if (control is ListBox lb) lb.BorderStyle = BorderStyle.FixedSingle;

            control.EnabledChanged -= Control_EnabledChanged;
            control.EnabledChanged += Control_EnabledChanged;
        }

        private static void StyleLabel(Label lbl)
        {
            if (lbl.ForeColor == SystemColors.GrayText)
                lbl.ForeColor = MutedTextColor;
            else if (lbl.ForeColor == Color.DarkRed)
                lbl.ForeColor = ErrorTextColor;
            else if (lbl.ForeColor == Color.DarkGoldenrod)
                lbl.ForeColor = WarningTextColor;

            lbl.EnabledChanged -= Label_EnabledChanged;
            lbl.EnabledChanged += Label_EnabledChanged;
        }

        private static void Label_EnabledChanged(object sender, EventArgs e)
        {
            if (sender is Label lbl)
            {
                if (!lbl.Enabled && lbl.ForeColor == TextColor)
                    lbl.ForeColor = MutedTextColor;
                else if (lbl.Enabled && lbl.ForeColor == MutedTextColor)
                    lbl.ForeColor = TextColor;
            }
        }

        private static void Control_EnabledChanged(object sender, EventArgs e)
        {
            if (sender is Control c)
            {
                c.BackColor = c.Enabled ? SurfaceColor : DisabledSurfaceColor;
                c.ForeColor = c.Enabled ? TextColor : MutedTextColor;
            }
        }

        private static void StyleComboBox(ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = cb.Enabled ? SurfaceColor : DisabledSurfaceColor;
            cb.ForeColor = cb.Enabled ? TextColor : MutedTextColor;
            cb.DrawMode = DrawMode.OwnerDrawFixed;

            cb.DrawItem -= ComboBox_DrawItem;
            cb.DrawItem += ComboBox_DrawItem;
            cb.EnabledChanged -= Control_EnabledChanged;
            cb.EnabledChanged += Control_EnabledChanged;
        }

        private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (!(sender is ComboBox cb)) return;

            var isDisabled = !cb.Enabled;
            var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected && !isDisabled;

            var back = isDisabled ? DisabledSurfaceColor : (isSelected ? AccentColor : SurfaceColor);
            var fore = isDisabled ? MutedTextColor : TextColor;

            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            if (e.Index >= 0 && e.Index < cb.Items.Count)
            {
                var text = cb.GetItemText(cb.Items[e.Index]);
                TextRenderer.DrawText(
                    e.Graphics,
                    text,
                    cb.Font,
                    e.Bounds,
                    fore,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private static void StyleDataGridView(DataGridView dgv)
        {
            dgv.BackgroundColor = BackgroundColor;
            dgv.GridColor = BorderColor;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.EnableHeadersVisualStyles = false;

            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = HeaderColor;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = TextColor;
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderColor;

            dgv.DefaultCellStyle.BackColor = SurfaceColor;
            dgv.DefaultCellStyle.ForeColor = TextColor;
            dgv.DefaultCellStyle.SelectionBackColor = AccentColor;
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
        }

        private static void StyleTabControl(TabControl tabControl)
        {
            try
            {
                SetWindowTheme(tabControl.Handle, "", "");
            }
            catch { }

            tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabControl.DrawItem -= TabControl_DrawItem;
            tabControl.DrawItem += TabControl_DrawItem;
        }

        private static void TabControl_DrawItem(object sender, DrawItemEventArgs e)
        {
            var tabControl = (TabControl)sender;
            var page = tabControl.TabPages[e.Index];
            var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (var backBrush = new SolidBrush(isSelected ? SurfaceColor : HeaderColor))
            {
                e.Graphics.FillRectangle(backBrush, e.Bounds);
            }

            if (isSelected)
            {
                using (var accentBrush = new SolidBrush(AccentColor))
                {
                    e.Graphics.FillRectangle(accentBrush, e.Bounds.X, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
                }
            }

            TextRenderer.DrawText(
                e.Graphics,
                page.Text,
                tabControl.Font,
                e.Bounds,
                isSelected ? TextColor : MutedTextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
        {
            public DarkToolStripRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? TextColor : MutedTextColor;
                base.OnRenderItemText(e);
            }
        }

        private sealed class DarkColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => SurfaceColor;
            public override Color ImageMarginGradientBegin => SurfaceColor;
            public override Color ImageMarginGradientMiddle => SurfaceColor;
            public override Color ImageMarginGradientEnd => SurfaceColor;
            public override Color MenuBorder => BorderColor;
            public override Color MenuItemBorder => BorderColor;
            public override Color MenuItemSelected => SurfaceHoverColor;
            public override Color MenuStripGradientBegin => HeaderColor;
            public override Color MenuStripGradientEnd => HeaderColor;
            public override Color StatusStripGradientBegin => HeaderColor;
            public override Color StatusStripGradientEnd => HeaderColor;
            public override Color SeparatorDark => BorderColor;
            public override Color SeparatorLight => BorderColor;
        }
    }
}
