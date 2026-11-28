using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// The Images editor for the master panel: the picture verbs (browse, use, remove, reset),
    /// the picture's own brightness and the filters and zoom/pan that only mean something once
    /// a picture is loaded. It edits a <see cref="ImagePanel"/> directly; the colours' own
    /// brightness stays in <see cref="ColorsEditor"/>.
    /// </summary>
    [ToolboxItem(false)]
    public sealed partial class ImagesEditor : UserControl
    {
        private const int SectionHeight = 18;
        private const int BarWidth = 200;
        private const int RowHeight = 20;
        private const int ToolbarHeight = 24;
        private const int BlockGap = 4;

        private const int ImageBlockHeight = SectionHeight + RowHeight;
        private const int FilterBlockHeight = SectionHeight + (2 * RowHeight);
        private const int ViewBlockHeight = SectionHeight + RowHeight;

        private static readonly Color Back = Color.FromArgb(20, 26, 37);
        private static readonly Color Panel = Color.FromArgb(30, 41, 59);
        private static readonly Color Edge = Color.FromArgb(51, 65, 85);
        private static readonly Color Fg = Color.FromArgb(226, 232, 240);
        private static readonly Color Dim = Color.FromArgb(148, 163, 184);
        private static readonly Color Accent = Color.FromArgb(0, 200, 255);

        /// <summary>The same red the master's history buttons use for "nothing here".</summary>
        private static readonly Color UnavailableText = Color.FromArgb(255, 92, 92);

        private ImagePanel? _panel;
        private bool _syncing;

        /// <summary>Parameterless constructor so the editor can be created by the designer.</summary>
        public ImagesEditor()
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
            Size = new Size(614, 286);

            InitializeComponent();

            foreach (TechTrackBar bar in new[]
            {
                _brightness, _contrast, _saturation, _sharpen, _blur, _panX, _panY
            })
            {
                bar.DoubleClick += PictureBar_DoubleClick;
            }

            LayoutControls();
            UpdateAvailability();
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
                    _panel.EditorStateChanged -= Panel_EditorStateChanged;
                    _panel.ImageSettingsChanged -= Panel_ImageSettingsChanged;
                }

                _panel = value;

                if (_panel is not null)
                {
                    _panel.ImageChanged += Panel_ImageChanged;
                    _panel.EditorStateChanged += Panel_EditorStateChanged;
                    _panel.ImageSettingsChanged += Panel_ImageSettingsChanged;
                }

                SyncFromPanel();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _panel is not null)
            {
                _panel.ImageChanged -= Panel_ImageChanged;
                _panel.EditorStateChanged -= Panel_EditorStateChanged;
                _panel.ImageSettingsChanged -= Panel_ImageSettingsChanged;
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

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);

            if (Visible)
            {
                SyncFromPanel();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutControls();
            FitCaption();
        }

        /// <summary>
        /// Gives every row its share of the width the page actually has: a label column, a slider
        /// that takes the rest and a number at the right edge. The two filter columns split the
        /// width, the brightness row and the three view groups span it. Vertical positions stay
        /// as designed, so nothing moves when only the width changes.
        /// </summary>
        private void LayoutControls()
        {
            // The constructor sizes the control before its children exist.
            if (_brightness is null)
            {
                return;
            }

            // On a design surface the children keep the positions the designer file gives
            // them, so edits made there are not overwritten. LicenseManager works inside
            // the constructor, before Site or DesignMode are available.
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            const int margin = 10;
            const int gutter = 22;
            const int valueColumn = 40;

            // Below this the page is narrower than three view groups can be; the clamp keeps a
            // slider from collapsing into its number instead of letting them overlap.
            int content = Math.Max(392, ClientSize.Width - (margin * 2));
            int column = (content - gutter) / 2;
            int second = margin + column + gutter;

            PlaceRow(_caption, _brightness, _valueLabel, margin, content, valueColumn);
            PlaceRow(lblContrast, _contrast, contrastValue, margin, column, valueColumn);
            PlaceRow(lblSaturation, _saturation, saturationValue, second, column, valueColumn);
            PlaceRow(lblSharpen, _sharpen, sharpenValue, margin, column, valueColumn);
            PlaceRow(lblBlur, _blur, blurValue, second, column, valueColumn);

            // The pan sliders run at half span (-50..50) so a pixel of drag moves them half
            // as far; the panel properties still get the doubled, full-range value. The
            // nudge pair sits where the number label used to.
            int panGroup = (content - gutter) / 2;

            PlaceViewRow(lblPanX, _panX, _panXOutButton, _panXInButton, margin, panGroup);
            PlaceViewRow(lblPanY, _panY, _panYOutButton, _panYInButton,
                margin + panGroup + gutter, content - panGroup - gutter);

            lblFiltersSection.Width = content;
            lblViewSection.Width = content;
            lblOrientationSection.Width = content;

            // The five orientation verbs share the row evenly, so the labels can never run
            // off the page however narrow it gets.
            const int buttonGap = 8;
            int buttonWidth = (content - (buttonGap * 4)) / 5;
            int buttonLeft = margin;

            foreach (Button button in new[]
            {
                _rotateLeftButton, _rotateRightButton, _flipHorizontalButton,
                _flipVerticalButton, _resetOrientationButton
            })
            {
                button.SetBounds(buttonLeft, button.Top, buttonWidth, button.Height);
                buttonLeft += buttonWidth + buttonGap;
            }
        }

        /// <summary>How wide a row label needs to be for its text plus a little air.</summary>
        private static int MeasureLabel(Label label) =>
            TextRenderer.MeasureText(label.Text, label.Font).Width + 10;

        /// <summary>One label / slider / number row, sharing the same gaps everywhere.</summary>
        private static void PlaceRow(
            Label label, TechTrackBar bar, Label value, int left, int width, int valueWidth)
        {
            const int labelGap = 8;
            const int valueGap = 6;

            int labelWidth = MeasureLabel(label);
            label.SetBounds(left, label.Top, labelWidth, label.Height);

            int barLeft = left + labelWidth + labelGap;
            int barWidth = width - labelWidth - labelGap - valueWidth - valueGap;

            bar.SetBounds(barLeft, bar.Top, Math.Max(12, barWidth), bar.Height);
            value.SetBounds(left + width - valueWidth, value.Top, valueWidth, value.Height);
        }

        /// <summary>
        /// One label / slider / nudge-pair row for the view block. The two small buttons take
        /// the place the number label had; their tops and heights stay as designed.
        /// </summary>
        private static void PlaceViewRow(
            Label label, TechTrackBar bar, Button minus, Button plus, int left, int width)
        {
            const int labelGap = 8;
            const int nudgeZone = 48;
            const int valueGap = 6;
            const int buttonWidth = 22;
            const int buttonGap = 4;

            int labelWidth = MeasureLabel(label);
            label.SetBounds(left, label.Top, labelWidth, label.Height);

            int barLeft = left + labelWidth + labelGap;
            int barWidth = width - labelWidth - labelGap - nudgeZone - valueGap;

            bar.SetBounds(barLeft, bar.Top, Math.Max(12, barWidth), bar.Height);
            plus.SetBounds(left + width - buttonWidth, plus.Top, buttonWidth, plus.Height);
            minus.SetBounds(
                left + width - buttonWidth - buttonGap - buttonWidth,
                minus.Top, buttonWidth, minus.Height);
        }

        /// <summary>
        /// Keeps the IMAGE line inside the editor, whatever width the page is given, so a long
        /// picture name ellipsizes instead of running past the panel's edge.
        /// </summary>
        private void FitCaption()
        {
            // The constructor sizes the control before its children exist.
            if (lblImageSection is null)
            {
                return;
            }

            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
            {
                return;
            }

            lblImageSection.Width = Math.Max(40, ClientSize.Width - lblImageSection.Left - 10);
        }

        private void Panel_ImageChanged(object? sender, EventArgs e) => SyncFromPanel();

        private void Panel_EditorStateChanged(object? sender, EventArgs e) => SyncFromPanel();

        /// <summary>A direct Properties-window write, or any other outside change, re-reads them all.</summary>
        private void Panel_ImageSettingsChanged(object? sender, EventArgs e) => SyncFromPanel();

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
        // ACTIONS
        // =========================================================

        private void BrowseButton_Click(object? sender, EventArgs e) => BrowseImage();

        private void UseImageButton_Click(object? sender, EventArgs e) => UseLoadedImage();

        private void ClearImageButton_Click(object? sender, EventArgs e) => RemoveImage();

        private void RotateLeftButton_Click(object? sender, EventArgs e)
        {
            if (HasPicture()) Apply("ImageRotation", panel => panel.RotateImageLeft());
        }

        private void RotateRightButton_Click(object? sender, EventArgs e)
        {
            if (HasPicture()) Apply("ImageRotation", panel => panel.RotateImageRight());
        }

        private void FlipHorizontalButton_Click(object? sender, EventArgs e)
        {
            if (HasPicture()) Apply("ImageMirror", panel => panel.FlipImageHorizontal());
        }

        private void FlipVerticalButton_Click(object? sender, EventArgs e)
        {
            if (HasPicture()) Apply("ImageMirror", panel => panel.FlipImageVertical());
        }

        private void ResetOrientationButton_Click(object? sender, EventArgs e)
        {
            if (_panel is { SourceImage: not null, HasImageOrientation: true })
            {
                Apply("ImageRotation", panel => panel.ResetImageOrientation());
            }
        }

        /// <summary>True while the bound panel has a picture the verbs can act on.</summary>
        private bool HasPicture() => _panel?.SourceImage is not null;

        private void ResetButton_Click(object? sender, EventArgs e) => ResetSliders();

        private void Contrast_ValueChanged(object? sender, EventArgs e)
        {
            contrastValue.Text = _contrast.Value.ToString();
            Apply("ImageContrast", panel => panel.ImageContrast = _contrast.Value);
        }

        private void Saturation_ValueChanged(object? sender, EventArgs e)
        {
            saturationValue.Text = _saturation.Value.ToString();
            Apply("ImageSaturation", panel => panel.ImageSaturation = _saturation.Value);
        }

        private void Sharpen_ValueChanged(object? sender, EventArgs e)
        {
            sharpenValue.Text = _sharpen.Value.ToString();
            Apply("ImageSharpen", panel => panel.ImageSharpen = _sharpen.Value);
        }

        private void Blur_ValueChanged(object? sender, EventArgs e)
        {
            blurValue.Text = _blur.Value.ToString();
            Apply("ImageBlur", panel => panel.ImageBlur = _blur.Value);
        }

        private void PanX_ValueChanged(object? sender, EventArgs e)
        {
            Apply("ImagePanX", panel => panel.ImagePanX = _panX.Value * 2);
        }

        private void PanY_ValueChanged(object? sender, EventArgs e)
        {
            Apply("ImagePanY", panel => panel.ImagePanY = _panY.Value * 2);
        }

        private void PanXOutButton_Click(object? sender, EventArgs e) => Nudge(_panX, -2);

        private void PanXInButton_Click(object? sender, EventArgs e) => Nudge(_panX, 2);

        private void PanYOutButton_Click(object? sender, EventArgs e) => Nudge(_panY, -2);

        private void PanYInButton_Click(object? sender, EventArgs e) => Nudge(_panY, 2);

        /// <summary>Steps a view slider, which carries the change to the panel as usual.</summary>
        private void Nudge(TechTrackBar bar, int step)
        {
            if (_syncing || !HasPicture())
            {
                return;
            }

            SetBar(bar, bar.Value + step);
        }

        /// <summary>
        /// Opens <see cref="ImageBrowserForm"/> over the folder of the current picture and loads
        /// what was picked. It is the project's own window rather than <see cref="OpenFileDialog"/>,
        /// because the OS dialog hangs the out-of-process designer this control is edited in.
        /// </summary>
        private bool _browserOpen;

        private async void BrowseImage()
        {
            // A modal dialog would nest a second message loop inside DesignToolsServer and hang
            // the designer, so the browser is modeless and reports back through FormClosed.
            if (_browserOpen)
            {
                return;
            }

            _browserOpen = true;

            try
            {
                string? startFolder = null;

                if (_panel?.SourceImagePath is { Length: > 0 } current && File.Exists(current))
                {
                    startFolder = Path.GetDirectoryName(current);
                }

                using var browser = new ImageBrowserForm(startFolder);

                // The designer can open windows behind its own surface, so only lift it there.
                browser.TopMost = _panel?.IsDesignSurface == true;

                Form? owner = _panel?.FindForm() ?? FindForm();
                var closed = new TaskCompletionSource();
                browser.FormClosed += (_, _) => closed.TrySetResult();

                if (owner is null)
                {
                    browser.Show();
                }
                else
                {
                    browser.Show(owner);
                }

                await closed.Task;

                if (browser.DialogResult == DialogResult.OK && browser.SelectedImagePath is { Length: > 0 } path)
                {
                    LoadPickedImage(path);
                }
            }
            finally
            {
                _browserOpen = false;
            }
        }


        /// <summary>Loads the picked file onto the panel and switches the surface to it.</summary>
        private void LoadPickedImage(string path)
        {
            bool differentPicture = !string.Equals(
                _panel?.SourceImagePath, path, StringComparison.OrdinalIgnoreCase);

            try
            {
                if (_panel is { } panel)
                {
                    panel.ApplyDesignEdit("SourceImagePath", p =>
                    {
                        p.LoadImage(path);

                        // A freshly loaded picture is meant to be seen: switch the surface to it.
                        p.BackgroundStyle = ImagePanel.LBackgroundStyle.Image;

                        // A different picture starts from neutral settings, so the last image's
                        // brightness, zoom or pan never carries over. Re-picking the same file
                        // keeps the adjustments the user already made to it.
                        if (differentPicture)
                        {
                            ResetAdjustments(p);
                            p.ResetImageOrientation();
                        }
                    });
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    this,
                    $"That file could not be loaded as an image.\n\n{error.Message}",
                    "Load Image",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            SyncFromPanel();
        }

        /// <summary>Switches the surface to the picture already loaded.</summary>
        private void UseLoadedImage()
        {
            if (_panel is { SourceImage: not null } panel)
            {
                panel.ApplyDesignEdit("BackgroundStyle", p =>
                    p.BackgroundStyle = ImagePanel.LBackgroundStyle.Image);
                SyncFromPanel();
            }
        }

        /// <summary>
        /// Drops the loaded picture as an edit, so removal is undoable and the designer is told
        /// that the serialized <see cref="ImagePanel.SourceImagePath"/> changed - the same path
        /// a browsed picture takes.
        /// </summary>
        private void RemoveImage()
        {
            if (_panel is not { } panel ||
                (panel.SourceImage is null && string.IsNullOrEmpty(panel.SourceImagePath)))
            {
                return;
            }

            panel.ApplyDesignEdit("SourceImagePath", p => p.ClearImage());
            SyncFromPanel();
        }

        /// <summary>
        /// A double click on one slider returns only that slider to neutral. It goes through the
        /// slider's own ValueChanged, so the property, its number and the verbs all follow, and
        /// the write is still undoable like a drag.
        /// </summary>
        private void PictureBar_DoubleClick(object? sender, EventArgs e)
        {
            if (sender is not TechTrackBar bar)
            {
                return;
            }

            // Every picture slider rests at zero.
            SetBar(bar, 0);
        }

        /// <summary>The eight picture settings at their neutral values.</summary>
        private static void ResetAdjustments(ImagePanel panel)
        {
            panel.ImageBrightness = 0;
            panel.ImageContrast = 0;
            panel.ImageSaturation = 0;
            panel.ImageSharpen = 0;
            panel.ImageBlur = 0;
            panel.ImageZoom = 100;
            panel.ImagePanX = 0;
            panel.ImagePanY = 0;
        }

        /// <summary>Puts every slider back to its neutral value.</summary>
        private void ResetSliders()
        {
            // The button stays Enabled so its label stays readable; the guard does the work
            // a disabled state used to.
            if (_panel is not { } target || !HasAdjustments(target))
            {
                return;
            }

            _syncing = true;

            try
            {
                SetBar(_brightness, 0);
                SetBar(_contrast, 0);
                SetBar(_saturation, 0);
                SetBar(_sharpen, 0);
                SetBar(_blur, 0);
                SetBar(_panX, 0);
                SetBar(_panY, 0);
            }
            finally
            {
                _syncing = false;
            }

            if (_panel is { } panel)
            {
                panel.ApplyDesignEdit("ImageBrightness", ResetAdjustments);
            }

            // Everything is neutral again, so Reset has nothing left to do.
            UpdateAvailability();
        }

        /// <summary>
        /// Every picture-side slider only means something once there is a picture, so they are
        /// disabled while the surface has none. The stored values are left alone so they come
        /// back with the picture.
        /// </summary>
        private void UpdateAvailability()
        {
            ImagePanel? panel = _panel;
            bool hasPicture = panel?.SourceImage is not null;

            foreach (Label label in new[] { _caption, _valueLabel })
            {
                label.ForeColor = hasPicture ? Dim : Color.FromArgb(96, 108, 124);
            }

            foreach (TechTrackBar bar in new[]
            {
                _brightness, _contrast, _saturation, _sharpen, _blur, _panX, _panY
            })
            {
                bar.Enabled = hasPicture;
            }

            foreach (Button button in new[]
            {
                _panXOutButton, _panXInButton, _panYOutButton, _panYInButton,
                _rotateLeftButton, _rotateRightButton, _flipHorizontalButton, _flipVerticalButton
            })
            {
                SetButtonState(button, hasPicture);
            }

            UpdateCaption();

            // Each verb is live only when it would actually do something: Browse stays live, and
            // a removed picture leaves all three picture verbs unavailable. Buttons stay Enabled
            // - a disabled flat button ignores ForeColor and its text vanishes into the dark
            // theme - so "disabled" is the red text instead, and the click handlers guard.
            bool usingPicture = panel?.BackgroundStyle == ImagePanel.LBackgroundStyle.Image;

            SetButtonState(_useButton, hasPicture && !usingPicture);
            SetButtonState(_clearButton, hasPicture);
            SetButtonState(_resetButton, hasPicture && panel is not null && HasAdjustments(panel));

            // Orientation verbs only mean something once there is a picture; Reset wakes up
            // only while the picture sits away from the way it was loaded.
            SetButtonState(_resetOrientationButton,
                hasPicture && panel?.HasImageOrientation == true);
        }

        /// <summary>
        /// A button that cannot act right now stays clickable but turns the history red, so it
        /// reads as unavailable without its label disappearing into the background.
        /// </summary>
        private static void SetButtonState(Button button, bool ready)
        {
            button.Enabled = true;
            button.ForeColor = ready ? Fg : UnavailableText;
        }

        /// <summary>True when at least one of the eight picture settings is off its neutral value.</summary>
        private static bool HasAdjustments(ImagePanel panel) =>
            panel.ImageBrightness != 0 || panel.ImageContrast != 0 || panel.ImageSaturation != 0 ||
            panel.ImageSharpen != 0 || panel.ImageBlur != 0 || panel.ImageZoom != 100 ||
            panel.ImagePanX != 0 || panel.ImagePanY != 0;

        /// <summary>
        /// Names the picture on the IMAGE line: its file name and pixel size, or a clear message
        /// when there is none. The label ellipsizes, so a long name never runs over the editor.
        /// </summary>
        private void UpdateCaption()
        {
            FitCaption();

            if (_panel?.SourceImage is not { } picture)
            {
                lblImageSection.Text = "No picture loaded";
                return;
            }

            string name = _panel.SourceImagePath is { Length: > 0 } path
                ? Path.GetFileName(path)
                : "Loaded picture";

            lblImageSection.Text = $"IMAGE \u2014 {name} \u2014 {picture.Width} \u00d7 {picture.Height}";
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

                // Reset turns live as soon as an adjustment leaves its neutral value.
                UpdateAvailability();
            }
        }

        // =========================================================
        // SYNC
        // =========================================================

        private void Brightness_ValueChanged(object? sender, EventArgs e)
        {
            _valueLabel.Text = _brightness.Value.ToString();

            if (_syncing || _panel is not { } panel)
            {
                return;
            }

            // The picture's brightness, not the colours': that one lives in ColorsEditor.
            panel.ApplyDesignEdit("ImageBrightness", p => p.ImageBrightness = _brightness.Value);
            panel.Invalidate();
            UpdateAvailability();
        }

        private void SyncFromPanel()
        {
            _syncing = true;

            try
            {
                int brightness = _panel?.ImageBrightness ?? 0;
                _brightness.Value = brightness;
                _valueLabel.Text = brightness.ToString();

                SetBar(_contrast, _panel?.ImageContrast ?? 0);
                SetBar(_saturation, _panel?.ImageSaturation ?? 0);
                SetBar(_sharpen, _panel?.ImageSharpen ?? 0);
                SetBar(_blur, _panel?.ImageBlur ?? 0);
                SetBar(_panX, (_panel?.ImagePanX ?? 0) / 2);
                SetBar(_panY, (_panel?.ImagePanY ?? 0) / 2);
            }
            finally
            {
                _syncing = false;
            }

            UpdateAvailability();
        }

        private static void SetBar(TechTrackBar bar, int value) => bar.Value = value;

    }
}
