using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ProxiFyreUI.Infrastructure
{
    public sealed class ThemePalette
    {
        public bool IsDark { get; }
        public Color Background { get; }
        public Color Header { get; }
        public Color Surface { get; }
        public Color SurfaceHover { get; }
        public Color DisabledSurface { get; }
        public Color Border { get; }
        public Color Text { get; }
        public Color MutedText { get; }
        public Color Accent { get; }
        public Color AccentText { get; }
        public Color SuccessText { get; }
        public Color ErrorText { get; }
        public Color WarningText { get; }
        public Color DisabledRowText { get; }
        public Color WarningRowBack { get; }

        public ThemePalette(
            bool isDark,
            Color background,
            Color header,
            Color surface,
            Color surfaceHover,
            Color disabledSurface,
            Color border,
            Color text,
            Color mutedText,
            Color accent,
            Color accentText,
            Color successText,
            Color errorText,
            Color warningText,
            Color disabledRowText,
            Color warningRowBack)
        {
            IsDark = isDark;
            Background = background;
            Header = header;
            Surface = surface;
            SurfaceHover = surfaceHover;
            DisabledSurface = disabledSurface;
            Border = border;
            Text = text;
            MutedText = mutedText;
            Accent = accent;
            AccentText = accentText;
            SuccessText = successText;
            ErrorText = errorText;
            WarningText = warningText;
            DisabledRowText = disabledRowText;
            WarningRowBack = warningRowBack;
        }

        public static ThemePalette CreateDark(Color accent, Color accentText) => new ThemePalette(
            isDark: true,
            background: Color.FromArgb(32, 32, 32),
            header: Color.FromArgb(25, 25, 25),
            surface: Color.FromArgb(43, 43, 43),
            surfaceHover: Color.FromArgb(56, 56, 56),
            disabledSurface: Color.FromArgb(36, 36, 36),
            border: Color.FromArgb(68, 68, 68),
            text: Color.FromArgb(240, 240, 240),
            mutedText: Color.FromArgb(150, 150, 150),
            accent: accent,
            accentText: accentText,
            successText: Color.FromArgb(108, 203, 95),
            errorText: Color.FromArgb(255, 153, 164),
            warningText: Color.FromArgb(252, 225, 0),
            disabledRowText: Color.FromArgb(150, 150, 150),
            warningRowBack: Color.FromArgb(66, 56, 24));

        public static ThemePalette CreateLight() => new ThemePalette(
            isDark: false,
            background: SystemColors.Control,
            header: SystemColors.Control,
            surface: SystemColors.Window,
            surfaceHover: SystemColors.ControlLight,
            disabledSurface: SystemColors.Control,
            border: SystemColors.ControlDark,
            text: SystemColors.ControlText,
            mutedText: SystemColors.GrayText,
            accent: SystemColors.Highlight,
            accentText: SystemColors.HighlightText,
            successText: Color.DarkGreen,
            errorText: Color.DarkRed,
            warningText: Color.DarkGoldenrod,
            disabledRowText: SystemColors.GrayText,
            warningRowBack: Color.FromArgb(255, 249, 222));
    }

    public interface IThemable
    {
        void ApplyTheme(ThemePalette palette);
    }

    public static class DarkThemeHelper
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

        private static readonly ThemePalette _darkPaletteBase = ThemePalette.CreateDark(
            Color.FromArgb(0, 120, 212), Color.White);
        private static readonly ThemePalette _lightPalette = ThemePalette.CreateLight();
        private static ThemePalette _darkPalette = _darkPaletteBase;

        public static ThemePalette CurrentPalette => IsDarkActive ? _darkPalette : _lightPalette;

        public static Color BackgroundColor => _darkPalette.Background;
        public static Color HeaderColor => _darkPalette.Header;
        public static Color SurfaceColor => _darkPalette.Surface;
        public static Color SurfaceHoverColor => _darkPalette.SurfaceHover;
        public static Color DisabledSurfaceColor => _darkPalette.DisabledSurface;
        public static Color BorderColor => _darkPalette.Border;
        public static Color TextColor => _darkPalette.Text;
        public static Color MutedTextColor => _darkPalette.MutedText;
        private static readonly Color DefaultAccentColor = Color.FromArgb(0, 120, 212);
        private static Color _cachedAccentColor = DefaultAccentColor;

        public static Color AccentColor => _cachedAccentColor;

        public static Color AccentTextColor
        {
            get
            {
                int brightness = ((AccentColor.R * 299) + (AccentColor.G * 587) + (AccentColor.B * 114)) / 1000;
                return brightness >= 140 ? Color.Black : Color.White;
            }
        }

        private static void RebuildPalettes()
        {
            _darkPalette = ThemePalette.CreateDark(AccentColor, AccentTextColor);
        }

        private static Color BlendOverDarkSurface(Color accent, double alpha)
        {
            // Математическое наложение полупрозрачного акцентного цвета поверх SurfaceColor (43, 43, 43),
            // аналогичное полупрозрачному выделению в современном UI Windows 11
            int r = (int)Math.Round(accent.R * alpha + SurfaceColor.R * (1.0 - alpha));
            int g = (int)Math.Round(accent.G * alpha + SurfaceColor.G * (1.0 - alpha));
            int b = (int)Math.Round(accent.B * alpha + SurfaceColor.B * (1.0 - alpha));
            return Color.FromArgb(255, Math.Min(255, Math.Max(0, r)), Math.Min(255, Math.Max(0, g)), Math.Min(255, Math.Max(0, b)));
        }

        private static Color GetSystemAccentColor()
        {
            // Прозрачность наложения
            const double overlayAlpha = 0.52;
            try
            {
                // Берем чистый Базовый акцент (индекс 3: байты 12, 13, 14) и накладываем с прозрачностью
                using (var explorerKey = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                {
                    if (explorerKey?.GetValue("AccentPalette") is byte[] palette && palette.Length >= 16)
                    {
                        var baseAccent = Color.FromArgb(255, palette[12], palette[13], palette[14]);
                        return BlendOverDarkSurface(baseAccent, overlayAlpha);
                    }
                }

                using (var dwmKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    var value = dwmKey?.GetValue("AccentColor") ?? dwmKey?.GetValue("ColorizationColor");
                    if (value is int intValue)
                    {
                        uint abgr = unchecked((uint)intValue);
                        var baseAccent = Color.FromArgb(
                            255,
                            (byte)(abgr & 0xFF),
                            (byte)((abgr >> 8) & 0xFF),
                            (byte)((abgr >> 16) & 0xFF));
                        return BlendOverDarkSurface(baseAccent, overlayAlpha);
                    }
                }
            }
            catch { }

            return BlendOverDarkSurface(DefaultAccentColor, overlayAlpha);
        }

        public static Color SuccessTextColor => CurrentPalette.SuccessText;
        public static Color ErrorTextColor => CurrentPalette.ErrorText;
        public static Color WarningTextColor => CurrentPalette.WarningText;
        public static Color DefaultTextColor => CurrentPalette.Text;
        public static Color DisabledRowTextColor => CurrentPalette.DisabledRowText;
        public static Color WarningRowBackColor => CurrentPalette.WarningRowBack;

        public static bool IsDarkActive { get; private set; }
        public static event Action ThemeChanged;

        private static readonly List<WeakReference<Form>> _trackedForms = new List<WeakReference<Form>>();
        private static readonly List<WeakReference<ContextMenuStrip>> _trackedMenus = new List<WeakReference<ContextMenuStrip>>();
        private static readonly HashSet<Control> _attachedControls = new HashSet<Control>();
        private static readonly HashSet<Control> _scrollbarHookedControls = new HashSet<Control>();
        private static readonly HashSet<Control> _containerHookedControls = new HashSet<Control>();
        private static readonly Dictionary<Control, string> _semanticRoles = new Dictionary<Control, string>();
        private static readonly PropertyInfo _doubleBufferedProp = typeof(Control).GetProperty(
            "DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly PropertyInfo _showFocusCuesProp = typeof(Control).GetProperty(
            "ShowFocusCues", BindingFlags.Instance | BindingFlags.NonPublic);
        private static bool _themeSwitchScheduled;
        private static bool _themeErrorShown;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hwnd, string pszSubAppName, string pszSubIdList);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_ERASE = 0x0004;
        private const uint RDW_ALLCHILDREN = 0x0080;
        private const uint RDW_UPDATENOW = 0x0100;
        private const uint RDW_FRAME = 0x0400;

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
            if (form == null) return;

            TrackForm(form);
            IsDarkActive = IsSystemDarkModeEnabled();
            _cachedAccentColor = GetSystemAccentColor();
            RebuildPalettes();

            FormThemeWindowHook formHook = null;
            AttachOnce(form, () => { formHook = new FormThemeWindowHook(form); });

            if (IsDarkActive)
            {
                form.BackColor = BackgroundColor;
                form.ForeColor = TextColor;

                double targetOpacity = form.Opacity > 0 ? form.Opacity : 1.0;
                form.Opacity = 0;

                EventHandler onShown = null;
                onShown = (s, e) =>
                {
                    form.Shown -= onShown;
                    try
                    {
                        form.Update();
                    }
                    finally
                    {
                        form.Opacity = targetOpacity;
                        formHook?.MarkInitialShowCompleted();
                    }
                };
                form.Shown += onShown;
            }
            else
            {
                formHook?.MarkInitialShowCompleted();
            }

            HookContainerEvents(form);
            EnableDoubleBufferingTree(form);

            if (!IsDarkActive)
                return;

            EnableDarkTitleBar(form.Handle);
            ApplyDarkToControl(form);
        }

        public static void ApplyToContextMenu(ContextMenuStrip menu)
        {
            if (menu == null) return;
            TrackMenu(menu);
            ApplyCurrentThemeToMenu(menu);
        }

        private static void ScheduleThemeRefresh(Form sourceForm)
        {
            if (_themeSwitchScheduled) return;
            _themeSwitchScheduled = true;

            Action refreshAction = () =>
            {
                try
                {
                    bool newDark = IsSystemDarkModeEnabled();
                    Color newAccent = GetSystemAccentColor();
                    if (newDark == IsDarkActive && newAccent == _cachedAccentColor)
                        return;

                    IsDarkActive = newDark;
                    _cachedAccentColor = newAccent;
                    RebuildPalettes();

                    for (int i = _trackedForms.Count - 1; i >= 0; i--)
                    {
                        if (_trackedForms[i].TryGetTarget(out var form) && !form.IsDisposed)
                        {
                            var targetForm = form;
                            Action applyToTarget = () =>
                            {
                                try
                                {
                                    if (!targetForm.IsDisposed)
                                        ApplyCurrentThemeToForm(targetForm);
                                }
                                catch (Exception ex)
                                {
                                    ReportThemeError("ApplyCurrentThemeToForm (" + targetForm.Name + ")", ex);
                                }
                            };
                            if (targetForm.IsHandleCreated)
                                targetForm.BeginInvoke(applyToTarget);
                            else
                                applyToTarget();
                        }
                        else
                        {
                            _trackedForms.RemoveAt(i);
                        }
                    }

                    for (int i = _trackedMenus.Count - 1; i >= 0; i--)
                    {
                        if (_trackedMenus[i].TryGetTarget(out var menu) && !menu.IsDisposed)
                        {
                            try
                            {
                                ApplyCurrentThemeToMenu(menu);
                            }
                            catch (Exception ex)
                            {
                                ReportThemeError("ApplyCurrentThemeToMenu (" + menu.Name + ")", ex);
                            }
                        }
                        else
                        {
                            _trackedMenus.RemoveAt(i);
                        }
                    }

                    try
                    {
                        ThemeChanged?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        ReportThemeError("ThemeChanged subscriber", ex);
                    }
                }
                catch (Exception ex)
                {
                    ReportThemeError("ScheduleThemeRefresh", ex);
                }
                finally
                {
                    _themeSwitchScheduled = false;
                }
            };

            if (sourceForm != null && !sourceForm.IsDisposed && sourceForm.IsHandleCreated)
            {
                try
                {
                    sourceForm.BeginInvoke(refreshAction);
                }
                catch
                {
                    _themeSwitchScheduled = false;
                }
            }
            else
            {
                var syncCtx = SynchronizationContext.Current;
                if (syncCtx != null)
                    syncCtx.Post(_ => refreshAction(), null);
                else
                    refreshAction();
            }
        }

        private static void TrackForm(Form form)
        {
            foreach (var wr in _trackedForms)
                if (wr.TryGetTarget(out var f) && ReferenceEquals(f, form))
                    return;

            _trackedForms.Add(new WeakReference<Form>(form));
        }

        private static void TrackMenu(ContextMenuStrip menu)
        {
            foreach (var wr in _trackedMenus)
                if (wr.TryGetTarget(out var m) && ReferenceEquals(m, menu))
                    return;

            _trackedMenus.Add(new WeakReference<ContextMenuStrip>(menu));
        }

        private static void ApplyCurrentThemeToMenu(ContextMenuStrip menu)
        {
            if (IsDarkActive)
            {
                menu.Renderer = new DarkToolStripRenderer();
                menu.ForeColor = TextColor;
            }
            else
            {
                menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
                menu.ForeColor = SystemColors.ControlText;
            }
            menu.Invalidate();
        }

        private static void ApplyCurrentThemeToForm(Form form)
        {
            if (form == null || form.IsDisposed) return;

            form.SuspendLayout();
            try
            {
                if (IsDarkActive)
                {
                    if (form.IsHandleCreated)
                        SetTitleBarDarkMode(form.Handle, true);
                    EnableDoubleBuffering(form);
                    ApplyDarkToControl(form);
                }
                else
                {
                    if (form.IsHandleCreated)
                        SetTitleBarDarkMode(form.Handle, false);
                    RestoreLightToControl(form);
                }
            }
            finally
            {
                form.ResumeLayout(true);
            }

            if (form.IsHandleCreated)
            {
                form.Invalidate(true);
            }
        }

        private static void HookContainerEvents(Control container)
        {
            if (container == null || container.IsDisposed || _containerHookedControls.Contains(container))
                return;

            _containerHookedControls.Add(container);
            ControlEventHandler onControlAdded = (s, e) =>
            {
                var added = e.Control;
                if (added == null || added.IsDisposed)
                    return;

                Action apply = () =>
                {
                    if (added.IsDisposed) return;
                    EnableDoubleBufferingTree(added);
                    if (IsDarkActive)
                        ApplyDarkToControl(added);
                    else
                        RestoreLightToControl(added);
                };

                if (added.IsHandleCreated)
                {
                    try { added.BeginInvoke(apply); }
                    catch (Exception ex) { ReportThemeError("ControlAdded BeginInvoke (" + added.Name + ")", ex); }
                }
                else
                {
                    try { apply(); }
                    catch (Exception ex) { ReportThemeError("ControlAdded sync (" + added.Name + ")", ex); }
                }
            };
            EventHandler onDisposed = null;
            onDisposed = (s, e) =>
            {
                container.ControlAdded -= onControlAdded;
                container.Disposed -= onDisposed;
                _containerHookedControls.Remove(container);
                _semanticRoles.Remove(container);
            };
            container.ControlAdded += onControlAdded;
            container.Disposed += onDisposed;
        }

        private static void RegisterSemanticRole(Control control, string role)
        {
            if (!_semanticRoles.ContainsKey(control))
                _semanticRoles[control] = role;
        }

        private static void AttachOnce(Control control, Action createHook)
        {
            if (control == null || control.IsDisposed) return;
            if (_attachedControls.Contains(control)) return;

            _attachedControls.Add(control);
            createHook();
            control.Disposed += (s, e) =>
            {
                if (s is Control c)
                    _attachedControls.Remove(c);
            };
        }

        private static void EnableDarkTitleBar(IntPtr handle)
        {
            SetTitleBarDarkMode(handle, true);
        }

        private static void SetTitleBarDarkMode(IntPtr handle, bool dark)
        {
            if (handle == IntPtr.Zero) return;
            int useDark = dark ? 1 : 0;
            if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
            }
        }

        private static void SetScrollbarTheme(Control control, bool dark)
        {
            if (control == null || control.IsDisposed) return;

            if (control.IsHandleCreated)
            {
                try { SetWindowTheme(control.Handle, dark ? "DarkMode_Explorer" : "Explorer", null); }
                catch { }
            }

            if (!_scrollbarHookedControls.Contains(control))
            {
                _scrollbarHookedControls.Add(control);
                EventHandler onHandleCreated = (s, e) =>
                {
                    if (s is Control c && c.IsHandleCreated)
                    {
                        try { SetWindowTheme(c.Handle, IsDarkActive ? "DarkMode_Explorer" : "Explorer", null); }
                        catch { }
                    }
                };
                EventHandler onDisposed = null;
                onDisposed = (s, e) =>
                {
                    if (s is Control c)
                    {
                        c.HandleCreated -= onHandleCreated;
                        c.Disposed -= onDisposed;
                        _scrollbarHookedControls.Remove(c);
                    }
                };
                control.HandleCreated += onHandleCreated;
                control.Disposed += onDisposed;
            }

            foreach (Control child in control.Controls)
            {
                if (child is ScrollBar || child.GetType().Name.Contains("UpDown"))
                    SetScrollbarTheme(child, dark);
            }
        }

        private static void ApplyDarkToControl(Control parent)
        {
            if (parent == null || parent.IsDisposed) return;
            HookContainerEvents(parent);

            if (parent is IThemable customParent)
            {
                customParent.ApplyTheme(CurrentPalette);
                return;
            }

            parent.BackColor = BackgroundColor;
            parent.ForeColor = TextColor;

            var children = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(children, 0);
            foreach (Control control in children)
            {
                if (control is Button btn)
                {
                    StyleButtonDark(btn);
                }
                else if (control is ComboBox cb)
                {
                    StyleComboBoxDark(cb);
                }
                else if (control is NumericUpDown nud)
                {
                    nud.BackColor = SurfaceColor;
                    nud.ForeColor = TextColor;
                    nud.BorderStyle = BorderStyle.FixedSingle;
                    SetScrollbarTheme(nud, true);
                    foreach (Control sub in nud.Controls)
                    {
                        sub.BackColor = SurfaceColor;
                        sub.ForeColor = TextColor;
                        SetScrollbarTheme(sub, true);
                    }
                    AttachOnce(nud, () => new DarkBorderWindowPainter(nud));
                    if (nud.IsHandleCreated)
                        nud.Invalidate(true);
                }
                else if (control is TextBox || control is RichTextBox || control is ListBox)
                {
                    StyleTextInputDark(control);
                    SetScrollbarTheme(control, true);
                    AttachOnce(control, () => new DarkBorderWindowPainter(control));
                }
                else if (control is DataGridView dgv)
                {
                    StyleDataGridViewDark(dgv);
                    SetScrollbarTheme(dgv, true);
                    AttachOnce(dgv, () => new DarkBorderWindowPainter(dgv));
                }
                else if (control is TabControl tabControl)
                {
                    StyleTabControlDark(tabControl);
                }
                else if (control is StatusStrip statusStrip)
                {
                    statusStrip.Renderer = new DarkToolStripRenderer();
                    statusStrip.BackColor = HeaderColor;
                    statusStrip.ForeColor = TextColor;
                    statusStrip.SizingGrip = false;
                    if (statusStrip.IsHandleCreated)
                    {
                        try { SetWindowTheme(statusStrip.Handle, "", ""); } catch { }
                    }
                }
                else if (control is Label lbl)
                {
                    StyleLabelDark(lbl);
                }
                else if (control is CheckBox chk)
                {
                    StyleCheckBoxDark(chk);
                }
                else if (control is GroupBox || control is Panel || control is FlowLayoutPanel || control is TabPage)
                {
                    if (control is GroupBox gb)
                        StyleGroupBoxDark(gb);
                    control.BackColor = (control.Name == "headerPanel" || control.Name == "actionPanel")
                        ? HeaderColor
                        : BackgroundColor;
                    control.ForeColor = TextColor;
                    if (control is TabPage tp)
                        tp.UseVisualStyleBackColor = false;
                    if (control is TabPage || control is Panel)
                        SetScrollbarTheme(control, true);
                }

                EnableDoubleBuffering(control);

                if (control is TabControl tc)
                {
                    foreach (TabPage page in tc.TabPages)
                    {
                        page.UseVisualStyleBackColor = false;
                        page.BackColor = BackgroundColor;
                        page.ForeColor = TextColor;
                        SetScrollbarTheme(page, true);
                        ApplyDarkToControl(page);
                    }
                }
                else if (control.HasChildren && !(control is NumericUpDown))
                {
                    ApplyDarkToControl(control);
                }
            }
        }

        private static void RestoreLightToControl(Control parent)
        {
            if (parent == null || parent.IsDisposed) return;
            if (parent is IThemable customParent)
            {
                customParent.ApplyTheme(CurrentPalette);
                return;
            }

            bool isInsideTab = parent is TabPage;
            if (!isInsideTab)
            {
                for (Control p = parent.Parent; p != null; p = p.Parent)
                {
                    if (p is TabPage) { isInsideTab = true; break; }
                }
            }
            parent.BackColor = isInsideTab ? SystemColors.Window : SystemColors.Control;
            parent.ForeColor = SystemColors.ControlText;

            var children = new Control[parent.Controls.Count];
            parent.Controls.CopyTo(children, 0);
            foreach (Control control in children)
            {
                if (control is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Standard;
                    btn.BackColor = SystemColors.Control;
                    btn.ForeColor = SystemColors.ControlText;
                    btn.UseVisualStyleBackColor = true;
                    SetScrollbarTheme(btn, false);
                }
                else if (control is ComboBox cb)
                {
                    cb.DrawItem -= ComboBox_DrawItem;
                    if (cb.DrawMode != DrawMode.Normal)
                        cb.DrawMode = DrawMode.Normal;
                    if (cb.FlatStyle != FlatStyle.Standard)
                        cb.FlatStyle = FlatStyle.Standard;
                    cb.BackColor = cb.Enabled ? SystemColors.Window : SystemColors.Control;
                    cb.ForeColor = cb.Enabled ? SystemColors.WindowText : SystemColors.GrayText;
                    if (cb.IsHandleCreated)
                    {
                        try { SetWindowTheme(cb.Handle, "Explorer", null); cb.Invalidate(); } catch { }
                    }
                    SetScrollbarTheme(cb, false);
                }
                else if (control is NumericUpDown nud)
                {
                    nud.BackColor = SystemColors.Window;
                    nud.ForeColor = SystemColors.WindowText;
                    SetScrollbarTheme(nud, false);
                    foreach (Control sub in nud.Controls)
                    {
                        sub.BackColor = SystemColors.Window;
                        sub.ForeColor = SystemColors.WindowText;
                        SetScrollbarTheme(sub, false);
                    }
                }
                else if (control is TextBox || control is RichTextBox || control is ListBox)
                {
                    if (control is ListBox lb)
                    {
                        lb.DrawItem -= ListBox_DrawItem;
                        if (lb.DrawMode != DrawMode.Normal)
                            lb.DrawMode = DrawMode.Normal;
                        if (lb.BorderStyle != BorderStyle.Fixed3D)
                            lb.BorderStyle = BorderStyle.Fixed3D;
                    }
                    else if (control is TextBox tb)
                    {
                        tb.BorderStyle = BorderStyle.Fixed3D;
                        tb.BackColor = (tb.ReadOnly || !tb.Enabled) ? SystemColors.Control : SystemColors.Window;
                        tb.ForeColor = tb.Enabled ? SystemColors.WindowText : SystemColors.GrayText;
                        SetScrollbarTheme(tb, false);
                        continue;
                    }
                    if (control is RichTextBox rtbLight)
                    {
                        SetPlainRichTextBoxColorsSafe(rtbLight, SystemColors.Window, SystemColors.WindowText);
                        SetScrollbarTheme(rtbLight, false);
                        continue;
                    }
                    control.BackColor = SystemColors.Window;
                    control.ForeColor = SystemColors.WindowText;
                    SetScrollbarTheme(control, false);
                }
                else if (control is DataGridView dgv)
                {
                    EnableDoubleBuffering(dgv);
                    dgv.BackgroundColor = SystemColors.Window;
                    dgv.BorderStyle = BorderStyle.Fixed3D;
                    dgv.GridColor = SystemColors.ControlDark;
                    dgv.EnableHeadersVisualStyles = true;
                    dgv.DefaultCellStyle.BackColor = SystemColors.Window;
                    dgv.DefaultCellStyle.ForeColor = SystemColors.ControlText;
                    dgv.DefaultCellStyle.SelectionBackColor = SystemColors.Highlight;
                    dgv.DefaultCellStyle.SelectionForeColor = SystemColors.HighlightText;
                    SetScrollbarTheme(dgv, false);
                }
                else if (control is TabControl tabControl)
                {
                    tabControl.DrawMode = TabDrawMode.Normal;
                    tabControl.BackColor = SystemColors.Control;
                    if (tabControl.IsHandleCreated)
                    {
                        try { SetWindowTheme(tabControl.Handle, "Explorer", null); } catch { }
                    }
                    foreach (TabPage page in tabControl.TabPages)
                    {
                        RestoreLightToControl(page);
                        page.UseVisualStyleBackColor = true;
                        page.BackColor = SystemColors.Window;
                        page.ForeColor = SystemColors.ControlText;
                        SetScrollbarTheme(page, false);
                    }
                    tabControl.Invalidate(true);
                }
                else if (control is StatusStrip statusStrip)
                {
                    statusStrip.Renderer = new ToolStripProfessionalRenderer(new ProfessionalColorTable { UseSystemColors = true });
                    statusStrip.BackColor = SystemColors.Control;
                    statusStrip.ForeColor = SystemColors.ControlText;
                    statusStrip.SizingGrip = true;
                    foreach (ToolStripItem item in statusStrip.Items)
                    {
                        item.BackColor = SystemColors.Control;
                        item.ForeColor = SystemColors.ControlText;
                    }
                    if (statusStrip.IsHandleCreated)
                    {
                        try { SetWindowTheme(statusStrip.Handle, "Explorer", null); } catch { }
                    }
                    statusStrip.Invalidate(true);
                }
                else if (control is Label lbl)
                {
                    lbl.Paint -= Label_Paint;
                    if (SameRgb(lbl.ForeColor, _darkPalette.ErrorText))
                        lbl.ForeColor = _lightPalette.ErrorText;
                    else if (SameRgb(lbl.ForeColor, _darkPalette.WarningText))
                        lbl.ForeColor = _lightPalette.WarningText;
                    else if (SameRgb(lbl.ForeColor, _darkPalette.MutedText))
                        lbl.ForeColor = _lightPalette.MutedText;
                    else if (SameRgb(lbl.ForeColor, _darkPalette.Text))
                        lbl.ForeColor = _lightPalette.Text;
                    else if (_semanticRoles.TryGetValue(lbl, out string role))
                    {
                        if (role == "Muted") lbl.ForeColor = _lightPalette.MutedText;
                        else if (role == "Error") lbl.ForeColor = _lightPalette.ErrorText;
                        else if (role == "Warning") lbl.ForeColor = _lightPalette.WarningText;
                        else if (role == "Default") lbl.ForeColor = _lightPalette.Text;
                    }
                    lbl.Invalidate();
                }
                else if (control is CheckBox chk)
                {
                    chk.Paint -= CheckBox_Paint;
                    if (SameRgb(chk.ForeColor, _darkPalette.ErrorText))
                        chk.ForeColor = _lightPalette.ErrorText;
                    else if (SameRgb(chk.ForeColor, _darkPalette.Text))
                        chk.ForeColor = _lightPalette.Text;
                    chk.Invalidate();
                }
                else if (control is GroupBox || control is Panel || control is FlowLayoutPanel || control is TabPage)
                {
                    if (control is TabPage tp)
                    {
                        tp.UseVisualStyleBackColor = true;
                        tp.BackColor = SystemColors.Window;
                    }
                    else
                    {
                        if (control is GroupBox gb)
                            gb.Paint -= GroupBox_Paint;
                        bool insideTabPage = false;
                        for (Control p = control.Parent; p != null; p = p.Parent)
                        {
                            if (p is TabPage) { insideTabPage = true; break; }
                        }
                        control.BackColor = (insideTabPage || control.Name == "headerPanel")
                            ? SystemColors.Window
                            : SystemColors.Control;
                    }
                    control.ForeColor = SystemColors.ControlText;
                    if (control is TabPage || control is Panel)
                        SetScrollbarTheme(control, false);
                }

                if (!(control is TabControl) && control.HasChildren && !(control is NumericUpDown))
                {
                    RestoreLightToControl(control);
                }
            }
        }

        private static void StyleGroupBoxDark(GroupBox gb)
        {
            gb.Paint -= GroupBox_Paint;
            gb.Paint += GroupBox_Paint;
        }

        private static void GroupBox_Paint(object sender, PaintEventArgs e)
        {
            if (!IsDarkActive || !(sender is GroupBox gb)) return;

            Size textSize = TextRenderer.MeasureText(e.Graphics, gb.Text, gb.Font);
            int borderTop = textSize.Height / 2;
            Rectangle borderRect = new Rectangle(0, borderTop, gb.Width - 1, gb.Height - borderTop - 1);

            using (var bgBrush = new SolidBrush(gb.BackColor))
                e.Graphics.FillRectangle(bgBrush, gb.ClientRectangle);

            using (var borderPen = new Pen(BorderColor, 1))
                e.Graphics.DrawRectangle(borderPen, borderRect);

            if (!string.IsNullOrEmpty(gb.Text))
            {
                Rectangle textRect = new Rectangle(8, 0, textSize.Width, textSize.Height);
                using (var bgBrush = new SolidBrush(gb.BackColor))
                    e.Graphics.FillRectangle(bgBrush, textRect);

                TextRenderer.DrawText(
                    e.Graphics,
                    gb.Text,
                    gb.Font,
                    textRect,
                    gb.Enabled ? gb.ForeColor : MutedTextColor,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix);
            }
        }

        private static void StyleButtonDark(Button btn)
        {
            btn.FlatStyle = FlatStyle.System;
            SetScrollbarTheme(btn, true);
        }

        private static readonly HashSet<RichTextBox> _rtbHooked = new HashSet<RichTextBox>();

        private static void ApplyRichTextBoxCurrentTheme(RichTextBox rtb)
        {
            if (rtb == null || rtb.IsDisposed || !rtb.IsHandleCreated)
                return;

            SetScrollbarTheme(rtb, IsDarkActive);

            Color back = IsDarkActive
                ? (rtb.Enabled ? SurfaceColor : DisabledSurfaceColor)
                : SystemColors.Window;
            Color fore = IsDarkActive
                ? (rtb.Enabled ? TextColor : MutedTextColor)
                : SystemColors.WindowText;

            try
            {
                rtb.BackColor = back;
                rtb.ForeColor = fore;

                string rtf = rtb.Rtf;
                if (!string.IsNullOrEmpty(rtf))
                {
                    string updatedRtf = RemapRtfColorTable(rtf, IsDarkActive);
                    if (!string.Equals(rtf, updatedRtf, StringComparison.Ordinal))
                    {
                        bool wasReadOnly = rtb.ReadOnly;
                        int selStart = rtb.SelectionStart;
                        int selLen = rtb.SelectionLength;
                        try
                        {
                            rtb.ReadOnly = false;
                            rtb.Rtf = updatedRtf;
                            int maxLen = rtb.TextLength;
                            rtb.Select(Math.Min(selStart, maxLen), Math.Min(selLen, Math.Max(0, maxLen - Math.Min(selStart, maxLen))));
                        }
                        finally
                        {
                            rtb.ReadOnly = wasReadOnly;
                        }
                    }
                }
            }
            catch
            {
                try
                {
                    rtb.BackColor = back;
                    rtb.ForeColor = fore;
                }
                catch { }
            }

            if (rtb.IsHandleCreated)
            {
                try
                {
                    RedrawWindow(rtb.Handle, IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE | RDW_FRAME | RDW_UPDATENOW);
                }
                catch { }
            }
        }

        private static string RemapRtfColorTable(string rtf, bool toDark)
        {
            int ctStart = rtf.IndexOf(@"{\colortbl");
            if (ctStart < 0) return rtf;
            int ctEnd = rtf.IndexOf('}', ctStart);
            if (ctEnd < 0) return rtf;

            string header = rtf.Substring(ctStart, ctEnd - ctStart + 1);
            string newHeader = header;

            var pairs = new[]
            {
                new[] { FormatRtfRgb(_lightPalette.ErrorText), FormatRtfRgb(_darkPalette.ErrorText) },
                new[] { FormatRtfRgb(Color.Red), FormatRtfRgb(_darkPalette.ErrorText) },
                new[] { FormatRtfRgb(_lightPalette.WarningText), FormatRtfRgb(_darkPalette.WarningText) },
                new[] { FormatRtfRgb(Color.Orange), FormatRtfRgb(_darkPalette.WarningText) },
                new[] { FormatRtfRgb(_lightPalette.SuccessText), FormatRtfRgb(_darkPalette.SuccessText) },
                new[] { FormatRtfRgb(Color.Green), FormatRtfRgb(_darkPalette.SuccessText) },
                new[] { FormatRtfRgb(_lightPalette.MutedText), FormatRtfRgb(_darkPalette.MutedText) },
                new[] { FormatRtfRgb(Color.Gray), FormatRtfRgb(_darkPalette.MutedText) },
                new[] { FormatRtfRgb(Color.DimGray), FormatRtfRgb(_darkPalette.MutedText) },
                new[] { FormatRtfRgb(_lightPalette.Text), FormatRtfRgb(_darkPalette.Text) },
                new[] { FormatRtfRgb(Color.Black), FormatRtfRgb(_darkPalette.Text) }
            };

            foreach (var p in pairs)
            {
                string src = toDark ? p[0] : p[1];
                string dst = toDark ? p[1] : p[0];
                if (!string.Equals(src, dst, StringComparison.Ordinal))
                    newHeader = newHeader.Replace(src, dst);
            }

            if (string.Equals(header, newHeader, StringComparison.Ordinal))
                return rtf;

            string result = rtf.Substring(0, ctStart) + newHeader + rtf.Substring(ctEnd + 1);
            if (toDark && result.Contains(@"\cf0"))
            {
                result = result.Replace(@"\cf0", @"\cf1");
            }
            return result;
        }

        private static string FormatRtfRgb(Color c)
        {
            return @"\red" + c.R + @"\green" + c.G + @"\blue" + c.B + ";";
        }

        // NOTE: Resets RTF formatting; intended for plain-text RichTextBox controls only.
        private static void SetPlainRichTextBoxColorsSafe(RichTextBox rtb, Color back, Color fore)
        {
            if (!_rtbHooked.Contains(rtb))
            {
                _rtbHooked.Add(rtb);
                EventHandler onCreated = (s, e) =>
                {
                    if (s is RichTextBox r)
                        ApplyRichTextBoxCurrentTheme(r);
                };
                EventHandler onDisposed = null;
                onDisposed = (s, e) =>
                {
                    if (s is RichTextBox r)
                    {
                        r.HandleCreated -= onCreated;
                        r.Disposed -= onDisposed;
                        _rtbHooked.Remove(r);
                    }
                };
                rtb.HandleCreated += onCreated;
                rtb.Disposed += onDisposed;
            }

            if (!rtb.IsHandleCreated)
                return;

            ApplyRichTextBoxCurrentTheme(rtb);
        }

        private static void StyleTextInputDark(Control control)
        {
            if (control is RichTextBox rtbSafe)
            {
                SetPlainRichTextBoxColorsSafe(
                    rtbSafe,
                    rtbSafe.Enabled ? SurfaceColor : DisabledSurfaceColor,
                    rtbSafe.Enabled ? TextColor : MutedTextColor);
            }
            else if (control is TextBox tbInput)
            {
                tbInput.BackColor = tbInput.Enabled ? SurfaceColor : DisabledSurfaceColor;
                tbInput.ForeColor = tbInput.Enabled ? TextColor : MutedTextColor;
                if (tbInput.ReadOnly && tbInput.Enabled)
                {
                    // В WinForms у ReadOnly TextBox смена ForeColor при переходе Светлый -> Темный
                    // применяется только после временного сброса ReadOnly = false
                    tbInput.ReadOnly = false;
                    tbInput.BackColor = SurfaceColor;
                    tbInput.ForeColor = TextColor;
                    tbInput.ReadOnly = true;
                }
            }
            else
            {
                control.BackColor = control.Enabled ? SurfaceColor : DisabledSurfaceColor;
                control.ForeColor = control.Enabled ? TextColor : MutedTextColor;
            }
            if (control is ListBox lb)
            {
                if (lb.IsHandleCreated) { try { SetWindowTheme(lb.Handle, "", ""); } catch { } }
                lb.ItemHeight = Math.Max(16, TextRenderer.MeasureText("Wg", lb.Font).Height + 4);
                lb.DrawMode = DrawMode.OwnerDrawFixed;
                lb.DrawItem -= ListBox_DrawItem;
                lb.DrawItem += ListBox_DrawItem;
            }

            control.EnabledChanged -= Control_EnabledChanged;
            control.EnabledChanged += Control_EnabledChanged;
        }

        private static void ListBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (!(sender is ListBox lb) || e.Index < 0 || e.Index >= lb.Items.Count) return;
            if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;

            bool isDisabled = !lb.Enabled;
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected && !isDisabled;

            Color back = isDisabled ? DisabledSurfaceColor : (isSelected ? AccentColor : SurfaceColor);
            Color fore = isDisabled ? MutedTextColor : (isSelected ? AccentTextColor : TextColor);
            string text = lb.GetItemText(lb.Items[e.Index]);

            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            TextRenderer.DrawText(
                e.Graphics,
                text,
                lb.Font,
                e.Bounds,
                fore,
                back,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private static void StyleLabelDark(Label lbl)
        {
            if (SameRgb(lbl.ForeColor, _lightPalette.MutedText))
            {
                RegisterSemanticRole(lbl, "Muted");
                lbl.ForeColor = _darkPalette.MutedText;
            }
            else if (SameRgb(lbl.ForeColor, _lightPalette.ErrorText))
            {
                RegisterSemanticRole(lbl, "Error");
                lbl.ForeColor = _darkPalette.ErrorText;
            }
            else if (SameRgb(lbl.ForeColor, _lightPalette.WarningText))
            {
                RegisterSemanticRole(lbl, "Warning");
                lbl.ForeColor = _darkPalette.WarningText;
            }
            else if (SameRgb(lbl.ForeColor, _lightPalette.Text) || SameRgb(lbl.ForeColor, Color.Black))
            {
                RegisterSemanticRole(lbl, "Default");
                lbl.ForeColor = _darkPalette.Text;
            }

            lbl.Paint -= Label_Paint;
            lbl.Paint += Label_Paint;
            lbl.EnabledChanged -= InvalidateOnEnabledChanged;
            lbl.EnabledChanged += InvalidateOnEnabledChanged;
        }

        private static void InvalidateOnEnabledChanged(object sender, EventArgs e)
        {
            if (sender is Control c) c.Invalidate();
        }

        private static void Label_Paint(object sender, PaintEventArgs e)
        {
            if (!IsDarkActive) return;
            if (sender is Label lbl && !lbl.Enabled)
            {
                Color bg = (lbl.BackColor == Color.Empty || lbl.BackColor.A < 255) ? BackgroundColor : lbl.BackColor;
                using (var brush = new SolidBrush(bg))
                    e.Graphics.FillRectangle(brush, lbl.ClientRectangle);

                var flags = TextFormatFlags.WordBreak | TextFormatFlags.Left;
                if (lbl.TextAlign == ContentAlignment.MiddleLeft || lbl.TextAlign == ContentAlignment.MiddleCenter || lbl.TextAlign == ContentAlignment.MiddleRight)
                    flags |= TextFormatFlags.VerticalCenter;

                TextRenderer.DrawText(
                    e.Graphics,
                    lbl.Text,
                    lbl.Font,
                    lbl.ClientRectangle,
                    MutedTextColor,
                    flags);
            }
        }

        private static void StyleCheckBoxDark(CheckBox chk)
        {
            if (chk.ForeColor == Color.DarkRed)
                chk.ForeColor = ErrorTextColor;

            chk.Paint -= CheckBox_Paint;
            chk.Paint += CheckBox_Paint;
            chk.EnabledChanged -= InvalidateOnEnabledChanged;
            chk.EnabledChanged += InvalidateOnEnabledChanged;
        }

        private static void CheckBox_Paint(object sender, PaintEventArgs e)
        {
            if (!IsDarkActive) return;
            if (sender is CheckBox chk && !chk.Enabled)
            {
                // Используем стандартный Layout WinForms (CheckBoxRenderer.DrawCheckBox) с пустым текстом для точного расчёта
                // позиции глифа и текста, но рисуем свой тёмный чекбокс и читаемый MutedTextColor поверх.
                Size glyphSize = CheckBoxRenderer.GetGlyphSize(
                    e.Graphics,
                    chk.Checked
                        ? System.Windows.Forms.VisualStyles.CheckBoxState.CheckedDisabled
                        : System.Windows.Forms.VisualStyles.CheckBoxState.UncheckedDisabled);

                int boxSize = glyphSize.Width;
                int textLeft = boxSize + 3;

                Color bg = (chk.BackColor == Color.Empty || chk.BackColor.A < 255) ? BackgroundColor : chk.BackColor;
                using (var bgBrush = new SolidBrush(bg))
                    e.Graphics.FillRectangle(bgBrush, chk.ClientRectangle);

                // В WinForms ButtonStandardAdapter текст при AutoSize=true начинается с Y=0 (с учётом Padding.Top),
                // а при ручной высоте центрируется по Y с округлением вверх: (Height - textHeight) / 2 - 1
                int textHeight = TextRenderer.MeasureText(e.Graphics, chk.Text, chk.Font, new Size(Math.Max(1, chk.Width - textLeft), chk.Height), TextFormatFlags.WordBreak).Height;
                int textTop = chk.AutoSize
                    ? chk.Padding.Top
                    : Math.Max(0, (chk.Height - textHeight) / 2 - 1);
                int boxTop = Math.Max(0, (chk.Height - glyphSize.Height) / 2);

                var boxRect = new Rectangle(0, boxTop, boxSize - 1, glyphSize.Height - 1);
                var textRect = new Rectangle(textLeft, textTop, Math.Max(0, chk.Width - textLeft), Math.Max(textHeight, chk.Height - textTop));

                using (var brush = new SolidBrush(DisabledSurfaceColor))
                    e.Graphics.FillRectangle(brush, boxRect);
                using (var pen = new Pen(BorderColor))
                    e.Graphics.DrawRectangle(pen, boxRect);

                if (chk.Checked)
                {
                    var oldMode = e.Graphics.SmoothingMode;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var checkPen = new Pen(MutedTextColor, Math.Max(1.5f, boxSize / 8.5f)))
                    {
                        float x = boxRect.X;
                        float y = boxRect.Y;
                        float s = boxRect.Width;
                        e.Graphics.DrawLines(checkPen, new[]
                        {
                            new PointF(x + s * 0.22f, y + s * 0.52f),
                            new PointF(x + s * 0.42f, y + s * 0.74f),
                            new PointF(x + s * 0.80f, y + s * 0.28f)
                        });
                    }
                    e.Graphics.SmoothingMode = oldMode;
                }

                var flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak;
                if (!chk.UseMnemonic)
                    flags |= TextFormatFlags.NoPrefix;

                TextRenderer.DrawText(
                    e.Graphics,
                    chk.Text,
                    chk.Font,
                    textRect,
                    MutedTextColor,
                    flags);
            }
        }

        private static void Control_EnabledChanged(object sender, EventArgs e)
        {
            if (!IsDarkActive) return;
            if (sender is Control c)
            {
                c.BackColor = c.Enabled ? SurfaceColor : DisabledSurfaceColor;
                c.ForeColor = c.Enabled ? TextColor : MutedTextColor;
                c.Invalidate();
            }
        }

        private static void StyleComboBoxDark(ComboBox cb)
        {
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = cb.Enabled ? SurfaceColor : DisabledSurfaceColor;
            cb.ForeColor = cb.Enabled ? TextColor : MutedTextColor;
            cb.ItemHeight = Math.Max(16, TextRenderer.MeasureText("Wg", cb.Font).Height + 4);
            cb.DrawMode = DrawMode.OwnerDrawFixed;
            cb.DrawItem -= ComboBox_DrawItem;
            cb.DrawItem += ComboBox_DrawItem;
            cb.EnabledChanged -= Control_EnabledChanged;
            cb.EnabledChanged += Control_EnabledChanged;

            if (cb.IsHandleCreated) { try { SetWindowTheme(cb.Handle, "", ""); } catch { } }
            SetScrollbarTheme(cb, true);
            AttachOnce(cb, () => new DarkComboBoxPainter(cb));
        }

        private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (!(sender is ComboBox cb)) return;

            var isDisabled = !cb.Enabled;
            var isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected && !isDisabled;

            Color back;
            Color fore;
            if (IsDarkActive)
            {
                back = isDisabled ? DisabledSurfaceColor : (isSelected ? AccentColor : SurfaceColor);
                fore = isDisabled ? MutedTextColor : TextColor;
            }
            else
            {
                back = isDisabled ? SystemColors.Control : (isSelected ? SystemColors.Highlight : SystemColors.Window);
                fore = isDisabled ? SystemColors.GrayText : (isSelected ? SystemColors.HighlightText : SystemColors.WindowText);
            }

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

        private static void StyleDataGridViewDark(DataGridView dgv)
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
            dgv.DefaultCellStyle.SelectionForeColor = AccentTextColor;
        }

        private static void StyleTabControlDark(TabControl tabControl)
        {
            AttachOnce(tabControl, () => new TabControlDarkBorderPainter(tabControl));

            if (tabControl.IsHandleCreated)
            {
                try { SetWindowTheme(tabControl.Handle, "", ""); }
                catch { }
            }

            if (tabControl.DrawMode != TabDrawMode.OwnerDrawFixed)
                tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;

            tabControl.Invalidate(true);
        }

        private sealed class DarkBorderWindowPainter : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private const int WM_NCPAINT = 0x0085;
            private const int WM_NCACTIVATE = 0x0086;
            private readonly Control _control;

            public DarkBorderWindowPainter(Control control)
            {
                _control = control;
                if (_control.IsHandleCreated && Handle != _control.Handle)
                {
                    if (Handle != IntPtr.Zero) ReleaseHandle();
                    try { AssignHandle(_control.Handle); } catch { }
                    RedrawBorder();
                }
                EventHandler onHandleCreated = (s, e) =>
                {
                    if (_control.IsDisposed || !_control.IsHandleCreated) return;
                    if (Handle != IntPtr.Zero && Handle != _control.Handle) ReleaseHandle();
                    if (Handle != _control.Handle)
                    {
                        try { AssignHandle(_control.Handle); } catch { }
                    }
                    RedrawBorder();
                };
                EventHandler onHandleDestroyed = (s, e) => { if (Handle != IntPtr.Zero) ReleaseHandle(); };
                EventHandler onRedraw = (s, e) => RedrawBorder();
                EventHandler onDisposed = null;
                onDisposed = (s, e) =>
                {
                    _control.HandleCreated -= onHandleCreated;
                    _control.HandleDestroyed -= onHandleDestroyed;
                    _control.GotFocus -= onRedraw;
                    _control.LostFocus -= onRedraw;
                    _control.SizeChanged -= onRedraw;
                    _control.VisibleChanged -= onRedraw;
                    _control.Disposed -= onDisposed;
                    if (Handle != IntPtr.Zero) ReleaseHandle();
                };
                _control.HandleCreated += onHandleCreated;
                _control.HandleDestroyed += onHandleDestroyed;
                _control.GotFocus += onRedraw;
                _control.LostFocus += onRedraw;
                _control.SizeChanged += onRedraw;
                _control.VisibleChanged += onRedraw;
                _control.Disposed += onDisposed;
            }

            private void RedrawBorder()
            {
                if (IsDarkActive && _control.IsHandleCreated)
                    DrawDarkBorder();
            }

            private void DrawDarkBorder()
            {
                if (!_control.IsHandleCreated) return;
                IntPtr hdc = GetWindowDC(_control.Handle);
                if (hdc != IntPtr.Zero)
                {
                    try
                    {
                        using (var g = Graphics.FromHdc(hdc))
                        using (var pen = new Pen(BorderColor, 1))
                        {
                            g.DrawRectangle(pen, 0, 0, _control.Width - 1, _control.Height - 1);
                            bool is3D = (_control is TextBox tb3d && tb3d.BorderStyle == BorderStyle.Fixed3D)
                                || (_control is RichTextBox rtb3d && rtb3d.BorderStyle == BorderStyle.Fixed3D)
                                || (_control is ListBox lb3d && lb3d.BorderStyle == BorderStyle.Fixed3D);
                            if (is3D && _control.Width > 3 && _control.Height > 3)
                            {
                                using (var innerPen = new Pen(_control.BackColor, 1))
                                    g.DrawRectangle(innerPen, 1, 1, _control.Width - 3, _control.Height - 3);
                            }
                            if (_control is TextBox tb && tb.Enabled && tb.Focused)
                            {
                                using (var accentPen = new Pen(AccentColor, 1))
                                {
                                    g.DrawLine(accentPen, 1, _control.Height - 1, _control.Width - 2, _control.Height - 1);
                                    g.DrawLine(accentPen, 1, _control.Height - 2, _control.Width - 2, _control.Height - 2);
                                }
                            }
                        }
                    }
                    finally
                    {
                        ReleaseDC(_control.Handle, hdc);
                    }
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (IsDarkActive && m.Msg == 0x0014 && _control is ListBox lbErase && lbErase.IsHandleCreated)
                {
                    if (m.WParam != IntPtr.Zero)
                    {
                        int itemsHeight = lbErase.Items.Count * lbErase.ItemHeight;
                        if (itemsHeight < lbErase.ClientSize.Height)
                        {
                            using (var g = Graphics.FromHdc(m.WParam))
                            using (var brush = new SolidBrush(lbErase.Enabled ? SurfaceColor : DisabledSurfaceColor))
                            {
                                g.FillRectangle(brush, 0, itemsHeight, lbErase.ClientSize.Width, lbErase.ClientSize.Height - itemsHeight);
                            }
                        }
                    }
                    m.Result = (IntPtr)1;
                    return;
                }

                if (IsDarkActive && (m.Msg == WM_NCPAINT || m.Msg == WM_NCACTIVATE) && (_control is TextBox || _control is ListBox))
                {
                    m.Result = IntPtr.Zero;
                    DrawDarkBorder();
                    return;
                }

                base.WndProc(ref m);

                if (IsDarkActive && _control.IsHandleCreated &&
                    (m.Msg == WM_NCPAINT || m.Msg == WM_NCACTIVATE || (m.Msg == WM_PAINT && (_control is TextBox || _control is ListBox || _control is NumericUpDown || _control is DataGridView))))
                {
                    DrawDarkBorder();
                }
            }
        }

        private sealed class DarkComboBoxPainter : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private const int WM_ERASEBKGND = 0x0014;
            private const int WM_SETFOCUS = 0x0007;
            private const int WM_KILLFOCUS = 0x0008;

            [StructLayout(LayoutKind.Sequential)]
            private struct RECT
            {
                public int Left;
                public int Top;
                public int Right;
                public int Bottom;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct PAINTSTRUCT
            {
                public IntPtr hdc;
                public bool fErase;
                public RECT rcPaint;
                public bool fRestore;
                public bool fIncUpdate;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
                public byte[] rgbReserved;
            }

            [DllImport("user32.dll")]
            private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

            [DllImport("user32.dll")]
            private static extern bool EndPaint(IntPtr hWnd, [In] ref PAINTSTRUCT lpPaint);

            private readonly ComboBox _cb;
            private bool _isHovered;

            public DarkComboBoxPainter(ComboBox cb)
            {
                _cb = cb;
                _cb.HandleCreated += OnHandleCreated;
                _cb.HandleDestroyed += OnHandleDestroyed;
                _cb.Disposed += OnDisposed;
                if (_cb.IsHandleCreated)
                    Attach();
            }

            private void OnHandleCreated(object sender, EventArgs e) => Attach();
            private void OnHandleDestroyed(object sender, EventArgs e) => Detach();
            private void OnDisposed(object sender, EventArgs e)
            {
                _cb.HandleCreated -= OnHandleCreated;
                _cb.HandleDestroyed -= OnHandleDestroyed;
                _cb.Disposed -= OnDisposed;
                Detach();
            }

            private void OnMouseEnter(object sender, EventArgs e) { _isHovered = true; if (IsDarkActive) _cb.Invalidate(); }
            private void OnMouseLeave(object sender, EventArgs e) { _isHovered = false; if (IsDarkActive) _cb.Invalidate(); }

            private void OnDropDownClosed(object sender, EventArgs e)
            {
                if (_cb.IsHandleCreated && !_cb.IsDisposed)
                {
                    _isHovered = _cb.ClientRectangle.Contains(_cb.PointToClient(Cursor.Position));
                    if (IsDarkActive) _cb.Invalidate();
                }
            }

            private void Attach()
            {
                if (_cb.IsHandleCreated && Handle != _cb.Handle)
                    AssignHandle(_cb.Handle);

                _cb.MouseEnter -= OnMouseEnter;
                _cb.MouseEnter += OnMouseEnter;
                _cb.MouseLeave -= OnMouseLeave;
                _cb.MouseLeave += OnMouseLeave;
                _cb.DropDownClosed -= OnDropDownClosed;
                _cb.DropDownClosed += OnDropDownClosed;

                if (_cb.IsHandleCreated)
                {
                    try { SetWindowTheme(_cb.Handle, IsDarkActive ? "" : "Explorer", null); }
                    catch { }
                }
            }

            private void Detach()
            {
                _cb.MouseEnter -= OnMouseEnter;
                _cb.MouseLeave -= OnMouseLeave;
                _cb.DropDownClosed -= OnDropDownClosed;
                _isHovered = false;
                ReleaseHandle();
            }

            private void RenderDarkComboBox(Graphics targetGraphics)
            {
                int w = Math.Max(1, _cb.Width);
                int h = Math.Max(1, _cb.Height);

                using (var buffer = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
                using (var g = Graphics.FromImage(buffer))
                {
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                    var isDisabled = !_cb.Enabled;
                    var back = isDisabled ? DisabledSurfaceColor : SurfaceColor;
                    var fore = isDisabled ? MutedTextColor : TextColor;
                    var btnBack = isDisabled ? DisabledSurfaceColor : (_isHovered || _cb.DroppedDown ? SurfaceHoverColor : HeaderColor);
                    var borderCol = (!isDisabled && (_isHovered || _cb.DroppedDown)) ? AccentColor : BorderColor;
                    int buttonWidth = SystemInformation.VerticalScrollBarWidth;

                    var fullRect = new Rectangle(0, 0, w, h);
                    var buttonRect = new Rectangle(w - buttonWidth, 1, buttonWidth - 1, h - 2);
                    var textRect = new Rectangle(4, 1, Math.Max(0, w - buttonWidth - 6), h - 2);

                    using (var backBrush = new SolidBrush(back))
                        g.FillRectangle(backBrush, fullRect);

                    using (var btnBrush = new SolidBrush(btnBack))
                        g.FillRectangle(btnBrush, buttonRect);

                    using (var borderPen = new Pen(borderCol, 1))
                    {
                        g.DrawLine(borderPen, buttonRect.Left, 1, buttonRect.Left, h - 2);
                        g.DrawRectangle(borderPen, 0, 0, w - 1, h - 1);
                    }

                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    int cx = buttonRect.Left + buttonRect.Width / 2;
                    int cy = buttonRect.Top + buttonRect.Height / 2;
                    using (var arrowPen = new Pen(fore, 1.5f))
                    {
                        g.DrawLines(arrowPen, new[]
                        {
                            new Point(cx - 4, cy - 2),
                            new Point(cx, cy + 2),
                            new Point(cx + 4, cy - 2)
                        });
                    }

                    string text = _cb.SelectedIndex >= 0
                        ? _cb.GetItemText(_cb.Items[_cb.SelectedIndex])
                        : _cb.Text;

                    TextRenderer.DrawText(
                        g,
                        text,
                        _cb.Font,
                        textRect,
                        fore,
                        back,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    bool showFocusCues = false;
                    try { showFocusCues = _showFocusCuesProp != null && (bool)_showFocusCuesProp.GetValue(_cb); } catch { }
                    if (_cb.Focused && !_cb.DroppedDown && showFocusCues)
                    {
                        var focusRect = new Rectangle(3, 3, Math.Max(0, w - buttonWidth - 5), Math.Max(0, h - 6));
                        ControlPaint.DrawFocusRectangle(g, focusRect, fore, back);
                    }

                    targetGraphics.DrawImageUnscaled(buffer, 0, 0);
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (IsDarkActive && m.Msg == WM_ERASEBKGND)
                {
                    m.Result = (IntPtr)1;
                    return;
                }

                if (IsDarkActive && m.Msg == WM_PAINT && _cb.IsHandleCreated)
                {
                    PAINTSTRUCT ps;
                    IntPtr hdc = BeginPaint(_cb.Handle, out ps);
                    if (hdc != IntPtr.Zero)
                    {
                        try
                        {
                            using (var g = Graphics.FromHdc(hdc))
                            {
                                RenderDarkComboBox(g);
                            }
                        }
                        finally
                        {
                            EndPaint(_cb.Handle, ref ps);
                        }
                    }
                    m.Result = IntPtr.Zero;
                    return;
                }

                base.WndProc(ref m);

                if (IsDarkActive && _cb.IsHandleCreated &&
                    (m.Msg == WM_SETFOCUS || m.Msg == WM_KILLFOCUS))
                {
                    using (var g = Graphics.FromHwnd(_cb.Handle))
                    {
                        RenderDarkComboBox(g);
                    }
                }
            }
        }

        private sealed class FormThemeWindowHook : NativeWindow
        {
            private const int WM_ERASEBKGND = 0x0014;
            private const int WM_SHOWWINDOW = 0x0018;
            private const int WM_SETTINGCHANGE = 0x001A;
            private const int GWL_EXSTYLE = -20;
            private const int WS_EX_COMPOSITED = 0x02000000;

            [DllImport("user32.dll", SetLastError = true)]
            private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

            [DllImport("user32.dll")]
            private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

            private readonly Form _form;
            private bool _isRevealing;
            private bool _initialShowCompleted;

            public FormThemeWindowHook(Form form)
            {
                _form = form;
                _form.HandleCreated += OnHandleCreated;
                _form.HandleDestroyed += OnHandleDestroyed;
                _form.Disposed += OnDisposed;
                if (_form.IsHandleCreated)
                    Attach();
            }

            private void OnHandleCreated(object sender, EventArgs e) => Attach();
            private void OnHandleDestroyed(object sender, EventArgs e) => ReleaseHandle();
            private void OnDisposed(object sender, EventArgs e) => Detach();

            private void Detach()
            {
                _form.HandleCreated -= OnHandleCreated;
                _form.HandleDestroyed -= OnHandleDestroyed;
                _form.Disposed -= OnDisposed;
                ReleaseHandle();
            }

            public void MarkInitialShowCompleted() => _initialShowCompleted = true;

            private void Attach()
            {
                if (_form.IsHandleCreated && Handle != _form.Handle)
                    AssignHandle(_form.Handle);

                // WS_EX_COMPOSITED отключен: обычной двойной буферизации контролов достаточно,
                // а композитный рендер замедляет переключение вкладок с OwnerDraw ListBox и GroupBox.
            }

            private void RevealAfterFirstPaint()
            {
                if (!_initialShowCompleted || _isRevealing || _form.IsDisposed || !_form.IsHandleCreated)
                    return;

                _isRevealing = true;
                double targetOpacity = _form.Opacity > 0 ? _form.Opacity : 1.0;
                _form.Opacity = 0;

                try
                {
                    _form.BeginInvoke((Action)(() =>
                    {
                        try
                        {
                            if (!_form.IsDisposed && _form.IsHandleCreated)
                            {
                                _form.Invalidate(true);
                                _form.Update();
                            }
                        }
                        finally
                        {
                            try
                            {
                                if (!_form.IsDisposed)
                                    _form.Opacity = targetOpacity;
                            }
                            catch { }
                            _isRevealing = false;
                        }
                    }));
                }
                catch
                {
                    if (!_form.IsDisposed)
                        _form.Opacity = targetOpacity;
                    _isRevealing = false;
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (IsDarkActive && m.Msg == WM_SHOWWINDOW && m.WParam != IntPtr.Zero)
                {
                    RevealAfterFirstPaint();
                }

                if (IsDarkActive && m.Msg == WM_ERASEBKGND && m.WParam != IntPtr.Zero)
                {
                    using (var g = Graphics.FromHdc(m.WParam))
                    using (var brush = new SolidBrush(BackgroundColor))
                    {
                        g.FillRectangle(brush, _form.ClientRectangle);
                    }
                    m.Result = (IntPtr)1;
                    return;
                }

                base.WndProc(ref m);

                if (m.Msg == WM_SETTINGCHANGE && m.LParam.ToInt64() > 0xFFFF)
                {
                    string settingName = Marshal.PtrToStringAuto(m.LParam);
                    if (string.Equals(settingName, "ImmersiveColorSet", StringComparison.OrdinalIgnoreCase))
                    {
                        ScheduleThemeRefresh(_form);
                    }
                }
            }
        }

        private static bool SameRgb(Color a, Color b)
        {
            return a.R == b.R && a.G == b.G && a.B == b.B;
        }

        private static void ReportThemeError(string context, Exception ex)
        {
            if (ex == null) return;
            string details = "[DarkThemeHelper] " + context + Environment.NewLine + ex;
            System.Diagnostics.Debug.WriteLine(details);
            System.Diagnostics.Trace.TraceError(details);

            if (_themeErrorShown) return;
            _themeErrorShown = true;

            try
            {
                MessageBox.Show(
                    "Theme error in " + context + ":" + Environment.NewLine + Environment.NewLine + ex,
                    "DarkThemeHelper Debug",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch { }
        }

        private static void EnableDoubleBufferingTree(Control root)
        {
            if (root == null || root.IsDisposed) return;
            EnableDoubleBuffering(root);
            foreach (Control child in root.Controls)
            {
                EnableDoubleBufferingTree(child);
            }
        }

        private static void EnableDoubleBuffering(Control control)
        {
            try
            {
                _doubleBufferedProp?.SetValue(control, true, null);
            }
            catch { }
        }

        private sealed class TabControlDarkBorderPainter : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private const int WM_ERASEBKGND = 0x0014;

            [StructLayout(LayoutKind.Sequential)]
            private struct RECT
            {
                public int Left;
                public int Top;
                public int Right;
                public int Bottom;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct PAINTSTRUCT
            {
                public IntPtr hdc;
                public bool fErase;
                public RECT rcPaint;
                public bool fRestore;
                public bool fIncUpdate;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
                public byte[] rgbReserved;
            }

            [DllImport("user32.dll")]
            private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

            [DllImport("user32.dll")]
            private static extern bool EndPaint(IntPtr hWnd, [In] ref PAINTSTRUCT lpPaint);

            private readonly TabControl _tab;

            public TabControlDarkBorderPainter(TabControl tab)
            {
                _tab = tab;
                EventHandler onCreated = (s, e) => Attach();
                EventHandler onDestroyed = (s, e) => { if (Handle != IntPtr.Zero) ReleaseHandle(); };
                EventHandler onDisposed = null;
                onDisposed = (s, e) =>
                {
                    _tab.HandleCreated -= onCreated;
                    _tab.HandleDestroyed -= onDestroyed;
                    _tab.Disposed -= onDisposed;
                    if (Handle != IntPtr.Zero) ReleaseHandle();
                };
                _tab.HandleCreated += onCreated;
                _tab.HandleDestroyed += onDestroyed;
                _tab.Disposed += onDisposed;
                if (_tab.IsHandleCreated)
                    Attach();
            }

            private void Attach()
            {
                if (_tab.IsDisposed || !_tab.IsHandleCreated) return;
                if (Handle != IntPtr.Zero && Handle != _tab.Handle) ReleaseHandle();
                if (Handle != _tab.Handle)
                {
                    try { AssignHandle(_tab.Handle); } catch { }
                }

                if (_tab.IsHandleCreated)
                {
                    try { SetWindowTheme(_tab.Handle, IsDarkActive ? "" : "Explorer", null); }
                    catch { }
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (!IsDarkActive)
                {
                    base.WndProc(ref m);
                    return;
                }

                if (m.Msg == WM_ERASEBKGND)
                {
                    m.Result = (IntPtr)1;
                    return;
                }

                if (m.Msg == 0x002B || m.Msg == 0x202B) // WM_DRAWITEM / OCM_DRAWITEM
                {
                    m.Result = (IntPtr)1;
                    return;
                }

                if (m.Msg == WM_PAINT && _tab.IsHandleCreated)
                {
                    PAINTSTRUCT ps;
                    IntPtr hdc = BeginPaint(_tab.Handle, out ps);
                    if (hdc != IntPtr.Zero)
                    {
                        try
                        {
                            int w = Math.Max(1, _tab.Width);
                            int h = Math.Max(1, _tab.Height);

                            Color bgCol = IsDarkActive ? BackgroundColor : SystemColors.Control;
                            Color hdrCol = IsDarkActive ? HeaderColor : SystemColors.Control;
                            Color activeTabCol = IsDarkActive ? SurfaceColor : Color.White;
                            Color inactiveTabCol = IsDarkActive ? HeaderColor : Color.FromArgb(240, 240, 240);
                            Color activeTextCol = IsDarkActive ? TextColor : Color.FromArgb(25, 25, 25);
                            Color inactiveTextCol = IsDarkActive ? MutedTextColor : Color.FromArgb(95, 95, 95);
                            Color borderCol = IsDarkActive ? BorderColor : Color.FromArgb(217, 217, 217);
                            Color pageGapCol = IsDarkActive ? BackgroundColor : Color.White;

                            using (var buffer = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb))
                            using (var g = Graphics.FromImage(buffer))
                            {
                                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                                using (var bgBrush = new SolidBrush(bgCol))
                                    g.FillRectangle(bgBrush, 0, 0, w, h);

                                if (_tab.TabCount > 0)
                                {
                                    var display = _tab.DisplayRectangle;
                                    var firstTab = _tab.GetTabRect(0);
                                    var headerBottom = firstTab.Bottom;

                                    using (var headerBrush = new SolidBrush(hdrCol))
                                        g.FillRectangle(headerBrush, 0, 0, w, headerBottom + 2);

                                    for (int i = 0; i < _tab.TabCount; i++)
                                    {
                                        var tabRect = _tab.GetTabRect(i);
                                        var isSelected = (i == _tab.SelectedIndex);
                                        var drawRect = new Rectangle(tabRect.X, tabRect.Y, tabRect.Width, headerBottom - tabRect.Y);
                                        var tabBack = isSelected ? activeTabCol : inactiveTabCol;

                                        using (var backBrush = new SolidBrush(tabBack))
                                            g.FillRectangle(backBrush, drawRect);

                                        if (isSelected)
                                        {
                                            if (IsDarkActive)
                                            {
                                                using (var accentBrush = new SolidBrush(AccentColor))
                                                    g.FillRectangle(accentBrush, drawRect.X, drawRect.Bottom - 3, drawRect.Width, 3);
                                            }
                                            else
                                            {
                                                using (var borderPen = new Pen(borderCol))
                                                {
                                                    g.DrawLine(borderPen, drawRect.Left, drawRect.Top, drawRect.Right - 1, drawRect.Top);
                                                    g.DrawLine(borderPen, drawRect.Left, drawRect.Top, drawRect.Left, drawRect.Bottom);
                                                    g.DrawLine(borderPen, drawRect.Right - 1, drawRect.Top, drawRect.Right - 1, drawRect.Bottom);
                                                }
                                            }
                                        }
                                        else
                                        {
                                            if (IsDarkActive)
                                            {
                                                using (var sepPen = new Pen(borderCol))
                                                    g.DrawLine(sepPen, drawRect.Right - 1, drawRect.Y + 4, drawRect.Right - 1, drawRect.Bottom - 4);
                                            }
                                            else
                                            {
                                                using (var borderPen = new Pen(borderCol))
                                                    g.DrawRectangle(borderPen, drawRect.Left, drawRect.Top + 1, drawRect.Width - 1, drawRect.Height - 2);
                                            }
                                        }

                                        TextRenderer.DrawText(
                                            g,
                                            _tab.TabPages[i].Text,
                                            _tab.Font,
                                            drawRect,
                                            isSelected ? activeTextCol : inactiveTextCol,
                                            tabBack,
                                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                                    }

                                    using (var gapBrush = new SolidBrush(pageGapCol))
                                    {
                                        int topGap = Math.Max(0, display.Top - headerBottom);
                                        if (topGap > 0)
                                            g.FillRectangle(gapBrush, 0, headerBottom, w, topGap);

                                        if (display.Left > 0)
                                            g.FillRectangle(gapBrush, 0, headerBottom, display.Left, h - headerBottom);

                                        int rightGap = Math.Max(0, w - display.Right);
                                        if (rightGap > 0)
                                            g.FillRectangle(gapBrush, display.Right, headerBottom, rightGap, h - headerBottom);

                                        int bottomGap = Math.Max(0, h - display.Bottom);
                                        if (bottomGap > 0)
                                            g.FillRectangle(gapBrush, 0, display.Bottom, w, bottomGap);
                                    }

                                    using (var borderPen = new Pen(borderCol, 1))
                                    {
                                        g.DrawRectangle(
                                            borderPen,
                                            Math.Max(0, display.Left - 1),
                                            Math.Max(0, display.Top - 1),
                                            Math.Min(w - 1, display.Width + 1),
                                            Math.Min(h - 1, display.Height + 1));
                                    }
                                }

                                using (var screenG = Graphics.FromHdc(hdc))
                                    screenG.DrawImageUnscaled(buffer, 0, 0);
                            }
                        }
                        finally
                        {
                            EndPaint(_tab.Handle, ref ps);
                        }
                    }

                    m.Result = IntPtr.Zero;
                    return;
                }

                base.WndProc(ref m);
            }
        }

        private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
        {
            public DarkToolStripRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (!e.Item.Enabled)
                    e.TextColor = MutedTextColor;
                else if (e.Item.Selected)
                    e.TextColor = AccentTextColor;
                else
                    e.TextColor = TextColor;

                base.OnRenderItemText(e);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (var pen = new Pen(BorderColor))
                {
                    if (e.ToolStrip is ContextMenuStrip)
                        e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                    else
                        e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
                }
            }
        }

        private sealed class DarkColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => SurfaceColor;
            public override Color ImageMarginGradientBegin => SurfaceColor;
            public override Color ImageMarginGradientMiddle => SurfaceColor;
            public override Color ImageMarginGradientEnd => SurfaceColor;
            public override Color MenuBorder => BorderColor;
            public override Color MenuItemBorder => AccentColor;
            public override Color MenuItemSelected => AccentColor;
            public override Color MenuStripGradientBegin => HeaderColor;
            public override Color MenuStripGradientEnd => HeaderColor;
            public override Color StatusStripGradientBegin => HeaderColor;
            public override Color StatusStripGradientEnd => HeaderColor;
            public override Color SeparatorDark => BorderColor;
            public override Color SeparatorLight => BorderColor;
        }
    }
}
