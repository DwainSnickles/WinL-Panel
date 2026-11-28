using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// A single-surface, L-shaped WinForms control with editable geometry and labeled draggable
    /// design handles. One source image is clipped to the whole L rather than split into two arms,
    /// so it runs unbroken through the intersection and stops at every rounded corner.
    /// </summary>
    /// 
    [Designer(typeof(ImagePanelDesigner))]
    [DefaultEvent(nameof(GeometryChanged))]
    [DefaultProperty(nameof(TopHeight))]
    public partial class ImagePanel : UserControl
    {
        private const int HandleSize = 9;
        private const int HitSize = 13;
        private const int MinimumPanel = 32;
        private const int MaximumRadius = 160;
        private const float Diagonal = 0.7071F;

        internal static readonly Font LabelFont = new("Segoe UI", 6.75F, FontStyle.Bold);

        private int _topHeight = 110;
        private int _sideWidth = 150;
        private int _topRightRadius = 18;
        private int _topSectionBottomRightRadius = 18;
        private int _insideRadius = 18;
        private int _bottomRightRadius = 18;
        private DragHandle _activeHandle;
        private Point _lastMouse;

        // Picture panning: a press inside the L that misses every handle drags the image
        // instead of resizing the shape. The origin is kept so the pan never drifts.
        private bool _panningImage;
        private Point _panDragStart;
        private int _panDragOriginX;
        private int _panDragOriginY;
        private Image? _sourceImage;
        private readonly ColorFill _colors = ColorFill.CreateDefault();
        private readonly Stack<PanelState> _undoStack = new();
        private bool _historyArmed;
        private readonly Stack<PanelState> _redoStack = new();
        private bool _editorEditPending;
        private System.Windows.Forms.Timer? _editGestureTimer;
        private LBackgroundStyle _backgroundStyle = LBackgroundStyle.None;

        private Region? _hitRegion;

        /// <summary>The control whose background colour fills the notch, kept for its change event.</summary>
        private Control? _backgroundHost;

        /// <summary>The surface colour used when BackColor is transparent.</summary>
        private static readonly Color DefaultSurfaceColor = Color.FromArgb(35, 48, 68);

        /// <summary>
        /// .NET's out-of-process WinForms designer runs the control inside
        /// DesignToolsServer.exe, where <see cref="Control.DesignMode"/> is known to be false.
        /// </summary>
        private static readonly bool RunningInDesignToolsServer =
            System.Diagnostics.Process.GetCurrentProcess().ProcessName
                .Equals("DesignToolsServer", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// True while the control is on a WinForms design surface - either its own design
        /// view, or a form it has been dropped on. Visual Studio's out-of-process designer
        /// does not always report <see cref="Control.DesignMode"/> on the instance being
        /// edited, so the site and ambient license mode are checked as well.
        /// </summary>
        /// <summary>Design-time only surface flag, exposed for the editors' runtime-only features.</summary>
        internal bool IsDesignSurface => DesignSurface;

        private bool DesignSurface
        {
            get
            {
                if (DesignMode ||
                    RunningInDesignToolsServer ||
                    LicenseManager.UsageMode == LicenseUsageMode.Designtime ||
                    Site?.GetService(typeof(System.ComponentModel.Design.IDesignerHost)) is not null ||
                    Site is not null)
                {
                    return true;
                }

                for (Control? host = this; host is not null; host = host.Parent)
                {
                    if (host.Site is { DesignMode: true })
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>The draggable points, in the order the legend letters name them (C1 is InsideRadius).</summary>
        internal enum DragHandle
        {
            None, OverallWidth, TopHeight, Intersection, SideWidth,
            OverallHeight, TopRightRadius, TopSectionBottomRightRadius, InsideRadius, BottomRightRadius
        }

        /// <summary>What fills the L-shaped surface behind the outline.</summary>

        public enum LBackgroundStyle

        {

            None,

            Colors,

            Image

        }

        public ImagePanel()
        {
            InitializeComponent();

            // The master editor owns the whole editing surface; it finds the two child editors
            // through its own designer file and wires their target to this panel here.
            editorMaster.AttachTo(this);

            // The colour side owns the palette, so the panel only reacts when it changes.
            _colors.Changed += (_, _) =>
            {
                Invalidate();
                RefreshDesignSurface();
            };

            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.FromArgb(35, 48, 68);
            ForeColor = Color.White;
            Size = new Size(640, 360);
            MinimumSize = new Size(180, 140);
            Cursor = Cursors.Default;

            PlaceStyleRow();
            RefreshDesignSurface();
            editorMaster.ApplyStyleEditors();
            editorMaster.LayoutEditors();

            // The minimum width is measured from the header's controls, so it has to be
            // re-measured when one is added, removed or resized.
            editorMaster.HeaderContentChanged += (_, _) => EnsureDesignMinimumWidth();
        }

        /// <summary>
        /// The colour side of the surface. It is owned here only so the L can be painted from
        /// it; the palette, the fill mode and the colour brightness belong to the Colors panel,
        /// which is the only thing that edits them.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ColorFill Colors => _colors;

        /// <summary>
        /// Brightness of the surface colours and the palette, -100 to 100. Like
        /// <see cref="ImageBrightness"/> for the picture, this is a real setting: it is
        /// serialized by the designer and applied by the running application.
        /// </summary>
        [Category("ImagePanel")]
        [Description("Brightness applied to the surface colours and the palette.")]
        [DefaultValue(0)]
        public int ColorBrightness
        {
            get => _colors.Brightness;
            set => _colors.Brightness = value;
        }

        /// <summary>
        /// How the surface colours are filled - none, mixed, or a gradient direction. Like
        /// <see cref="ColorBrightness"/> it is a real setting: the designer writes it into
        /// InitializeComponent and the running application paints it.
        /// </summary>
        [Category("ImagePanel")]
        [Description("How the surface colours are filled: none, mixed, or a gradient direction.")]
        [DefaultValue(ColorFill.FillMode.None)]
        public ColorFill.FillMode ColorFillMode
        {
            get => _colors.Mode;
            set => _colors.Mode = value;
        }

        /// <summary>
        /// The surface colour palette as semicolon-separated eight-digit hex values
        /// (AARRGGBB), in slot order. Serialized so a gradient chosen while designing is
        /// the gradient the running application paints.
        /// </summary>
        [Category("ImagePanel")]
        [Description("The surface colour palette, one AARRGGBB hex value per colour.")]
        public string ColorPalette
        {
            get => EncodePalette(_colors.Palette);
            set
            {
                Color[]? colors = DecodePalette(value);

                if (colors is null)
                {
                    return;
                }

                // A palette set from outside is a fresh set of colours, so it carries no shades.
                _designShadeBase = null;
                _designShades = Array.Empty<int>();
                _serializedPalette = colors;
                ApplySerializedPalette();
            }
        }

        /// <summary>
        /// The blend weight of each palette colour, semicolon-separated. Temporary until the
        /// per-colour shade sliders replace blend weights; kept serialized so existing fills
        /// round-trip unchanged.
        /// </summary>
        [Category("ImagePanel")]
        [Description("The blend weight of each palette colour.")]
        public string ColorWeights
        {
            get => EncodeWeights(_colors.Weights);
            set
            {
                int[]? weights = DecodeWeights(value);

                if (weights is null)
                {
                    return;
                }

                _serializedWeights = weights;
                ApplySerializedPalette();
            }
        }

        // Palette replay is order-independent: whichever of ColorPalette/ColorWeights the
        // serializer writes first stores its half here, and the second applies both. Values
        // not yet replayed fall back to whatever the palette currently holds (the defaults
        // on a fresh control).
        private Color[]? _serializedPalette;
        private int[]? _serializedWeights;

        // The colours before shading, and the shade each one carries, as the colours editor
        // keeps them. The painted palette holds the shaded colours, so what the designer shows
        // and serializes is still the single source of truth; this is only the editing view.
        private Color[]? _designShadeBase;
        private int[] _designShades = Array.Empty<int>();
        private Color[] _designShadePainted = Array.Empty<Color>();

        private void ApplySerializedPalette()
        {
            if (_serializedPalette is null && _serializedWeights is null)
            {
                return;
            }

            _colors.SetPalette(
                _serializedPalette ?? _colors.Palette,
                _serializedWeights ?? _colors.Weights);
        }

        private static string EncodePalette(IReadOnlyList<Color> colors)
        {
            var parts = new string[colors.Count];

            for (int i = 0; i < colors.Count; i++)
            {
                parts[i] = colors[i].ToArgb().ToString("X8");
            }

            return string.Join(';', parts);
        }

        private static string EncodeWeights(IReadOnlyList<int> weights)
        {
            var parts = new string[weights.Count];

            for (int i = 0; i < weights.Count; i++)
            {
                parts[i] = weights[i].ToString();
            }

            return string.Join(';', parts);
        }

        private static Color[]? DecodePalette(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string[] parts = text.Split(';');
            var colors = new Color[parts.Length];

            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.HexNumber, null, out int argb))
                {
                    return null;
                }

                colors[i] = Color.FromArgb(argb);
            }

            return colors;
        }

        private static int[]? DecodeWeights(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string[] parts = text.Split(';');
            var weights = new int[parts.Length];

            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i].Trim(), out int weight))
                {
                    return null;
                }

                weights[i] = weight;
            }

            return weights;
        }

        private static readonly ColorFill s_defaultFill = ColorFill.CreateDefault();

        private static readonly string s_defaultPaletteText = EncodePalette(s_defaultFill.Palette);

        private static readonly string s_defaultWeightsText = EncodeWeights(s_defaultFill.Weights);

        private bool ShouldSerializeColorPalette() => ColorPalette != s_defaultPaletteText;

        private bool ShouldSerializeColorWeights() => ColorWeights != s_defaultWeightsText;

        /// <summary>
        /// True while the palette still holds the shaded colours this state produced. A palette
        /// written from anywhere else becomes the new unshaded origin, so stale shades can
        /// never be laid over colours they were not made from.
        /// </summary>
        private bool ShadeStateIsCurrent()
        {
            Color[] palette = _colors.Palette;

            if (_designShadeBase is null ||
                _designShadeBase.Length != palette.Length ||
                _designShadePainted.Length != palette.Length)
            {
                return false;
            }

            for (int i = 0; i < palette.Length; i++)
            {
                if (_designShadePainted[i].ToArgb() != palette[i].ToArgb())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The palette colours before shading, as the colours editor keeps them.</summary>
        internal Color[] ShadeBaseColors => ShadeStateIsCurrent() ? _designShadeBase! : _colors.Palette;

        /// <summary>The per-colour shade amounts, or an empty array when no shades are set.</summary>
        internal int[] ShadeAmounts => ShadeStateIsCurrent() ? _designShades : Array.Empty<int>();

        /// <summary>
        /// Remembers the colours before shading, the shade each one carries, and the shaded
        /// palette they produced. The colours editor writes that shaded palette alongside this,
        /// so reopening it shows the original colours again while the designer keeps painting
        /// (and saving) the shaded ones.
        /// </summary>
        internal void SetDesignShades(Color[] baseColors, int[] amounts, Color[] shaded)
        {
            _designShadeBase = baseColors.Length == 0 ? null : (Color[])baseColors.Clone();
            _designShades = (int[])amounts.Clone();
            _designShadePainted = (Color[])shaded.Clone();
        }

        /// <summary>Raised after any geometry change, whether it came from a drag or the designer.</summary>
        public event EventHandler? GeometryChanged;

        /// <summary>
        /// Raised when something the design-time shape reference draws changes (background
        /// style, source image, brightness preview), so designer adorners can repaint.
        /// </summary>
        internal event EventHandler? DesignAppearanceChanged;

        /// <summary>
        /// Raised after undo/redo restores a snapshot, so the editors can push the restored
        /// values back into their sliders and labels.
        /// </summary>
        internal event EventHandler? EditorStateChanged;

        /// <summary>Raised when the displayed source image is loaded, replaced, or cleared.</summary>
        public event EventHandler? ImageChanged;

        /// <summary>
        /// Gets the image currently displayed by the control. Set this property to replace the
        /// image. The control keeps its own copy, so the caller's image can be disposed.
        /// </summary>
        [Category("ImagePanel")]
        [Description("The single source image displayed across the complete L-shaped surface.")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]

        // Without DefaultValue the designer writes "SourceImage = null" into every form it
        // serializes, which clears the picture the form is supposed to start with.
        [DefaultValue(null)]
        public Image? SourceImage
        {
            get => _sourceImage;
            set
            {
                Image? replacement = value is null ? null : new Bitmap(value);
                Image? oldImage = _sourceImage;

                _sourceImage = replacement;
                oldImage?.Dispose();
                InvalidateDisplayCache();

                Invalidate();
                ImageChanged?.Invoke(this, EventArgs.Empty);
                DesignAppearanceChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private string? _sourceImagePath;

        /// <summary>
        /// Where the surface picture came from. It is a plain string so the designer writes it
        /// into the form's InitializeComponent - that is what makes a browsed picture come back
        /// when the form runs, instead of living only in the design-time instance.
        /// </summary>
        [Category("ImagePanel")]
        [Description("Path of the surface picture; the form reloads it when it runs.")]
        [DefaultValue(null)]
        public string? SourceImagePath
        {
            get => _sourceImagePath;
            set
            {
                string? path = string.IsNullOrWhiteSpace(value) ? null : value;

                if (path == _sourceImagePath)
                {
                    return;
                }

                _sourceImagePath = path;
                SaveDesignImagePath();

                if (path is null || !File.Exists(path))
                {
                    return;
                }

                using Image loaded = Image.FromFile(path);

                SourceImage = loaded;
            }
        }

        /// <summary>
        /// The panel's design-state picture store: the path the app's own designer chose. It is a
        /// plain text file beside the colour picker's position, so a panel reopens with the picture
        /// it was left with even though no InitializeComponent is regenerated.
        /// </summary>
        private string DesignImageFile
        {
            get
            {
                string name = string.IsNullOrWhiteSpace(Name) ? "panel" : Name;

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "WinL Test",
                    $"image-{name}.txt");
            }
        }

        /// <summary>Remembers, or forgets, the picture chosen for the next run.</summary>
        private void SaveDesignImagePath()
        {
            try
            {
                string file = DesignImageFile;

                if (_sourceImagePath is { Length: > 0 } path)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllText(file, path);
                }
                else if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // Remembering the picture is a convenience; an unreadable folder is not fatal.
            }
        }

        /// <summary>Puts back the stored picture when the panel starts without one.</summary>
        private void RestoreDesignImage()
        {
            // The remembered picture only belongs to the Image style. None and Colors are
            // explicit choices, so a stale file must never pull a picture back over them.
            if (_backgroundStyle != LBackgroundStyle.Image ||
                _sourceImagePath is { Length: > 0 } || _sourceImage is not null)
            {
                return;
            }

            try
            {
                string file = DesignImageFile;

                if (!File.Exists(file))
                {
                    return;
                }

                string path = File.ReadAllText(file).Trim();

                if (path.Length > 0 && File.Exists(path))
                {
                    SourceImagePath = path;
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // A missing or unreadable state file just means "no remembered picture".
            }
        }

        /// <summary>Restores the picture a snapshot was taken with, without touching the fill.</summary>
        private void RestoreImage(string? path)
        {
            if (string.Equals(path, _sourceImagePath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _sourceImagePath = path;

            if (path is null || !File.Exists(path))
            {
                SourceImage = null;
                SaveDesignImagePath();
                return;
            }

            try
            {
                using Image loaded = Image.FromFile(path);

                SourceImage = loaded;
            }
            catch (Exception)
            {
                SourceImage = null;
            }

            // Undo and redo move the design state, so the store follows them.
            SaveDesignImagePath();
        }

        /// <summary>Height of the top horizontal panel ? handle D.</summary>
        [Category("ImagePanel")]
        [Description("Height of the top horizontal panel.")]
        [DefaultValue(110)]
        public int TopHeight
        {
            get => _topHeight;
            set
            {
                int clamped = Math.Clamp(value, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));

                if (clamped == _topHeight)
                {
                    return;
                }

                RecordUndo();
                _topHeight = clamped;
                OnGeometryChanged();
            }
        }

        /// <summary>Width of the vertical side panel ? handle F.</summary>
        [Category("ImagePanel")]
        [Description("Width of the vertical side panel.")]
        [DefaultValue(150)]
        public int SideWidth
        {
            get => _sideWidth;
            set
            {
                int clamped = Math.Clamp(value, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));

                if (clamped == _sideWidth)
                {
                    return;
                }

                RecordUndo();
                _sideWidth = clamped;
                OnGeometryChanged();
            }
        }

        /// <summary>Upper-right outside corner radius ? handle A.</summary>
        [Category("ImagePanel")]
        [Description("Upper-right outside corner radius.")]
        [DefaultValue(18)]
        public int TopRightRadius
        {
            get => _topRightRadius;
            set => SetRadius(ref _topRightRadius, value);
        }

        /// <summary>Lower-right corner radius of the top horizontal panel ? handle C.</summary>
        [Category("ImagePanel")]
        [Description("Lower-right corner radius of the top horizontal panel.")]
        [DefaultValue(18)]
        public int TopSectionBottomRightRadius
        {
            get => _topSectionBottomRightRadius;
            set => SetRadius(ref _topSectionBottomRightRadius, value);
        }

        /// <summary>Inside intersection corner radius ? handle C1.</summary>
        [Category("ImagePanel")]
        [Description("Inside intersection corner radius.")]
        [DefaultValue(18)]
        public int InsideRadius
        {
            get => _insideRadius;
            set => SetRadius(ref _insideRadius, value);
        }

        /// <summary>Lower-right corner radius of the vertical section ? handle G.</summary>
        [Category("ImagePanel")]
        [Description("Lower-right corner radius of the vertical section.")]
        [DefaultValue(18)]
        public int BottomRightRadius
        {
            get => _bottomRightRadius;
            set => SetRadius(ref _bottomRightRadius, value);
        }

        /// <summary>What fills the L-shaped surface: nothing, a gradient, or the source image.</summary>

        [Category("ImagePanel")]

        [Description("What fills the L-shaped surface.")]

        [DefaultValue(LBackgroundStyle.None)]

        public LBackgroundStyle BackgroundStyle

        {

            get => _backgroundStyle;

            set

            {

                if (_backgroundStyle == value)

                {

                    return;

                }



                                _backgroundStyle = value;

                // None means no picture at all: drop the image and its remembered path so a
                // stale file can't bring it back on the next load. Undo still has the snapshot.
                if (value == LBackgroundStyle.None)
                {
                    ClearImage();
                }

                // Only the Image style paints the filtered copy, so free it when the surface
                // stops showing the picture instead of leaving a full-size bitmap in memory.
                if (value != LBackgroundStyle.Image)
                {
                    InvalidateDisplayCache();
                }

                editorMaster.SyncRadios();
                editorMaster.ApplyStyleEditors();
                Invalidate();
                DesignAppearanceChanged?.Invoke(this, EventArgs.Empty);

            }

        }

        /// <summary>
        /// The BackColor to paint with on the design surface. At runtime this is always the
        /// real BackColor; in the designer the slider's preview value lightens it toward white.
        /// </summary>
        internal Color PaintBackColor()
        {
            // A transparent BackColor would make the L vanish completely (the shape is
            // filled with it), so fall back to the control's own surface colour.
            Color surface = BackColor.A < 255 ? DefaultSurfaceColor : BackColor;

            return _colors.ApplyBrightness(surface);
        }

        /// <summary>
        /// Loads one picture from disk as the source image. The file is read and closed straight
        /// away, so it can be overwritten or deleted while the control is still showing it.
        /// </summary>
        public void LoadImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A path is needed to load an image.", nameof(path));
            }

            using Image loaded = Image.FromFile(path);

            SourceImage = loaded;

            // Remembered separately from the bitmap so the designer can serialize the path.
            _sourceImagePath = path;
            SaveDesignImagePath();
        }

        /// <summary>Removes the picture and leaves the L-shaped surface on its own.</summary>
        public void ClearImage()
        {
            _sourceImagePath = null;
            SourceImage = null;
            SaveDesignImagePath();
        }

        /// <summary>
        /// The panel sizes the shape actually uses. Both are clamped against the control size on
        /// every read, so a resize can never leave the panels wider than the surface.
        /// </summary>
        private int ShapeTopHeight
        {
            get
            {
                // On the design surface the appearance panel sits under the top arm, so every
                // row its top strip gains is added to the arm as well. At runtime the strip is
                // not shown, and the geometry stays exactly as the designer set it.
                int height = _topHeight + _topPanelExtraHeight;

                return Math.Clamp(height, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));
            }
        }

        private int ShapeSideWidth => Math.Clamp(_sideWidth, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));

        private int RadiusTopRight => Math.Min(_topRightRadius, Math.Min(ShapeTopHeight, Width) / 2);

        private int RadiusTopSection => Math.Min(_topSectionBottomRightRadius, Math.Min(ShapeTopHeight, Width) / 2);

        private int RadiusInside => Math.Min(_insideRadius,
            Math.Min(Width - ShapeSideWidth, Height - ShapeTopHeight) / 2);

        private int RadiusBottomRight => Math.Min(_bottomRightRadius,
            Math.Min(ShapeSideWidth, Height - ShapeTopHeight) / 2);

        private void SetRadius(ref int field, int value)
        {
            int clamped = Math.Clamp(value, 0, MaximumRadius);

            if (clamped == field)
            {
                return;
            }

            RecordUndo();
            field = clamped;
            OnGeometryChanged();
        }

        private void OnGeometryChanged()
        {
            PlaceStyleRow();
            editorMaster?.FitToSurface();
            LayoutWorkspace();
            Invalidate();
            GeometryChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// The L as one closed figure: along the top, down the right of the top panel, into the
        /// intersection, down the arm and back along the bottom.
        /// </summary>
        internal GraphicsPath BuildShapePath()
        {
            var path = new GraphicsPath();

            int w = Math.Max(2, Width - 1);
            int h = Math.Max(2, Height - 1);
            int sx = Math.Min(ShapeSideWidth, w - 1);
            int ty = Math.Min(ShapeTopHeight, h - 1);

            int a = RadiusTopRight;
            int c = RadiusTopSection;
            int c1 = RadiusInside;
            int g = RadiusBottomRight;

            path.AddLine(0, 0, w - a, 0);

            if (a > 0)
            {
                path.AddArc(w - (2 * a), 0, 2 * a, 2 * a, 270, 90);
            }

            path.AddLine(w, a, w, ty - c);

            if (c > 0)
            {
                path.AddArc(w - (2 * c), ty - (2 * c), 2 * c, 2 * c, 0, 90);
            }

            path.AddLine(w - c, ty, sx + c1, ty);

            if (c1 > 0)
            {
                path.AddArc(sx, ty, 2 * c1, 2 * c1, 270, -90);
            }

            path.AddLine(sx, ty + c1, sx, h - g);

            if (g > 0)
            {
                path.AddArc(sx - (2 * g), h - (2 * g), 2 * g, 2 * g, 0, 90);
            }

            path.AddLine(sx - g, h, 0, h);
            path.CloseFigure();

            return path;
        }

        /// <summary>
        /// The colour that shows in the notch and around the rounded corners: the nearest host
        /// background that is fully opaque, walking up through transparent parents.
        /// </summary>
        private Color HostBackColor()
        {
            for (Control? host = Parent; host is not null; host = host.Parent)
            {
                if (host.BackColor.A == 255)
                {
                    return host.BackColor;
                }
            }

            return SystemColors.Control;
        }

        /// <summary>
        /// Paints the surface. The L is clipped here rather than by a window region, so the
        /// control stays one rectangular window and child controls can live in the notch.
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using (var baseSurface = new SolidBrush(PaintBackColor()))
            using (GraphicsPath path = BuildShapePath())
            {
                e.Graphics.FillPath(baseSurface, path);
            }

            PaintSurfaceContent(e.Graphics);

            if (DesignMode)
            {
                DrawHandles(e.Graphics);
            }
        }

        /// <summary>
        /// The gradient, source image and outline that sit on top of the L's base surface
        /// fill. Used by <see cref="OnPaint"/> to draw the L-shaped surface.
        /// </summary>
        internal void PaintSurfaceContent(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using GraphicsPath path = BuildShapePath();

            if (_backgroundStyle == LBackgroundStyle.Colors && _colors.HasFill)
            {
                                _colors.Paint(
                                    graphics,
                                    path,
                                    new Size(Math.Max(1, Width), Math.Max(1, Height)),
                                    PaintBackColor());
            }

            if (_backgroundStyle == LBackgroundStyle.Image && DisplayImage is { } picture)
            {
                GraphicsState clip = graphics.Save();
                graphics.SetClip(path, CombineMode.Replace);
                graphics.DrawImage(picture, CoverBounds());
                graphics.Restore(clip);
            }

            using var outline = new Pen(ControlPaint.Light(ForeColor, 0.45F));

            graphics.DrawPath(outline, path);
        }

        /// <summary>
        /// Everything outside the L is filled with the host's own background first, then the
        /// surface colour goes on top. That is what makes the notch read as empty now that it is
        /// part of the window instead of a hole cut in it.
        /// </summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            PaintSurfaceBackground(e.Graphics);
        }

        /// <summary>
        /// Fills the notch with the host's background and the L with the surface colour.
        /// Used by <see cref="OnPaintBackground"/> to paint the control background.
        /// </summary>
        internal void PaintSurfaceBackground(Graphics graphics)
        {
            // With no host to borrow a background from (the control's own design view, or
            // before it is added to a form), fall back to the standard control grey so the
            // L still reads as a shape instead of blending into a same-colour surface.
            graphics.Clear(Parent is null ? SystemColors.Control : HostBackColor());

            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using GraphicsPath path = BuildShapePath();
            using var surface = new SolidBrush(PaintBackColor());

            graphics.FillPath(surface, path);
        }

        /// <summary>
        /// Where the picture goes: scaled to cover the control without stretching, centred, and
        /// clipped to the L while painting. One scale for both arms is what makes the image
        /// continuous through the intersection.
        /// </summary>
        internal Rectangle CoverBounds()
        {
            // The display copy, not the source: a quarter turn swaps width and height, and the
            // cover fit, zoom and pan all work on what is actually painted.
            Image? picture = DisplayImage;

            if (picture is null || picture.Width <= 0 || picture.Height <= 0)
            {
                return Rectangle.Empty;
            }

            float scale = Math.Max((float)Width / picture.Width, (float)Height / picture.Height);
            float zoom = Math.Clamp(_imageZoom, 25, 400) / 100f;

            int w = Math.Max(1, (int)Math.Round(picture.Width * scale * zoom));
            int h = Math.Max(1, (int)Math.Round(picture.Height * scale * zoom));

            int offsetX = (int)Math.Round(_imagePanX / 100f * (Width / 2f));
            int offsetY = (int)Math.Round(_imagePanY / 100f * (Height / 2f));

            return new Rectangle(
                ((Width - w) / 2) + offsetX,
                ((Height - h) / 2) + offsetY,
                w,
                h);
        }

        /// <summary>
        /// Every draggable point with its legend label. Handles sit on the arc they control, so a
        /// radius grows when its handle is pulled away from the corner.
        /// </summary>
        internal (DragHandle Handle, string Label, Point Position)[] HandlePoints()
        {
            int w = Math.Max(2, Width - 1);
            int h = Math.Max(2, Height - 1);
            int sx = Math.Min(ShapeSideWidth, w - 1);
            int ty = Math.Min(ShapeTopHeight, h - 1);

            int a = RadiusTopRight;
            int c = RadiusTopSection;
            int c1 = RadiusInside;
            int g = RadiusBottomRight;

            var points = new (DragHandle, string, Point)[]
            {
                (DragHandle.TopRightRadius, "A",
                    new Point(w - a + (int)(a * Diagonal) - 5, a - (int)(a * Diagonal) - 5)),
                (DragHandle.OverallWidth, "B", new Point(w, ty / 2)),
                (DragHandle.TopSectionBottomRightRadius, "C",
                    new Point(w - c + (int)(c * Diagonal) -5, ty - c + (int)(c * Diagonal) - 5)),
                (DragHandle.TopHeight, "D", new Point(w - 270, ty -10)),
                (DragHandle.Intersection, "E", new Point(sx - 5, ty)),
                (DragHandle.SideWidth, "F", new Point(sx - 5, (ty + h) / 2)),
                (DragHandle.BottomRightRadius, "G",
                    new Point(sx - g + (int)(g * Diagonal) - 7, h - g + (int)(g * Diagonal) - 7)),
                (DragHandle.OverallHeight, "H", new Point(sx / 2, h))
                //(DragHandle.InsideRadius, "C1",
                //    new Point(sx + c1 - (int)(c1 * Diagonal), ty + c1 - (int)(c1 * Diagonal)))
            };

            // Keep every square inside the window so a handle sitting on an edge stays fully
            // painted and fully clickable.
            for (int i = 0; i < points.Length; i++)
            {
                points[i].Item3 = new Point(
                    Math.Clamp(points[i].Item3.X, HandleSize, Math.Max(HandleSize, Width - HandleSize)),
                    Math.Clamp(points[i].Item3.Y, HandleSize, Math.Max(HandleSize, Height - HandleSize)));
            }

            return points;
        }

        internal void DrawHandles(Graphics graphics)
        {
            using var fill = new SolidBrush(Color.FromArgb(215, 16, 20, 28));
            using var border = new Pen(Color.FromArgb(235, 120, 190, 255));
            using var label = new SolidBrush(Color.FromArgb(240, 226, 240, 255));
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            foreach ((DragHandle _, string text, Point position) in HandlePoints())
            {
                var box = new Rectangle(
                    position.X - (HandleSize / 2),
                    position.Y - (HandleSize / 2),
                    HandleSize,
                    HandleSize);

                graphics.FillRectangle(fill, box);
                graphics.DrawRectangle(border, box);

                var textBox = new Rectangle(box.X - 12, box.Y - 6, box.Width + 24, box.Height + 12);

                graphics.DrawString(text, LabelFont, label, textBox, format);
            }
        }

        private DragHandle HitTest(Point location)
        {
            // Handles only exist on the design surface; at runtime there is nothing
            // to grab, so don't show drag cursors or start a drag.
            if (!DesignMode)
            {
                return DragHandle.None;
            }

            DragHandle found = DragHandle.None;
            int closest = HitSize * HitSize;

            foreach ((DragHandle handle, string _, Point position) in HandlePoints())
            {
                int dx = location.X - position.X;
                int dy = location.Y - position.Y;
                int distance = (dx * dx) + (dy * dy);

                if (distance <= closest)
                {
                    closest = distance;
                    found = handle;
                }
            }

            return found;
        }

        internal static Cursor CursorFor(DragHandle handle) => handle switch
        {
            DragHandle.OverallWidth or DragHandle.SideWidth => Cursors.SizeWE,
            DragHandle.TopHeight or DragHandle.OverallHeight => Cursors.SizeNS,
            DragHandle.TopRightRadius => Cursors.SizeNESW,
            DragHandle.Intersection or DragHandle.TopSectionBottomRightRadius
                or DragHandle.BottomRightRadius or DragHandle.InsideRadius => Cursors.SizeNWSE,
            _ => Cursors.Default
        };

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            // From the first click on, the panel is being edited and undo starts recording.
            _historyArmed = true;

            if (e.Button != MouseButtons.Left || DesignSurface)
            {
                // The badges are fixed to the shape: on a design surface they are paint
                // only, so a press starts a normal design-surface selection instead of a
                // geometry drag. Geometry is still set in the designer's property grid.
                return;
            }

            _activeHandle = HitTest(e.Location);

            if (_activeHandle == DragHandle.None)
            {
                TryStartImagePan(e);
                return;
            }

            _lastMouse = e.Location;
            RecordUndo();
            Capture = true;
        }

        /// <summary>
        /// Starts a picture pan when the press lands inside the L away from every handle, the
        /// Image style is up and a picture is actually painted. One undo snapshot covers the
        /// whole drag, like a slider gesture.
        /// </summary>
        private void TryStartImagePan(MouseEventArgs e)
        {
            if (_backgroundStyle != LBackgroundStyle.Image || DisplayImage is null ||
                _hitRegion?.IsVisible(e.Location) != true)
            {
                return;
            }

            _panningImage = true;
            _panDragStart = e.Location;
            _panDragOriginX = _imagePanX;
            _panDragOriginY = _imagePanY;
            NotifyEditorEdit();
            Capture = true;
        }

        /// <summary>True when a press here could grab the picture rather than a handle.</summary>
        private bool ImagePanAvailable(Point location) =>
            !_panningImage &&
            _backgroundStyle == LBackgroundStyle.Image &&
            DisplayImage is not null &&
            _hitRegion?.IsVisible(location) == true;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_activeHandle == DragHandle.None)
            {
                if (_panningImage)
                {
                    // A capture lost without a MouseUp must not leave the picture chasing
                    // the pointer - the same self-heal the track bars use.
                    if (!Capture)
                    {
                        _panningImage = false;
                    }
                    else
                    {
                        // The whole pan range is half the control's size, so a pixel of drag
                        // is a pixel of picture at any panel size.
                        int panDx = e.Location.X - _panDragStart.X;
                        int panDy = e.Location.Y - _panDragStart.Y;

                        SetImageOffset(ref _imagePanX,
                            _panDragOriginX + (int)Math.Round(panDx * 200.0 / Math.Max(1, Width)));
                        SetImageOffset(ref _imagePanY,
                            _panDragOriginY + (int)Math.Round(panDy * 200.0 / Math.Max(1, Height)));
                    }
                }
                else
                {
                    DragHandle hover = DesignSurface ? DragHandle.None : HitTest(e.Location);

                    Cursor = DesignSurface ? Cursors.Default
                        : hover != DragHandle.None ? CursorFor(hover)
                        : ImagePanAvailable(e.Location) ? Cursors.SizeAll
                        : Cursors.Default;
                }

                return;
            }

            int dx = e.Location.X - _lastMouse.X;
            int dy = e.Location.Y - _lastMouse.Y;

            _lastMouse = e.Location;

            Drag(_activeHandle, dx, dy);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            _activeHandle = DragHandle.None;
            _panningImage = false;
            Capture = false;

            DragHandle hover = DesignSurface ? DragHandle.None : HitTest(e.Location);
            Cursor = DesignSurface ? Cursors.Default
                : hover != DragHandle.None ? CursorFor(hover)
                : ImagePanAvailable(e.Location) ? Cursors.SizeAll
                : Cursors.Default;
        }

        /// <summary>
        /// Applies one drag step. Sizes are moved by the delta rather than set from the pointer, so
        /// the panel keeps up with the mouse even while the control is being resized under it.
        /// </summary>
        internal void Drag(DragHandle handle, int dx, int dy)
        {
            switch (handle)
            {
                case DragHandle.OverallWidth:
                    Width = Math.Max(MinimumSize.Width, Width + dx);
                    break;

                case DragHandle.OverallHeight:
                    Height = Math.Max(MinimumSize.Height, Height + dy);
                    break;

                case DragHandle.TopHeight:
                    _topHeight = Math.Clamp(_topHeight + dy, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.SideWidth:
                    _sideWidth = Math.Clamp(_sideWidth + dx, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.Intersection:
                    _sideWidth = Math.Clamp(_sideWidth + dx, MinimumPanel, Math.Max(MinimumPanel, Width - MinimumPanel));
                    _topHeight = Math.Clamp(_topHeight + dy, MinimumPanel, Math.Max(MinimumPanel, Height - MinimumPanel));
                    OnGeometryChanged();
                    break;

                case DragHandle.TopRightRadius:
                    SetRadius(ref _topRightRadius, _topRightRadius + ((dy - dx) / 2));
                    break;

                case DragHandle.TopSectionBottomRightRadius:
                    SetRadius(ref _topSectionBottomRightRadius, _topSectionBottomRightRadius - ((dy + dx) / 2));
                    break;

                case DragHandle.BottomRightRadius:
                    SetRadius(ref _bottomRightRadius, _bottomRightRadius - ((dy + dx) / 2));
                    break;

                case DragHandle.InsideRadius:
                    SetRadius(ref _insideRadius, _insideRadius + ((dy + dx) / 2));
                    break;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // A panel left with a picture by the app's own designer reopens with it.
            RestoreDesignImage();
            UpdateDesignSurfaceVisibility();
            LayoutWorkspace();
        }

        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            UpdateDesignSurfaceVisibility();
        }

        private void UpdateDesignSurfaceVisibility()
        {
            if (editorMaster is null)
            {
                return;
            }

            // Off the design surface there is no top strip, so any extra top section kept for
            // it goes away and the L returns to the height that was designed.
            if (!DesignSurface && _topPanelExtraHeight != 0)
            {
                _topPanelExtraHeight = 0;
                PlaceStyleRow();
                Invalidate();
            }

            // The master editor is the design-time editing surface: it exists in Visual
            // Studio's designer (including when this control sits on ImagePanelWorkspace)
            // and is hidden in the running application.
            editorMaster.Visible = DesignSurface;

            if (editorMaster.Visible)
            {
                editorMaster.FitToSurface();
                editorMaster.ApplyStyleEditors();
                editorMaster.LayoutEditors();
            }

            Invalidate();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            // The notch is filled with the host's own background colour, and the control
            // covers the host completely, so a host colour change has to repaint the panel.
            // Without this the design surface keeps showing the previous colour until the
            // document is rebuilt or reloaded.
            Control? host = Parent;

            if (!ReferenceEquals(host, _backgroundHost))
            {
                if (_backgroundHost is not null)
                {
                    _backgroundHost.BackColorChanged -= BackgroundHost_BackColorChanged;
                }

                _backgroundHost = host;

                if (_backgroundHost is not null)
                {
                    _backgroundHost.BackColorChanged += BackgroundHost_BackColorChanged;
                }
            }

            UpdateDesignSurfaceVisibility();
        }

        /// <summary>
        /// Repaints the control when the host it borrows its notch colour from changes.
        /// </summary>
        private void BackgroundHost_BackColorChanged(object? sender, EventArgs e)
        {
            Invalidate();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            UpdateDesignSurfaceVisibility();
        }

        public override ISite? Site
        {
            get => base.Site;
            set
            {
                base.Site = value;

                // The out-of-process designer can site the control before or after its handle
                // exists, so the design-time layer is refreshed in both orders.
                UpdateDesignSurfaceVisibility();
            }
        }

        /// <summary>
        /// Repaints the design-surface layer and notifies adorners after a design-only
        /// change (for example the Brightness tool's preview value).
        /// </summary>
        internal void RefreshDesignSurface()
        {
            // Kept as a lightweight refresh hook for the custom designer glyphs.
            // The control itself paints the L through OnPaint.
            Invalidate();
            DesignAppearanceChanged?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PlaceStyleRow();
            editorMaster?.FitToSurface();
            editorMaster?.LayoutEditors();
            LayoutWorkspace();
        }

        /// <summary>
        /// How much taller the L's top section has to be on the design surface because the
        /// appearance panel's top strip wrapped onto more rows. Zero at runtime, where the
        /// strip is not shown.
        /// </summary>
        private int _topPanelExtraHeight;

        /// <summary>Guards the one resize the minimum-width check may make.</summary>
        private bool _applyingMinimumWidth;

        /// <summary>
        /// The narrowest this control may be on the design surface: the widest single control in
        /// the top strip, plus the inset that strip keeps around it (the L's side arm, the gap
        /// under it, the header's left and right padding, and the panel's margin).
        ///
        /// It is measured from the live controls on every call, so adding, removing, resizing or
        /// restyling one moves the boundary with it. It is only a boundary - the panel keeps
        /// whatever size it is configured with, and shrinking simply stops here.
        /// </summary>
        internal int DesignMinimumWidth
        {
            get
            {
                int widest = editorMaster?.HeaderItemWidth ?? 0;

                if (widest <= 0)
                {
                    return 0;
                }

                int inset = Math.Max(0, ShapeSideWidth + EditorMaster.MasterGap) +
                    EditorMaster.DesignEdgeMargin + (EditorMaster.HeaderPadLeft * 2);

                return widest + inset;
            }
        }

        /// <summary>
        /// Grows the panel when a header control has become too wide for the current width. It
        /// only ever grows: the configured size is never replaced by the minimum, so minimizing
        /// and restoring, and the designer's own sizing, are left exactly as they were.
        /// </summary>
        internal void EnsureDesignMinimumWidth()
        {
            if (!DesignSurface || _applyingMinimumWidth)
            {
                return;
            }

            int minimum = DesignMinimumWidth;

            if (minimum <= 0 || Width >= minimum)
            {
                return;
            }

            _applyingMinimumWidth = true;

            try
            {
                Width = minimum;
            }
            finally
            {
                _applyingMinimumWidth = false;
            }
        }

        /// <summary>
        /// Design surface only: the panel may not be narrowed past the width its top strip needs,
        /// so a control that has to sit on a line of its own is never clipped. The height, the
        /// serialized MinimumSize and the runtime control are untouched.
        /// </summary>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (DesignSurface && (specified & BoundsSpecified.Width) != 0)
            {
                int minimum = DesignMinimumWidth;

                if (minimum > 0)
                {
                    width = Math.Max(width, minimum);
                }
            }

            base.SetBoundsCore(x, y, width, height, specified);
        }

        /// <summary>The design-time master editing surface hosted inside this panel.</summary>
        internal EditorMaster MasterEditor => editorMaster;

        /// <summary>The L's vertical arm width, for the master panel's home position.</summary>
        internal int SideArmWidth => ShapeSideWidth;

        /// <summary>The L's top section height (including any header-driven extra), for the master panel's home position.</summary>
        internal int TopArmHeight => ShapeTopHeight;

        /// <summary>The top section's designed height without the header-driven extra.</summary>
        internal int DesignedTopHeight => _topHeight;

        /// <summary>The L's inside corner radius, which rounds the master panel's corner.</summary>
        internal int InsideCornerRadius => RadiusInside;

        /// <summary>How much extra top-section height the master header is currently using.</summary>
        internal int HeaderExtraHeight => _topPanelExtraHeight;

        /// <summary>Undo stack depth, read by the master header's history buttons.</summary>
        internal int UndoCount => _undoStack.Count;

        /// <summary>Redo stack depth, read by the master header's history buttons.</summary>
        internal int RedoCount => _redoStack.Count;

        /// <summary>
        /// Sets the extra top-section height the master header needs when its strip wraps, and
        /// repaints the shape. Called by <see cref="EditorMaster"/> while it lays its header out.
        /// </summary>
        internal void SetHeaderExtraHeight(int extra)
        {
            if (_topPanelExtraHeight == extra)
            {
                return;
            }

            _topPanelExtraHeight = extra;
            UpdateHitRegion();
            Invalidate();
            DesignAppearanceChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Refreshes the pieces that follow the geometry. The background-style row now sits in
        /// the master panel's top strip, so it is positioned by that panel rather than being
        /// snapped into the notch.
        /// </summary>
        private void PlaceStyleRow()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            UpdateHitRegion();
            editorMaster?.RefreshHistoryButtons();
        }

        // =========================================================

        // UNDO / REDO

        // =========================================================



        private sealed class PanelState

        {

            public int TopHeight;

            public int SideWidth;

            public int TopRightRadius;

            public int TopSectionBottomRightRadius;

            public int InsideRadius;

            public int BottomRightRadius;

            public int Width;

            public int Height;

            public ColorFill.FillMode FillMode;

            public int ColorBrightness;

            public Color[] PaletteColors = Array.Empty<Color>();

            public int[] PaletteWeights = Array.Empty<int>();

            public Color[] ShadeBaseColors = Array.Empty<Color>();

            public int[] ShadeAmounts = Array.Empty<int>();

            public Color BackColor;

            public LBackgroundStyle BackgroundStyle;

            public string? SourceImagePath;

            public int ImageBrightness;

            public int ImageContrast;

            public int ImageSaturation;

            public int ImageSharpen;

            public int ImageBlur;

            public int ImageZoom;

            public int ImagePanX;

            public int ImagePanY;

            public int ImageRotation;

            public bool ImageMirror;

        }



        private PanelState CaptureState() => new()

        {

            TopHeight = _topHeight,

            SideWidth = _sideWidth,

            TopRightRadius = _topRightRadius,

            TopSectionBottomRightRadius = _topSectionBottomRightRadius,

            InsideRadius = _insideRadius,

            BottomRightRadius = _bottomRightRadius,

            Width = Width,

            Height = Height,

            FillMode = _colors.Mode,

            ColorBrightness = _colors.Brightness,

            PaletteColors = _colors.Palette,

            PaletteWeights = _colors.Weights,

            ShadeBaseColors = ShadeStateIsCurrent() ? _designShadeBase! : Array.Empty<Color>(),

            ShadeAmounts = ShadeStateIsCurrent() ? _designShades : Array.Empty<int>(),

            BackColor = BackColor,

            BackgroundStyle = _backgroundStyle,

            SourceImagePath = _sourceImagePath,

            ImageBrightness = _imageBrightness,

            ImageContrast = _imageContrast,

            ImageSaturation = _imageSaturation,

            ImageSharpen = _imageSharpen,

            ImageBlur = _imageBlur,

            ImageZoom = _imageZoom,

            ImagePanX = _imagePanX,

            ImagePanY = _imagePanY,

            ImageRotation = _imageRotation,

            ImageMirror = _imageMirror

        };



        /// <summary>Snapshots the current geometry so <see cref="Undo"/> can restore it.</summary>

        private void RecordUndo()

        {

                        // Only real editing is undoable. Until someone touches the panel, the values the
            // designer sets while building it up are not edits, so they never fill the stacks.
            if (Site == null || !_historyArmed)
            {
                return;
            }

            _undoStack.Push(CaptureState());

            _redoStack.Clear();



            const int limit = 200;

            if (_undoStack.Count > limit)

            {

                var keep = _undoStack.Take(limit).Reverse().ToArray();

                _undoStack.Clear();

                foreach (var state in keep)

                {

                    _undoStack.Push(state);

                }

            }



            editorMaster?.RefreshHistoryButtons();

        }



        /// <summary>
        /// Called by the editors right before they write a design setting. The first call of a
        /// gesture pushes one undo snapshot; a short timer re-arms it so a slider drag records a
        /// single step instead of one per tick. Discrete picks spaced apart each get their own.
        /// </summary>
        internal void NotifyEditorEdit()
        {
            _historyArmed = true;

            if (_editorEditPending)
            {
                return;
            }

            _editorEditPending = true;
            RecordUndo();

            _editGestureTimer ??= CreateEditGestureTimer();
            _editGestureTimer.Start();
        }

        /// <summary>
        /// Runs a design-time property write while telling the host designer about it, so the
        /// value is recorded in the form's designer file and shown in the property grid instead
        /// of being a silent runtime tweak that disappears on the next reload.
        /// </summary>
        internal void ChangeDesignProperty(string propertyName, Action apply)
        {
            IComponentChangeService? changes =
                Site?.GetService(typeof(IComponentChangeService)) as IComponentChangeService;

            MemberDescriptor? member = TypeDescriptor.GetProperties(this)[propertyName];

            changes?.OnComponentChanging(this, member);
            apply();
            changes?.OnComponentChanged(this, member, null, null);
        }

        /// <summary>
        /// Runs a design-time edit with the full designer notification sequence: the undo
        /// snapshot is taken before the write (as <see cref="NotifyEditorEdit"/> always did),
        /// then OnComponentChanging fires, the write runs, and OnComponentChanged closes it.
        /// The changing/changed pair is sent only for the first write of an edit gesture -
        /// the same 600 ms window that throttles undo - so slider drags don't flood the
        /// designer while the document still ends up marked dirty with the final values.
        /// </summary>
        internal void ApplyDesignEdit(string propertyName, Action<ImagePanel> write)
        {
            bool notify = !_editorEditPending;
            NotifyEditorEdit();

            IComponentChangeService? changes = notify
                ? Site?.GetService(typeof(IComponentChangeService)) as IComponentChangeService
                : null;

            MemberDescriptor? member = changes is null
                ? null
                : TypeDescriptor.GetProperties(this)[propertyName];

            changes?.OnComponentChanging(this, member);

            try
            {
                write(this);
            }
            finally
            {
                changes?.OnComponentChanged(this, member, null, null);
            }
        }

        private System.Windows.Forms.Timer CreateEditGestureTimer()
        {
            var timer = new System.Windows.Forms.Timer { Interval = 600 };

            timer.Tick += (_, _) =>
            {
                _editorEditPending = false;
                timer.Stop();
            };

            return timer;
        }

        /// <summary>Restores the previous snapshot, if any.</summary>

        public void Undo()

        {

            if (_undoStack.Count == 0)

            {

                return;

            }



            _redoStack.Push(CaptureState());

            ApplyState(_undoStack.Pop());

        }



        /// <summary>Re-applies the most recently undone geometry snapshot.</summary>

        public void Redo()

        {

            if (_redoStack.Count == 0)

            {

                return;

            }



            _undoStack.Push(CaptureState());

            ApplyState(_redoStack.Pop());

        }



        private void ApplyState(PanelState state)

        {

            _topHeight = state.TopHeight;

            _sideWidth = state.SideWidth;

            _topRightRadius = state.TopRightRadius;

            _topSectionBottomRightRadius = state.TopSectionBottomRightRadius;

            _insideRadius = state.InsideRadius;

            _bottomRightRadius = state.BottomRightRadius;

            Width = state.Width;

            Height = state.Height;



            BackColor = state.BackColor;

            _backgroundStyle = state.BackgroundStyle;

            RestoreImage(state.SourceImagePath);

            editorMaster?.SyncRadios();

            editorMaster?.ApplyStyleEditors();



            _colors.Mode = state.FillMode;

            _colors.Brightness = state.ColorBrightness;

            // Restore the editing view first: SetPalette notifies the editors, which read it.
            _designShadeBase = state.ShadeBaseColors.Length == 0 ? null : state.ShadeBaseColors;

            _designShades = state.ShadeAmounts;

            _designShadePainted = state.PaletteColors;

            _colors.SetPalette(state.PaletteColors, state.PaletteWeights);



            _imageBrightness = state.ImageBrightness;

            _imageContrast = state.ImageContrast;

            _imageSaturation = state.ImageSaturation;

            _imageSharpen = state.ImageSharpen;

            _imageBlur = state.ImageBlur;

            _imageZoom = state.ImageZoom;

            _imagePanX = state.ImagePanX;

            _imagePanY = state.ImagePanY;

            _imageRotation = state.ImageRotation;

            _imageMirror = state.ImageMirror;

            InvalidateDisplayCache();



            OnGeometryChanged();

            editorMaster?.RefreshHistoryButtons();

            EditorStateChanged?.Invoke(this, EventArgs.Empty);

        }



        /// <summary>Caches the L shape as a region used only for hit-testing.</summary>

        private void UpdateHitRegion()

        {

            _hitRegion?.Dispose();



            using GraphicsPath path = BuildShapePath();

            _hitRegion = new Region(path);

        }



        /// <summary>

        /// Points outside the L return HTTRANSPARENT so clicks fall through to whatever the

        /// host form placed underneath, while the L itself still receives input normally.

        /// </summary>

        protected override void WndProc(ref Message m)

        {

            const int WM_NCHITTEST = 0x84;

            const int HTTRANSPARENT = -1;



            if (m.Msg == WM_NCHITTEST)

            {

                base.WndProc(ref m);



                if (m.Result == (IntPtr)1 && _hitRegion is not null)

                {

                    int packed = unchecked((int)m.LParam.ToInt64());

                    var screen = new Point(

                        unchecked((short)packed),

                        unchecked((short)(packed >> 16)));

                    Point client = PointToClient(screen);



                    if (!_hitRegion.IsVisible(client))

                    {

                        m.Result = (IntPtr)HTTRANSPARENT;

                    }

                }



                return;

            }



            base.WndProc(ref m);

        }



        /// <summary>

        /// Renders the finished L design to a bitmap. The area outside the shape stays

        /// transparent so the result can be saved as PNG and dropped into other UI.

        /// </summary>

        public Bitmap RenderToImage()

        {
            var bmp = new Bitmap(Math.Max(1, Width), Math.Max(1, Height));

            using Graphics g = Graphics.FromImage(bmp);

            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using GraphicsPath path = BuildShapePath();


            using (var baseSurface = new SolidBrush(PaintBackColor()))

            {

                g.FillPath(baseSurface, path);

            }

            if (_backgroundStyle == LBackgroundStyle.Colors && _colors.HasFill)
            {
                                _colors.Paint(
                                    g,
                                    path,
                                    new Size(Math.Max(1, Width), Math.Max(1, Height)),
                                    PaintBackColor());
            }



            if (_backgroundStyle == LBackgroundStyle.Image && DisplayImage is { } picture)

            {

                GraphicsState clip = g.Save();

                g.SetClip(path, CombineMode.Replace);

                g.DrawImage(picture, CoverBounds());

                g.Restore(clip);

            }



            using var outline = new Pen(ControlPaint.Light(ForeColor, 0.45F));

            g.DrawPath(outline, path);



            return bmp;

        }



        /// <summary>Saves the rendered design as a PNG with transparency outside the L.</summary>

        public void SaveImage(string path)

        {

            using Bitmap bmp = RenderToImage();

            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);

        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_backgroundHost is not null)
                {
                    _backgroundHost.BackColorChanged -= BackgroundHost_BackColorChanged;
                    _backgroundHost = null;
                }

                _editGestureTimer?.Dispose();
                _hitRegion?.Dispose();
                components?.Dispose();

                Image? image = _sourceImage;

                _sourceImage = null;
                image?.Dispose();
                InvalidateDisplayCache();
            }

            base.Dispose(disposing);
        }
    }

}
