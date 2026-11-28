using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// Excel-style colour picker control: a hue/saturation wheel, a brightness slider, the
    /// standard palette grid and live HEX/RGB/CMYK readouts. Drop it on a form and read
    /// <see cref="SelectedColor"/> when the user clicks OK; hide the OK/Cancel pair with
    /// <see cref="ShowButtons"/> if the host supplies its own. It is written for this project,
    /// so it adds no package reference and no extra licence.
    /// </summary>
    [DefaultEvent(nameof(SelectedColorChanged))]
    [DefaultProperty(nameof(SelectedColor))]
    [ToolboxItem(false)]
    public sealed class ColorPicker : UserControl
    {
        internal static readonly Color Back = Color.FromArgb(20, 26, 37);
        internal static readonly Color Surface = Color.FromArgb(30, 41, 59);
        internal static readonly Color Edge = Color.FromArgb(51, 65, 85);
        internal static readonly Color Fg = Color.FromArgb(226, 232, 240);
        internal static readonly Color Dim = Color.FromArgb(148, 163, 184);
        internal static readonly Color Accent = Color.FromArgb(0, 200, 255);

        private readonly ColorWheel _wheel = new();
        private readonly ValueBar _valueBar = new();
        private readonly PaletteGrid _palette = new();
        private readonly Panel _currentSwatch = new();
        private readonly Panel _newSwatch = new();
        private readonly TextBox _hex = new();
        private readonly Label _rgb = new();
        private readonly Label _cmyk = new();
        private readonly CheckBox _webSafe = new();
        private readonly CheckBox _printSafe = new();
        private readonly CheckBox _backgroundToo = new();
        private readonly Button _ok = new();
        private readonly Button _cancel = new();

        private Color _color = Color.White;
        private double _hue;
        private double _saturation = 1;
        private double _brightness = 1;
        private bool _syncing;
        private Point _dragStart;
        private bool _dragging;

        /// <summary>Parameterless constructor so the control can be dropped on a form in the designer.</summary>
        public ColorPicker()
        {
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Back;
            ForeColor = Fg;
            Font = new Font("Segoe UI", 9F);
            Size = new Size(340, 266);

            // The layout is code-built and absolute, so a host's serialized Size must not be able
            // to shrink or stretch it: pin the control to the size its layout was designed for.
            MinimumSize = Size;
            MaximumSize = Size;

            BuildLayout();
            SetColor(Color.White);
            EnableDrag(this);
        }

        /// <summary>Raised when the colour under the cursor changes, before OK is clicked.</summary>
        public event EventHandler? SelectedColorChanged;

        /// <summary>Raised when the user clicks OK.</summary>
        public event EventHandler? ColorAccepted;

        /// <summary>Raised when the user clicks Cancel.</summary>
        public event EventHandler? ColorCancelled;

        /// <summary>
        /// Raised while the user drags the picker's background, with the screen delta since the
        /// last move, so a borderless host can follow (there is no caption bar to grab).
        /// </summary>
        public event EventHandler<Point>? DragMoved;

        /// <summary>The colour currently selected in the picker.</summary>
        [Category("Color Picker")]
        [Description("The colour currently selected in the picker.")]
        [DefaultValue(typeof(Color), "White")]
        public Color SelectedColor
        {
            get => _color;
            set => SetColor(value);
        }

        /// <summary>Shows the "Also set background" switch, for hosts that edit a background too.</summary>
        [Category("Color Picker")]
        [Description("Shows the \"Also set background\" switch.")]
        [DefaultValue(false)]
        public bool AllowBackgroundTarget
        {
            get => _backgroundToo.Visible;
            set => _backgroundToo.Visible = value;
        }

        /// <summary>Whether the "Also set background" switch is ticked.</summary>
        [Category("Color Picker")]
        [Description("Whether \"Also set background\" is ticked.")]
        [DefaultValue(false)]
        public bool SetBackgroundToo
        {
            get => _backgroundToo.Checked;
            set => _backgroundToo.Checked = value;
        }

        /// <summary>Shows the built-in OK and Cancel buttons.</summary>
        [Category("Color Picker")]
        [Description("Shows the built-in OK and Cancel buttons.")]
        [DefaultValue(true)]
        public bool ShowButtons
        {
            get => _ok.Visible;
            set
            {
                _ok.Visible = value;
                _cancel.Visible = value;
            }
        }

        /// <summary>Escape cancels, even while a child control has the focus.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                ColorCancelled?.Invoke(this, EventArgs.Empty);
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BuildLayout()
        {
            _wheel.Location = new Point(10, 10);
            _wheel.Size = new Size(108, 108);
            _wheel.SelectionChanged += (_, _) =>
            {
                if (_syncing)
                {
                    return;
                }

                _hue = _wheel.Hue;
                _saturation = _wheel.Saturation;
                RefreshColor();
            };

            _valueBar.Location = new Point(124, 10);
            _valueBar.Size = new Size(14, 108);
            _valueBar.ValueChanged += (_, _) =>
            {
                if (_syncing)
                {
                    return;
                }

                _brightness = _valueBar.Value;
                RefreshColor();
            };

            _palette.Location = new Point(10, 148);
            _palette.Size = new Size(320, 62);
            _palette.ColorPicked += SetColor;

            ConfigureSwatch(_currentSwatch, new Point(144, 10));
            ConfigureSwatch(_newSwatch, new Point(240, 10));

            _hex.Location = new Point(172, 52);
            _hex.Size = new Size(144, 20);
            _hex.BackColor = Surface;
            _hex.ForeColor = Fg;
            _hex.BorderStyle = BorderStyle.FixedSingle;
            _hex.MaxLength = 7;
            _hex.KeyDown += Hex_KeyDown;
            _hex.Leave += (_, _) => CommitHex();

            ConfigureReadout(_rgb, new Point(144, 74), new Size(184, 38));
            ConfigureReadout(_cmyk, new Point(144, 114), new Size(184, 28));

            _webSafe.Text = "Web-safe";
            _webSafe.Font = new Font("Segoe UI", 7.5F);
            _webSafe.Location = new Point(10, 213);
            _webSafe.AutoSize = true;
            _webSafe.ForeColor = Dim;
            _webSafe.BackColor = Color.Transparent;
            _webSafe.CheckedChanged += (_, _) => RefreshColor();

            _printSafe.Text = "Print-safe (CMYK)";
            _printSafe.Font = new Font("Segoe UI", 7.5F);
            _printSafe.Location = new Point(74, 213);
            _printSafe.AutoSize = true;
            _printSafe.ForeColor = Dim;
            _printSafe.BackColor = Color.Transparent;
            _printSafe.CheckedChanged += (_, _) => RefreshColor();

            _backgroundToo.Text = "Also set background";
            _backgroundToo.Font = new Font("Segoe UI", 7.5F);
            _backgroundToo.Location = new Point(182, 213);
            _backgroundToo.AutoSize = true;
            _backgroundToo.ForeColor = Dim;
            _backgroundToo.BackColor = Color.Transparent;
            _backgroundToo.Visible = false;

            _ok.Text = "OK";
            _ok.Location = new Point(168, 234);
            _ok.Size = new Size(76, 26);

            // Anchored so the pair keeps its right/bottom margin even if the host lays the
            // control out at a different size than designed.
            _ok.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            StyleButton(_ok);
            _ok.Click += (_, _) => ColorAccepted?.Invoke(this, EventArgs.Empty);

            _cancel.Text = "Cancel";
            _cancel.Location = new Point(252, 234);
            _cancel.Size = new Size(76, 26);
            _cancel.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            StyleButton(_cancel);
            _cancel.Click += (_, _) => ColorCancelled?.Invoke(this, EventArgs.Empty);

            Controls.Add(_wheel);
            Controls.Add(_valueBar);
            Controls.Add(_palette);
            Controls.Add(_currentSwatch);
            Controls.Add(_newSwatch);
            Controls.Add(MakeCaption("Current", 144, 37, 88));
            Controls.Add(MakeCaption("New", 240, 37, 88));
            Controls.Add(MakeCaption("HEX", 144, 54, 26));
            Controls.Add(_hex);
            Controls.Add(_rgb);
            Controls.Add(_cmyk);
            Controls.Add(_webSafe);
            Controls.Add(_printSafe);
            Controls.Add(_backgroundToo);
            Controls.Add(_ok);
            Controls.Add(_cancel);
        }

        /// <summary>Applies the chosen colour, with the safety switches applied last.</summary>
        private void SetColor(Color color)
        {
            (double hue, double saturation, double value) = ColorMath.ToHsv(color);

            _syncing = true;

            try
            {
                // A grey has no hue of its own; keeping the previous one stops the wheel
                // marker from jumping to red every time a shade is picked.
                if (saturation > 0.0005 && value > 0.0005)
                {
                    _hue = hue;
                }

                _saturation = saturation;
                _brightness = value;

                _wheel.Hue = _hue;
                _wheel.Saturation = _saturation;
                _wheel.Brightness = _brightness;
                _valueBar.Hue = _hue;
                _valueBar.Saturation = _saturation;
                _valueBar.Value = _brightness;
            }
            finally
            {
                _syncing = false;
            }

            RefreshColor();

            if (_currentSwatch.BackColor != color)
            {
                _currentSwatch.BackColor = color;
            }
        }

        /// <summary>Rebuilds the preview and the live HEX/RGB/CMYK readouts.</summary>
        private void RefreshColor()
        {
            Color previous = _color;
            _color = ApplySafety(ColorMath.FromHsv(_hue, _saturation, _brightness));
            _newSwatch.BackColor = _color;

            _syncing = true;
            _hex.Text = $"#{_color.R:X2}{_color.G:X2}{_color.B:X2}";
            _syncing = false;

            _rgb.Text = $"R  {_color.R}\r\nG  {_color.G}\r\nB  {_color.B}";

            (double c, double m, double y, double k) = ColorMath.ToCmyk(_color);
            _cmyk.Text =
                $"C  {Math.Round(c * 100)}%   M  {Math.Round(m * 100)}%\r\n" +
                $"Y  {Math.Round(y * 100)}%   K  {Math.Round(k * 100)}%";

            if (previous != _color)
            {
                SelectedColorChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private Color ApplySafety(Color color)
        {
            if (_webSafe.Checked)
            {
                color = ColorMath.SnapWebSafe(color);
            }

            if (_printSafe.Checked)
            {
                color = ColorMath.SnapPrintSafe(color);
            }

            return color;
        }

        private void CommitHex()
        {
            string text = _hex.Text.Trim();

            if (text.StartsWith('#'))
            {
                text = text[1..];
            }

            if (text.Length == 6 &&
                int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
            {
                SetColor(Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF));
                return;
            }

            RefreshColor();
        }

        private void Hex_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            CommitHex();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void ConfigureSwatch(Panel swatch, Point location)
        {
            swatch.Location = location;
            swatch.Size = new Size(88, 26);
            swatch.BackColor = Surface;
            swatch.Paint += (_, e) =>
            {
                using var pen = new Pen(Edge);
                e.Graphics.DrawRectangle(pen, 0, 0, swatch.Width - 1, swatch.Height - 1);
            };

            EnableDrag(swatch);
        }

        private void ConfigureReadout(Label label, Point location, Size size)
        {
            label.Location = location;
            label.Size = size;
            label.ForeColor = Fg;
            label.Font = new Font("Segoe UI", 7.5F);
            label.AutoSize = false;

            EnableDrag(label);
        }

        private Label MakeCaption(string text, int x, int y, int width)
        {
            var caption = new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 12),
                ForeColor = Dim,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };

            EnableDrag(caption);
            return caption;
        }

        /// <summary>
        /// Turns a non-interactive surface into a window-drag handle: the wheel, the sliders,
        /// the palette and the buttons keep their own mouse work, everything else moves the host.
        /// </summary>
        private void EnableDrag(Control surface)
        {
            surface.Cursor = Cursors.SizeAll;

            surface.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left)
                {
                    return;
                }

                _dragging = true;
                _dragStart = Cursor.Position;
                surface.Capture = true;
            };

            surface.MouseMove += (_, _) =>
            {
                if (!_dragging)
                {
                    return;
                }

                Point position = Cursor.Position;
                int dx = position.X - _dragStart.X;
                int dy = position.Y - _dragStart.Y;

                if (dx == 0 && dy == 0)
                {
                    return;
                }

                _dragStart = position;
                DragMoved?.Invoke(this, new Point(dx, dy));
            };

            surface.MouseUp += (_, _) =>
            {
                _dragging = false;
                surface.Capture = false;
            };
        }

        private static void StyleButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Surface;
            button.ForeColor = Fg;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Edge;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
        }
    }

    /// <summary>
    /// The hue/saturation wheel. Hue runs clockwise from the top, saturation grows from the
    /// centre; the wheel is redrawn at the current brightness and cached per size.
    /// </summary>
    internal sealed class ColorWheel : Control
    {
        private Bitmap? _bitmap;
        private Size _bitmapSize;
        private double _bitmapBrightness = -1;
        private double _hue;
        private double _saturation = 1;
        private double _brightness = 1;
        private bool _dragging;

        public ColorWheel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);

            BackColor = ColorPicker.Back;
            Cursor = Cursors.Cross;
        }

        public event EventHandler? SelectionChanged;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Hue
        {
            get => _hue;
            set
            {
                double hue = value % 360;

                if (hue < 0)
                {
                    hue += 360;
                }

                if (Math.Abs(hue - _hue) < 0.0001)
                {
                    return;
                }

                _hue = hue;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Saturation
        {
            get => _saturation;
            set
            {
                double saturation = Math.Clamp(value, 0, 1);

                if (Math.Abs(saturation - _saturation) < 0.0001)
                {
                    return;
                }

                _saturation = saturation;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Brightness
        {
            get => _brightness;
            set
            {
                double brightness = Math.Clamp(value, 0, 1);

                if (Math.Abs(brightness - _brightness) < 0.0001)
                {
                    return;
                }

                _brightness = brightness;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.DrawImageUnscaled(EnsureBitmap(), 0, 0);

            double radius = Math.Max(1, (Math.Min(Width, Height) / 2.0) - 1);
            double angle = _hue * Math.PI / 180;
            float x = (float)(((Width - 1) / 2.0) + (Math.Sin(angle) * _saturation * radius));
            float y = (float)(((Height - 1) / 2.0) - (Math.Cos(angle) * _saturation * radius));

            using (var outer = new Pen(Color.FromArgb(210, 0, 0, 0), 3f))
            {
                graphics.DrawEllipse(outer, x - 6, y - 6, 12, 12);
            }

            using var inner = new Pen(Color.White, 1.6f);
            graphics.DrawEllipse(inner, x - 6, y - 6, 12, 12);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _dragging = true;
            Capture = true;
            PickAt(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragging)
            {
                PickAt(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bitmap?.Dispose();
            }

            base.Dispose(disposing);
        }

        private void PickAt(Point point)
        {
            double centerX = (Width - 1) / 2.0;
            double centerY = (Height - 1) / 2.0;
            double radius = Math.Max(1, Math.Min(centerX, centerY));
            double dx = point.X - centerX;
            double dy = point.Y - centerY;
            double distance = Math.Sqrt((dx * dx) + (dy * dy));

            _hue = ((Math.Atan2(dx, -dy) * 180 / Math.PI) + 360) % 360;
            _saturation = Math.Clamp(distance / radius, 0, 1);

            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        private Bitmap EnsureBitmap()
        {
            Size size = new(Math.Max(2, Width), Math.Max(2, Height));

            if (_bitmap is not null &&
                _bitmapSize == size &&
                Math.Abs(_bitmapBrightness - _brightness) < 0.001)
            {
                return _bitmap;
            }

            _bitmap?.Dispose();
            _bitmap = BuildWheel(size);
            _bitmapSize = size;
            _bitmapBrightness = _brightness;

            return _bitmap;
        }

        private Bitmap BuildWheel(Size size)
        {
            var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, size.Width, size.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            int[] pixels = new int[size.Width * size.Height];
            double centerX = (size.Width - 1) / 2.0;
            double centerY = (size.Height - 1) / 2.0;
            double radius = Math.Max(1, Math.Min(centerX, centerY));

            for (int y = 0; y < size.Height; y++)
            {
                double dy = y - centerY;

                for (int x = 0; x < size.Width; x++)
                {
                    double dx = x - centerX;
                    double distance = Math.Sqrt((dx * dx) + (dy * dy));

                    if (distance > radius + 1)
                    {
                        continue;
                    }

                    double hue = ((Math.Atan2(dx, -dy) * 180 / Math.PI) + 360) % 360;
                    double saturation = Math.Clamp(distance / radius, 0, 1);
                    double coverage = Math.Clamp(radius - distance + 0.5, 0, 1);

                    Color color = ColorMath.FromHsv(hue, saturation, _brightness);
                    int alpha = (int)Math.Round(coverage * 255);

                    pixels[(y * size.Width) + x] =
                        (alpha << 24) | (color.R << 16) | (color.G << 8) | color.B;
                }
            }

            Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            bitmap.UnlockBits(data);

            return bitmap;
        }
    }

    /// <summary>Vertical brightness (HSV value) slider: black at the bottom, the hue at the top.</summary>
    internal sealed class ValueBar : Control
    {
        private double _value = 1;
        private double _hue;
        private double _saturation = 1;
        private bool _dragging;

        public ValueBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);

            BackColor = ColorPicker.Back;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public event EventHandler? ValueChanged;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Hue
        {
            get => _hue;
            set
            {
                if (Math.Abs(_hue - value) < 0.001)
                {
                    return;
                }

                _hue = value;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Saturation
        {
            get => _saturation;
            set
            {
                double saturation = Math.Clamp(value, 0, 1);

                if (Math.Abs(_saturation - saturation) < 0.001)
                {
                    return;
                }

                _saturation = saturation;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double Value
        {
            get => _value;
            set
            {
                double clamped = Math.Clamp(value, 0, 1);

                if (Math.Abs(clamped - _value) < 0.0001)
                {
                    return;
                }

                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bar = BarBounds();
            Color top = ColorMath.FromHsv(_hue, _saturation, 1);

            using (GraphicsPath path = Rounded(bar, 5))
            {
                using var brush = new LinearGradientBrush(
                    new Rectangle(bar.X, bar.Y, Math.Max(2, bar.Width), Math.Max(2, bar.Height)),
                    Color.Black,
                    top,
                    LinearGradientMode.Vertical);

                graphics.FillPath(brush, path);

                using var edge = new Pen(ColorPicker.Edge);
                graphics.DrawPath(edge, path);
            }

            int y = Math.Clamp(
                bar.Bottom - (int)Math.Round(bar.Height * _value),
                bar.Top,
                bar.Bottom - 1);

            using (var handle = new SolidBrush(Color.FromArgb(236, 244, 255)))
            {
                graphics.FillRectangle(handle, bar.X - 3, y - 2, bar.Width + 6, 4);
            }

            using var rim = new Pen(ColorPicker.Back);
            graphics.DrawRectangle(rim, bar.X - 3, y - 2, bar.Width + 5, 3);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();
            _dragging = true;
            Capture = true;
            SetFromPoint(e.Y);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragging)
            {
                SetFromPoint(e.Y);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            switch (e.KeyCode)
            {
                case Keys.Up:
                    Value += 0.01;
                    break;

                case Keys.Down:
                    Value -= 0.01;
                    break;

                case Keys.Home:
                    Value = 1;
                    break;

                case Keys.End:
                    Value = 0;
                    break;

                default:
                    return;
            }

            e.Handled = true;
        }

        private Rectangle BarBounds()
        {
            int width = Math.Max(4, Width - 14);
            int height = Math.Max(4, Height - 14);
            return new Rectangle(7, 7, width, height);
        }

        private void SetFromPoint(int y)
        {
            Rectangle bar = BarBounds();
            Value = Math.Clamp((bar.Bottom - y) / (double)bar.Height, 0, 1);
        }

        private static GraphicsPath Rounded(Rectangle bounds, float radius)
        {
            var path = new GraphicsPath();
            float diameter = radius * 2f;

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            return path;
        }
    }

    /// <summary>The standard palette: ten base colours with their tints and shades.</summary>
    internal sealed class PaletteGrid : Control
    {
        private const int Columns = 10;
        private const int Rows = 5;
        private const int Gap = 3;

        private readonly Color[] _colors;

        public PaletteGrid()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);

            BackColor = ColorPicker.Back;
            Cursor = Cursors.Hand;
            _colors = BuildPalette();
        }

        public event Action<Color>? ColorPicked;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            Metrics(out int cellWidth, out int cellHeight);

            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int index = (row * Columns) + column;

                    if (index >= _colors.Length)
                    {
                        return;
                    }

                    var cell = new Rectangle(
                        column * (cellWidth + Gap),
                        row * (cellHeight + Gap),
                        cellWidth,
                        cellHeight);

                    using (var fill = new SolidBrush(_colors[index]))
                    {
                        graphics.FillRectangle(fill, cell);
                    }

                    using var edge = new Pen(ColorPicker.Edge);
                    graphics.DrawRectangle(edge, cell.X, cell.Y, cell.Width - 1, cell.Height - 1);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            int index = IndexAt(e.Location);

            if (index >= 0)
            {
                ColorPicked?.Invoke(_colors[index]);
            }
        }

        private void Metrics(out int cellWidth, out int cellHeight)
        {
            cellWidth = Math.Max(2, (Width - ((Columns - 1) * Gap)) / Columns);
            cellHeight = Math.Max(2, (Height - ((Rows - 1) * Gap)) / Rows);
        }

        private int IndexAt(Point point)
        {
            Metrics(out int cellWidth, out int cellHeight);

            int stride = cellWidth + Gap;
            int column = point.X / stride;
            int row = point.Y / (cellHeight + Gap);

            if (column < 0 || column >= Columns || row < 0 || row >= Rows)
            {
                return -1;
            }

            // Ignore clicks that land in a gap rather than on a swatch.
            if ((point.X % stride) >= cellWidth || (point.Y % (cellHeight + Gap)) >= cellHeight)
            {
                return -1;
            }

            int index = (row * Columns) + column;
            return index < _colors.Length ? index : -1;
        }

        private static Color[] BuildPalette()
        {
            Color[] bases =
            {
                Color.FromArgb(192, 0, 0),
                Color.FromArgb(255, 0, 0),
                Color.FromArgb(255, 192, 0),
                Color.FromArgb(255, 255, 0),
                Color.FromArgb(146, 208, 80),
                Color.FromArgb(0, 176, 80),
                Color.FromArgb(0, 176, 240),
                Color.FromArgb(0, 112, 192),
                Color.FromArgb(0, 32, 96),
                Color.FromArgb(112, 48, 160)
            };

            var colors = new Color[bases.Length * Rows];
            int at = 0;

            foreach (Color color in bases)
            {
                colors[at++] = color;
            }

            for (int step = 1; step <= 3; step++)
            {
                foreach (Color color in bases)
                {
                    colors[at++] = Blend(color, Color.White, step * 0.25);
                }
            }

            foreach (Color color in bases)
            {
                colors[at++] = Blend(color, Color.Black, 0.35);
            }

            return colors;
        }

        private static Color Blend(Color from, Color to, double amount) => Color.FromArgb(
            255,
            (int)Math.Round(from.R + ((to.R - from.R) * amount)),
            (int)Math.Round(from.G + ((to.G - from.G) * amount)),
            (int)Math.Round(from.B + ((to.B - from.B) * amount)));
    }

    /// <summary>HSV/RGB/CMYK conversion and the web-safe and print-safe snapping rules.</summary>
    internal static class ColorMath
    {
        public static Color FromHsv(double hue, double saturation, double value)
        {
            hue = NormalizeHue(hue);
            saturation = Math.Clamp(saturation, 0, 1);
            value = Math.Clamp(value, 0, 1);

            double chroma = value * saturation;
            double h = hue / 60.0;
            double x = chroma * (1 - Math.Abs((h % 2) - 1));

            (double r, double g, double b) = h switch
            {
                < 1 => (chroma, x, 0d),
                < 2 => (x, chroma, 0d),
                < 3 => (0d, chroma, x),
                < 4 => (0d, x, chroma),
                < 5 => (x, 0d, chroma),
                _ => (chroma, 0d, x)
            };

            double m = value - chroma;

            return Color.FromArgb(255, ToByte(r + m), ToByte(g + m), ToByte(b + m));
        }

        public static (double Hue, double Saturation, double Value) ToHsv(Color color)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;

            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;
            double hue = 0;

            if (delta > 0.000001)
            {
                if (Math.Abs(max - r) < 0.000001)
                {
                    hue = 60 * (((g - b) / delta) % 6);
                }
                else if (Math.Abs(max - g) < 0.000001)
                {
                    hue = 60 * (((b - r) / delta) + 2);
                }
                else
                {
                    hue = 60 * (((r - g) / delta) + 4);
                }
            }

            double saturation = max <= 0.000001 ? 0 : delta / max;
            return (NormalizeHue(hue), Math.Clamp(saturation, 0, 1), max);
        }

        public static (double C, double M, double Y, double K) ToCmyk(Color color)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;

            double k = 1 - Math.Max(r, Math.Max(g, b));

            if (k >= 0.999999)
            {
                return (0, 0, 0, 1);
            }

            double c = (1 - r - k) / (1 - k);
            double m = (1 - g - k) / (1 - k);
            double y = (1 - b - k) / (1 - k);

            return (c, m, y, k);
        }

        public static Color SnapWebSafe(Color color) => Color.FromArgb(
            255,
            SnapChannel(color.R),
            SnapChannel(color.G),
            SnapChannel(color.B));

        public static Color SnapPrintSafe(Color color)
        {
            (double c, double m, double y, double k) = ToCmyk(color);

            c = Math.Round(c / 0.05) * 0.05;
            m = Math.Round(m / 0.05) * 0.05;
            y = Math.Round(y / 0.05) * 0.05;
            k = Math.Round(k / 0.05) * 0.05;

            return Color.FromArgb(
                255,
                ToByte((1 - c) * (1 - k)),
                ToByte((1 - m) * (1 - k)),
                ToByte((1 - y) * (1 - k)));
        }

        private static int SnapChannel(int value) => (int)Math.Round(value / 51.0) * 51;

        private static double NormalizeHue(double hue)
        {
            hue %= 360;
            return hue < 0 ? hue + 360 : hue;
        }

        private static int ToByte(double channel) =>
            (int)Math.Round(Math.Clamp(channel, 0, 1) * 255);
    }
}
