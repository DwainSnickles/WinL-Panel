using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// The Colors editor for the master panel: palette rows with per-colour shade sliders, the
    /// fill choices and the colours' own brightness. It edits a <see cref="ImagePanel"/>; the
    /// picture verbs, filters and zoom/pan live in <see cref="ImagesEditor"/>.
    /// </summary>
    [ToolboxItem(false)]
    public sealed partial class ColorsEditor : UserControl
    {
        internal static readonly Color Back = Color.FromArgb(20, 26, 37);
        internal static readonly Color Panel = Color.FromArgb(30, 41, 59);
        internal static readonly Color Edge = Color.FromArgb(51, 65, 85);
        internal static readonly Color Fg = Color.FromArgb(226, 232, 240);
        internal static readonly Color Dim = Color.FromArgb(148, 163, 184);
        internal static readonly Color Accent = Color.FromArgb(0, 200, 255);

        /// <summary>Height the fixed block layout needs; the master panel scrolls past it.</summary>
        public const int PreferredEditorHeight = 296;

        /// <summary>The fill choices, in the order of <see cref="ColorFill.FillMode"/>.</summary>
        private static readonly string[] FillModes =
        {
            "None",
            "Mixed Colors",
            "Vertical",
            "Horizontal",
            "Diagonal",
            "Reverse Diagonal",
            "Radial",
            "Diamond"
        };

        private const int ColorRows = 5;

        /// <summary>The COLOR SHADES heading text; its right end is what the value labels align to.</summary>
        private const string ShadeHeader =
            "COLOR SHADES \u2014 click a swatch to pick a color, drag a bar to darken or lighten it";

        /// <summary>Trackbar width, solved in <see cref="BuildLayout"/> from the header text.</summary>
        private int _barWidth = 200;

        private const int EditorRowHeight = 25;
        private const int SectionHeight = 18;
        private const int BlockGap = 6;
        private const int FillRowHeight = (EditorRowHeight * 2) + 14;
        private const int ColorBlockHeight = FillRowHeight + SectionHeight + (ColorRows * EditorRowHeight);
        private const int FilterBlockHeight = SectionHeight + EditorRowHeight;

        private ImagePanel? _panel;
        private bool _syncing;

        /// <summary>Where the picker was last left, so it reopens there rather than beside the editor.</summary>
        private static Point? _lastPickerLocation = LoadPickerLocation();

        /// <summary>The small file that carries the picker's position across app restarts.</summary>
        private static string PickerPositionFile => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinL Test",
            "color-picker-position.txt");

        private readonly Color?[] _rowColors = new Color?[ColorRows];
        private readonly Button[] _swatches = new Button[ColorRows];
        private readonly Label[] _hexLabels = new Label[ColorRows];
        private readonly TechTrackBar[] _shadeBars = new TechTrackBar[ColorRows];
        private readonly Label[] _shadeLabels = new Label[ColorRows];

        /// <summary>True while a bar is being pointed at a colour, so its own events stay quiet.</summary>
        private bool _configuringBars;

        private readonly RadioButton[] _fillRadios = new RadioButton[FillModes.Length];

        /// <summary>Parameterless constructor so the editor can be created by the designer.</summary>
        public ColorsEditor()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Back;
            ForeColor = Fg;
            Font = new Font("Segoe UI", 9F);
            Size = new Size(614, PreferredEditorHeight);

            // Bars and value labels end where the COLOR SHADES heading text ends: the label
            // column plus the bar plus the value column must reach that x, so the bar takes
            // the rest.
            _barWidth = Math.Clamp(ColorMixTextEnd() - 160, 120, Math.Max(120, Width - 176));
            InitializeComponent();
            BindDesignerControls();
        }

        /// <summary>Points the row arrays at the named controls the designer file creates.</summary>
        private void BindDesignerControls()
        {
            _swatches[0] = swatch0;
            _swatches[1] = swatch1;
            _swatches[2] = swatch2;
            _swatches[3] = swatch3;
            _swatches[4] = swatch4;
            _hexLabels[0] = hex0;
            _hexLabels[1] = hex1;
            _hexLabels[2] = hex2;
            _hexLabels[3] = hex3;
            _hexLabels[4] = hex4;
            _shadeBars[0] = weight0;
            _shadeBars[1] = weight1;
            _shadeBars[2] = weight2;
            _shadeBars[3] = weight3;
            _shadeBars[4] = weight4;
            _shadeLabels[0] = weightValue0;
            _shadeLabels[1] = weightValue1;
            _shadeLabels[2] = weightValue2;
            _shadeLabels[3] = weightValue3;
            _shadeLabels[4] = weightValue4;
            _fillRadios[0] = radMode0;
            _fillRadios[1] = radMode1;
            _fillRadios[2] = radMode2;
            _fillRadios[3] = radMode3;
            _fillRadios[4] = radMode4;
            _fillRadios[5] = radMode5;
            _fillRadios[6] = radMode6;
            _fillRadios[7] = radMode7;
        }

        /// <summary>The ImagePanel this editor writes to.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ImagePanel? TargetPanel
        {
            get => _panel;
            set
            {
                if (ReferenceEquals(_panel, value))
                {
                    return;
                }

                if (_panel is not null)
                {
                    _panel.ImageChanged -= Panel_ImageChanged;
                    _panel.Colors.Changed -= Colors_Changed;
                    _panel.EditorStateChanged -= Panel_EditorStateChanged;
                }

                _panel = value;

                if (_panel is not null)
                {
                    _panel.ImageChanged += Panel_ImageChanged;

                    // The colours live here, on the colour side of the panel.
                    _panel.Colors.Changed += Colors_Changed;
                    _panel.EditorStateChanged += Panel_EditorStateChanged;
                }

                SyncFromPanel();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _panel is not null)
            {
                _panel.ImageChanged -= Panel_ImageChanged;
                _panel.Colors.Changed -= Colors_Changed;
                _panel.EditorStateChanged -= Panel_EditorStateChanged;
            }

            base.Dispose(disposing);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            if (_panel is null)
            {
                TargetPanel = FindSiblingPanel();
            }

            SyncFromPanel();
        }

        private void Panel_ImageChanged(object? sender, EventArgs e) => SyncFromPanel();

        private void Colors_Changed(object? sender, EventArgs e) => SyncFromPanel();

        private void Panel_EditorStateChanged(object? sender, EventArgs e) => SyncFromPanel();

        private ImagePanel? FindSiblingPanel()
        {
            for (Control? parent = Parent; parent is not null; parent = parent.Parent)
            {
                ImagePanel? found = FindPanel(parent);

                if (found is not null)
                {
                    return found;
                }
            }

            return null;
        }

        private static ImagePanel? FindPanel(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is ImagePanel panel)
                {
                    return panel;
                }

                ImagePanel? nested = FindPanel(child);

                if (nested is not null)
                {
                    return nested;
                }
            }

            return null;
        }

        // =========================================================
        // LAYOUT
        // =========================================================

        /// <summary>Where the COLOR MIX heading's text stops, in editor pixels.</summary>
        private static int ColorMixTextEnd()
        {
            using var font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            return 2 + TextRenderer.MeasureText(ShadeHeader, font).Width;
        }


        /// <summary>Opens the picker for the panel's surface colour and shows the result.</summary>
        private async void PickBackColor()
        {
            // A gradient paints the back colour through its stops, so it is the only case worth
            // repainting live. With None or Mixed the wheel does nothing until OK.
            Action<Color>? preview = HasGradientFill ? PreviewBackColor : null;

            var (picked, _) = await ShowColorPickerAsync(_panel?.BackColor ?? Back, false, preview);

            if (picked is not { } color)
            {
                return;
            }

            Apply("BackColor", panel => panel.BackColor = color);
            ShowBackColor(color);
        }

        /// <summary>True when the fill is one of the gradients, not None or Mixed.</summary>
        private bool HasGradientFill =>
            _panel is { } panel &&
            (int)panel.Colors.Mode >= (int)ColorFill.FillMode.Vertical;

        /// <summary>Paints the L with the colour under the wheel while the picker is open.</summary>
        private void PreviewBackColor(Color color)
        {
            if (_panel is not { } panel)
            {
                return;
            }
            
            // Live preview of the L only. The back swatch and its hex label are left alone until
            // OK, and no undo step is recorded while the wheel is moving.
            panel.BackColor = color;
            panel.Invalidate();
        }

        /// <summary>Opens the picker for a palette row, with the option to set the background too.</summary>
        private async void PickColor(int index)
        {
            Color initial = _rowColors[index] ?? Accent;

            var (picked, setBackground) = await ShowColorPickerAsync(initial, true);

            if (picked is not { } color)
            {
                return;
            }

            _rowColors[index] = color;
            ShowColor(index, color);

            // A newly picked colour has no shade yet: it is the new origin for this row.
            ConfigureShadeBar(index, color, 0);
            PushShades();

            if (setBackground)
            {
                Apply("BackColor", panel => panel.BackColor = color);
                ShowBackColor(color);
            }
        }

        private bool _pickerOpen;

        /// <summary>
        /// Shows the colour picker beside the editor's window without blocking. A modal dialog
        /// nests a second message loop inside DesignToolsServer and hangs it, so the picker is
        /// modeless and both message pumps stay alive. It still closes itself on OK, Cancel and
        /// Esc, and only one picker can be open at a time.
        /// </summary>
        private async Task<(Color? Picked, bool SetBackground)> ShowColorPickerAsync(
            Color initial,
            bool allowBackgroundTarget,
            Action<Color>? preview = null)
        {
            if (_pickerOpen)
            {
                return (null, false);
            }

            _pickerOpen = true;

            try
            {
                using var dialog = new PickerWindow(initial, allowBackgroundTarget);

                // Own the picker to a real top-level window. Owning it to the borderless form
                // hosted inside the ImagePanel left it behind that child window, which read as
                // the application having frozen.
                Form? owner = TopLevelForm(this);

                // Only the designer needs a topmost picker: it runs in its own process and
                // would otherwise open behind Visual Studio.
                dialog.TopMost = owner is null || _panel?.IsDesignSurface == true;

                if (preview is not null)
                {
                    dialog.SelectedColorChanged += (_, _) => preview(dialog.SelectedColor);
                }

                if (owner is not null)
                {
                    // Reopen where the user last dragged it; fall back to beside the editor when
                    // that spot is gone (first use, monitor removed, resolution changed).
                    if (_lastPickerLocation is { } spot && IsOnScreen(spot, dialog.Size))
                    {
                        dialog.Location = spot;
                    }
                    else
                    {
                        PlaceNear(owner, dialog);
                    }
                }
                else
                {
                    dialog.StartPosition = FormStartPosition.CenterScreen;
                }

                var closed = new TaskCompletionSource<DialogResult>();
                dialog.FormClosed += (_, _) => closed.TrySetResult(dialog.DialogResult);

                if (owner is null)
                {
                    dialog.Show();
                }
                else
                {
                    dialog.Show(owner);
                }

                // A modeless window does not take the foreground by itself, so without this the
                // picker can open behind the workspace and look like nothing happened.
                dialog.BringToFront();
                dialog.Activate();

                DialogResult result = await closed.Task;

                if (owner is not null && IsOnScreen(dialog.Location, dialog.Size))
                {
                    SavePickerLocation(dialog.Location);
                }

                if (result != DialogResult.OK)
                {
                    // The preview was never an edit, so put the surface back as it was.
                    preview?.Invoke(initial);
                    return (null, false);
                }

                return (dialog.SelectedColor, dialog.SetBackgroundToo);
            }
            finally
            {
                _pickerOpen = false;
            }
        }

        /// <summary>
        /// The nearest top-level form above a control. An editor hosted on the workspace would
        /// otherwise report the borderless child form as its owner.
        /// </summary>
        private static Form? TopLevelForm(Control control)
        {
            Form? form = control.FindForm();

            while (form is { TopLevel: false })
            {
                form = form.Parent?.FindForm();
            }

            return form;
        }

        /// <summary>
        /// Puts the picker beside the editor's window, vertically centred on it, and keeps it
        /// inside the screen's working area so it never hangs off the desktop.
        /// </summary>
        private static void PlaceNear(Form owner, Form dialog)
        {
            Rectangle working = Screen.FromControl(owner).WorkingArea;
            Point edge = owner.PointToScreen(new Point(owner.Width, owner.Height / 2));

            int x = edge.X + 8;

            if (x + dialog.Width > working.Right)
            {
                x = owner.PointToScreen(Point.Empty).X - dialog.Width - 8;
            }

            x = Math.Clamp(x, working.Left, Math.Max(working.Left, working.Right - dialog.Width));

            int y = Math.Clamp(
                edge.Y - (dialog.Height / 2),
                working.Top,
                Math.Max(working.Top, working.Bottom - dialog.Height));

            dialog.StartPosition = FormStartPosition.Manual;
            dialog.Location = new Point(x, y);
        }

        /// <summary>Reads the picker's last position; a missing or unreadable file means "none yet".</summary>
        private static Point? LoadPickerLocation()
        {
            try
            {
                string file = PickerPositionFile;

                if (!File.Exists(file))
                {
                    return null;
                }

                string[] parts = File.ReadAllText(file).Trim().Split(',');

                if (parts.Length == 2 &&
                    int.TryParse(parts[0], out int x) &&
                    int.TryParse(parts[1], out int y))
                {
                    return new Point(x, y);
                }
            }
            catch (IOException)
            {
                // The position is a convenience; a broken file just means "place it beside the editor".
            }
            catch (UnauthorizedAccessException)
            {
            }

            return null;
        }

        /// <summary>Stores the picker's position in memory and in the small position file.</summary>
        private static void SavePickerLocation(Point location)
        {
            _lastPickerLocation = location;

            try
            {
                string? folder = Path.GetDirectoryName(PickerPositionFile);

                if (folder is not null)
                {
                    Directory.CreateDirectory(folder);
                }

                File.WriteAllText(PickerPositionFile, $"{location.X},{location.Y}");
            }
            catch (IOException)
            {
                // Failing to save must never interrupt picking.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        /// <summary>True when enough of the window is visible on some monitor to be usable.</summary>
        private static bool IsOnScreen(Point location, Size size)
        {
            Rectangle window = new(location, size);

            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle visible = Rectangle.Intersect(window, screen.WorkingArea);

                if (visible.Width >= 120 && visible.Height >= 60)
                {
                    return true;
                }
            }

            return false;
        }

        private void FillMode_Changed(int mode)
        {
            if (_syncing || _panel is null)
            {
                return;
            }

            ImagePanel panel = _panel;

            panel.ApplyDesignEdit("ColorFillMode", p =>
            {
                p.ColorFillMode = (ColorFill.FillMode)mode;

                // Choosing a fill means the surface is meant to show colours, not just the plain
                // BackColor; picking None leaves the style alone.
                if (mode != (int)ColorFill.FillMode.None && p.BackgroundStyle == ImagePanel.LBackgroundStyle.None)
                {
                    p.BackgroundStyle = ImagePanel.LBackgroundStyle.Colors;
                }
            });
        }

        // =========================================================
        // ACTIONS
        // =========================================================

        private void BackSwatch_Click(object? sender, EventArgs e) => PickBackColor();

        private void Swatch_Click(object? sender, EventArgs e)
        {
            if (sender is Button { Tag: int index })
            {
                PickColor(index);
            }
        }

        private void ShadeBar_ValueChanged(object? sender, EventArgs e)
        {
            if (_syncing || _configuringBars || sender is not TechTrackBar bar || bar.Tag is not int index)
            {
                return;
            }

            _shadeLabels[index].Text = FormatShade(bar.Value);
            PushShades();
        }

        /// <summary>
        /// Points a row's slider at one colour: the range is the colour's own, so zero sits in
        /// the middle and the ends reach black and white. The slider carries the shade amount.
        /// </summary>
        private void ConfigureShadeBar(int index, Color color, int amount)
        {
            TechTrackBar bar = _shadeBars[index];
            int limit = ShadeLimit(color);

            _configuringBars = true;

            try
            {
                bar.Enabled = true;
                bar.MinValue = -limit;
                bar.MaxValue = limit;
                SetBar(bar, Math.Clamp(amount, -limit, limit));
            }
            finally
            {
                _configuringBars = false;
            }

            _shadeLabels[index].Text = FormatShade(bar.Value);

            // The row shows the colour that is actually in use - the picked colour with this
            // shade applied - so a drag is visible here as well as on the surface. The colour
            // being edited is still the unshaded one: returning to zero shows it again, and
            // it is what the editor reopens with.
            ShowColor(index, Shade(color, bar.Value, limit));
            _rowColors[index] = color;
        }

        /// <summary>Formats a shade amount with its direction: <c>+12</c>, <c>0</c>, <c>-30</c>.</summary>
        private static string FormatShade(int amount) => amount > 0 ? "+" + amount : amount.ToString();

        /// <summary>
        /// How far a colour can be pushed either way, in slider units. The range is symmetric so
        /// zero stays centred; it comes from the colour's lightness, so a mid colour gets a
        /// short range and a near-black or near-white one a long one.
        /// </summary>
        private static int ShadeLimit(Color color)
        {
            int lightness = (int)Math.Round(color.GetBrightness() * 100);

            return Math.Clamp(Math.Max(lightness, 100 - lightness), 1, 100);
        }

        /// <summary>
        /// Darkens (negative) or lightens (positive) one colour, keeping its hue and saturation.
        /// The ends of the slider reach pure black and pure white and zero leaves the colour
        /// untouched, so black and white need no special case.
        /// </summary>
        private static Color Shade(Color color, int amount, int limit)
        {
            if (amount == 0 || limit <= 0)
            {
                return color;
            }

            float lightness = color.GetBrightness();
            float fraction = Math.Clamp(amount / (float)limit, -1f, 1f);
            float target = fraction > 0f
                ? lightness + (fraction * (1f - lightness))
                : lightness + (fraction * lightness);

            return FromHsl(color.GetHue(), color.GetSaturation(), Math.Clamp(target, 0f, 1f), color.A);
        }

        /// <summary>Builds a colour from HSL, keeping the alpha it was given.</summary>
        private static Color FromHsl(float hue, float saturation, float lightness, int alpha)
        {
            if (saturation <= 0f)
            {
                int grey = ToByte(lightness);

                return Color.FromArgb(alpha, grey, grey, grey);
            }

            float high = lightness < 0.5f
                ? lightness * (1f + saturation)
                : lightness + saturation - (lightness * saturation);
            float low = (2f * lightness) - high;
            float turn = hue / 360f;

            return Color.FromArgb(
                alpha,
                Channel(low, high, turn + (1f / 3f)),
                Channel(low, high, turn),
                Channel(low, high, turn - (1f / 3f)));

            static int Channel(float low, float high, float t)
            {
                if (t < 0f)
                {
                    t += 1f;
                }
                else if (t > 1f)
                {
                    t -= 1f;
                }

                float value = t < (1f / 6f)
                    ? low + ((high - low) * 6f * t)
                    : t < 0.5f
                        ? high
                        : t < (2f / 3f)
                            ? low + ((high - low) * ((2f / 3f) - t) * 6f)
                            : low;

                return ToByte(value);
            }
        }

        private static int ToByte(float value) => (int)Math.Round(Math.Clamp(value, 0f, 1f) * 255f);

        /// <summary>The shaded colours for the rows that are in use.</summary>
        private static Color[] ShadePalette(IReadOnlyList<Color> colors, IReadOnlyList<int> amounts)
        {
            var shaded = new Color[colors.Count];

            for (int i = 0; i < colors.Count; i++)
            {
                Color color = colors[i];

                shaded[i] = Shade(color, i < amounts.Count ? amounts[i] : 0, ShadeLimit(color));
            }

            return shaded;
        }

        private void FillRadio_CheckedChanged(object? sender, EventArgs e)
        {
            if (sender is RadioButton { Checked: true, Tag: int mode })
            {
                FillMode_Changed(mode);
            }
        }

        private void Brightness_ValueChanged(object? sender, EventArgs e)
        {
            brightnessValue.Text = _brightness.Value.ToString();
            Apply("ColorBrightness", panel => panel.Colors.Brightness = _brightness.Value);
        }

        /// <summary>
        /// Writes the non-empty rows back to the panel. The shaded colours become its palette,
        /// so the design surface paints - and the designer saves - exactly what the sliders
        /// show, while the untouched colours and the shade amounts are kept beside them so this
        /// editor shows the colours it started from the next time it opens. Blend weights are
        /// left exactly as they were: the sliders no longer edit them.
        /// </summary>
        private void PushShades()
        {
            var bases = new List<Color>();
            var amounts = new List<int>();

            for (int i = 0; i < ColorRows; i++)
            {
                if (_rowColors[i] is { } color)
                {
                    bases.Add(color);
                    amounts.Add(_shadeBars[i].Value);
                }
            }

            if (_panel is not { } panel)
            {
                return;
            }

            Color[] shaded = ShadePalette(bases, amounts);

            panel.ApplyDesignEdit("ColorPalette", p =>
            {
                p.SetDesignShades(bases.ToArray(), amounts.ToArray(), shaded);
                p.Colors.SetPalette(shaded, p.Colors.Weights);
            });
        }

        /// <summary>Runs a property write against the bound panel, if any.</summary>
        private void Apply(string propertyName, Action<ImagePanel> write)
        {
            if (_syncing)
            {
                return;
            }

            if (_panel is { } panel)
            {
                panel.ApplyDesignEdit(propertyName, write);
                panel.Invalidate();
            }
        }

        // =========================================================
        // SYNC
        // =========================================================

        private void SyncFromPanel()
        {
            ImagePanel? panel = _panel;
            ShowBackColor(panel?.BackColor);

            if (panel is null)
            {
                return;
            }

            _syncing = true;

            try
            {
                // Rows show the colours before shading; the panel holds the shaded palette.
                Color[] palette = panel.Colors.Palette;
                Color[] bases = panel.ShadeBaseColors;
                int[] amounts = panel.ShadeAmounts;

                for (int i = 0; i < ColorRows; i++)
                {
                    if (i < bases.Length && i < palette.Length)
                    {
                        ShowColor(i, bases[i]);
                        ConfigureShadeBar(i, bases[i], i < amounts.Length ? amounts[i] : 0);
                    }
                    else
                    {
                        _rowColors[i] = null;

                        if (_swatches[i] is { } emptySwatch)
                        {
                            emptySwatch.BackColor = Panel;
                            emptySwatch.ForeColor = Dim;
                            emptySwatch.Text = "–";
                        }
                        _hexLabels[i].Text = "unused";
                        _hexLabels[i].ForeColor = Dim;
                        _shadeBars[i].Enabled = false;
                        SetBar(_shadeBars[i], 0);
                        _shadeLabels[i].Text = FormatShade(0);
                    }
                }

                int mode = Math.Clamp((int)panel.Colors.Mode, 0, FillModes.Length - 1);

                for (int i = 0; i < _fillRadios.Length; i++)
                {
                    _fillRadios[i].Checked = i == mode;
                }
                SetBar(_brightness, panel.Colors.Brightness);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void ShowBackColor(Color? color)
        {
            if (color is not { } value)
            {
                _backSwatch.BackColor = Panel;
                _backSwatch.ForeColor = Dim;
                _backSwatch.Text = "\u2013";
                _backHex.Text = "Back Color";
                _backHex.ForeColor = Dim;
                return;
            }

            // Show the colour that was actually picked: snapping it to the nearest named
            // colour here made a custom pick look like the wrong swatch.
            _backSwatch.BackColor = value;
            _backSwatch.ForeColor = value.GetBrightness() > 0.55f ? Color.Black : Color.White;
            _backSwatch.Text = string.Empty;
            _backHex.Text = value.IsNamedColor
                ? $"Back Color: {value.Name}"
                : $"Back Color: #{value.R:X2}{value.G:X2}{value.B:X2}";
            _backHex.ForeColor = Fg;
        }

        private void ShowColor(int index, Color color)
        {
            _rowColors[index] = color;

            // Show the colour that was actually picked; snapping it to the nearest named
            // colour made a custom pick look like the wrong swatch.
            if (_swatches[index] is { } swatch)
            {
                swatch.BackColor = color;
                swatch.ForeColor = color.GetBrightness() > 0.55f ? Color.Black : Color.White;
                swatch.Text = string.Empty;
            }

            _hexLabels[index].Text = color.IsNamedColor
                ? color.Name
                : $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            _hexLabels[index].ForeColor = Fg;
        }

        private static void SetBar(TechTrackBar bar, int value) => bar.Value = value;

        /// <summary>
        /// The modal host for <see cref="ColorPicker"/>: a borderless window owned by the
        /// editor's form, so it stays in front and looks like part of the app. It is a real
        /// modal dialog, so OK, Cancel, Esc and Alt+F4 all close it.
        /// </summary>
        private sealed class PickerWindow : Form
        {
            public PickerWindow(Color initial, bool allowBackgroundTarget)
            {
                Text = "Pick a color";
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                AutoScaleMode = AutoScaleMode.None;
                KeyPreview = true;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;

                // TopMost is set by the caller: only the out-of-process designer needs it.
                BackColor = Edge;
                ForeColor = Fg;
                Font = new Font("Segoe UI", 9F);
                Padding = new Padding(1);

                Picker = new ColorPicker
                {
                    AllowBackgroundTarget = allowBackgroundTarget,
                    Dock = DockStyle.Fill,
                    SelectedColor = initial
                };

                Picker.ColorAccepted += (_, _) =>
                {
                    DialogResult = DialogResult.OK;
                    Close();
                };

                Picker.ColorCancelled += (_, _) =>
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                };

                // A borderless window has no caption bar, so the picker's own background is
                // the drag handle: follow the mouse delta in screen pixels.
                Picker.DragMoved += (_, delta) =>
                {
                    Location = new Point(Location.X + delta.X, Location.Y + delta.Y);
                };

                Controls.Add(Picker);
                ClientSize = new Size(Picker.Width + 2, Picker.Height + 2);
            }

            public ColorPicker Picker { get; }

            /// <summary>The colour the user picked (or the colour the window opened with).</summary>
            public Color SelectedColor => Picker.SelectedColor;

            /// <summary>True when the user asked for the picked colour to become the background too.</summary>
            public bool SetBackgroundToo => Picker.SetBackgroundToo;

            /// <summary>Raised as the colour changes, so the editor can preview it live.</summary>
            public event EventHandler? SelectedColorChanged
            {
                add => Picker.SelectedColorChanged += value;
                remove => Picker.SelectedColorChanged -= value;
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);

                if (e.KeyCode != Keys.Escape)
                {
                    return;
                }

                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
        }
    }
}
