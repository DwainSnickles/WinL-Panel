using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// The design-time master editing surface hosted inside <see cref="ImagePanel"/>: the
    /// header with the background-style radios, undo/redo and the collapse buttons, the body
    /// that swaps between <see cref="ColorsEditor"/> and <see cref="ImagesEditor"/>, the scroll
    /// bar and the collapsed-state restore button. It is a real child control, so on its own
    /// design view every control in it can be selected and edited; at runtime the panel hides
    /// it, exactly as the master panel was hidden before the extraction.
    /// </summary>
    [ToolboxItem(false)]
    public sealed partial class EditorMaster : UserControl
    {
        /// <summary>The ImagePanel being edited; assigned by the panel when it hosts this control.</summary>
        internal ImagePanel? Host { get; private set; }

        /// <summary>
        /// Raised when a header control is added, removed or laid out, so the host can
        /// re-measure the minimum width its top strip needs.
        /// </summary>
        internal event EventHandler? HeaderContentChanged;

        /// <summary>Binds this master to its host panel and its two editors.</summary>
        internal void AttachTo(ImagePanel host)
        {
            Host = host;
            colorsEditor.TargetPanel = host;
            imagesEditor.TargetPanel = host;
        }

        public EditorMaster()
        {
            InitializeComponent();

            // Captured before anything lays the header out, so the designed single row can be
            // restored exactly whenever there is room for it.
            CaptureMasterHeaderDesign();
            RegisterDesignerTools();

            // The minimum width is measured from these controls, so it has to be re-measured
            // when one is added, removed or resized.
            pnlTop.ControlAdded += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);
            pnlTop.ControlRemoved += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);
            pnlTop.Layout += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);
            pnlStyle.ControlAdded += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);
            pnlStyle.ControlRemoved += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);
            pnlStyle.Layout += (_, _) => HeaderContentChanged?.Invoke(this, EventArgs.Empty);

            ApplyStyleEditors();
            LayoutEditors();
        }

        // =========================================================
        // DESIGN-TIME MASTER PANEL
        // =========================================================

        private const int MasterCollapsedSize = 32;

        /// <summary>The master panel may never be shorter than this.</summary>
        private const int MasterMinimumHeight = 32;

        private static readonly Color MasterButtonBack = Color.FromArgb(30, 38, 52);
        private static readonly Color MasterButtonDisabledBack = Color.FromArgb(24, 30, 40);
        private static readonly Color MasterButtonDisabledText = Color.FromArgb(124, 140, 160);
        private static readonly Color MasterButtonEmptyText = Color.FromArgb(255, 92, 92);
        private static readonly Color MasterButtonBorder = Color.FromArgb(52, 66, 88);

        private const int MasterMargin = 10;

        /// <summary>The gap between Done and the fold button.</summary>
        private const int MasterHeaderGap = 8;

        /// <summary>The gap the appearance panel leaves under the L's top arm.</summary>
        internal const int MasterGap = 5;

        /// <summary>The margin the appearance panel keeps from the surface's edges.</summary>
        internal const int DesignEdgeMargin = 3;

        /// <summary>
        /// The controls this control ships inside the master panel. Only these are driven by
        /// <see cref="ImagePanelDesigner"/>; anything placed in the panel by hand stays with the
        /// design surface, so it can be selected, moved and edited like any other child control.
        /// </summary>
        private readonly HashSet<Control> _designerTools = new();

        /// <summary>True for a control of the master panel's own tool set.</summary>
        internal bool IsDesignerTool(Control control) => _designerTools.Contains(control);

        /// <summary>The widest single control in the header strip, for the host's minimum width.</summary>
        internal int HeaderItemWidth
        {
            get
            {
                int widest = 0;

                foreach (Control item in pnlTop.Controls)
                {
                    // The style row is a container that wraps its own items, so the row
                    // itself is not a control that must fit - each of its items is.
                    if (ReferenceEquals(item, pnlStyle))
                    {
                        foreach (Control styleItem in pnlStyle.Controls)
                        {
                            widest = Math.Max(widest, styleItem.Width);
                        }
                    }
                    else
                    {
                        widest = Math.Max(widest, item.Width);
                    }
                }

                return widest;
            }
        }

        private Rectangle _masterNoneBounds = Rectangle.Empty;
        private Size _masterRestoreSize = Size.Empty;

        /// <summary>
        /// The exact bounds of the master panel with rbNone checked. Whatever happens, checking
        /// None puts the panel back here - this rectangle is captured once and never recomputed.
        /// </summary>
        private Rectangle rbNoneChecked = Rectangle.Empty;
        private bool _noneCompressed;
        private bool _masterCollapsed;
        private int _masterScrollOffset;
        private bool _syncingScroll;
        private bool _syncingRadios;

        /// <summary>The header's height with everything on one row, including its padding.</summary>
        private int _singleRowHeaderHeight;

        /// <summary>True while the master panel is reduced to its 32 x 32 button.</summary>
        internal bool Collapsed => _masterCollapsed;

        /// <summary>True while this control sits on a design surface (its own view or a host's).</summary>
        private bool OnDesignSurface => Host?.IsDesignSurface ?? true;

        /// <summary>The host's width, or this control's own when it has no host yet.</summary>
        private int HostWidth => Host?.Width ?? Parent?.Width ?? Width;

        /// <summary>The host's height, or this control's own when it has no host yet.</summary>
        private int HostHeight => Host?.Height ?? Parent?.Height ?? Height;

        /// <summary>The style the host panel is showing; Colors when there is no host to ask.</summary>
        private ImagePanel.LBackgroundStyle CurrentStyle =>
            Host?.BackgroundStyle ?? ImagePanel.LBackgroundStyle.Colors;

        private void btnDone_Click(object? sender, EventArgs e) => Collapse(null);

        private void btnUndo_Click(object? sender, EventArgs e) => Host?.Undo();

        private void btnRedo_Click(object? sender, EventArgs e) => Host?.Redo();

        private void btnMasterRestore_Click(object? sender, EventArgs e) => Restore();

        /// <summary>
        /// Records this control's own interactive controls so the designer glyph can tell them
        /// apart from controls added to the panel afterwards.
        /// </summary>
        private void RegisterDesignerTools()
        {
            _designerTools.Clear();
            CollectDesignerTools(this);
        }

        private void CollectDesignerTools(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is Button or RadioButton or CheckBox or ComboBox or TextBoxBase or TrackBar
                    or BrightnessTrackBar or TechTrackBar or TechScrollBar)
                {
                    _designerTools.Add(child);
                }

                CollectDesignerTools(child);
            }
        }

        private void StyleRadio_CheckedChanged(object? sender, EventArgs e)
        {
            if (_syncingRadios)
            {
                return;
            }

            ImagePanel.LBackgroundStyle target = sender == rbNone ? ImagePanel.LBackgroundStyle.None
                : sender == rbColors ? ImagePanel.LBackgroundStyle.Colors
                : ImagePanel.LBackgroundStyle.Image;

            if (Host is null || target == CurrentStyle)
            {
                return;
            }

            Host.ApplyDesignEdit("BackgroundStyle", p => p.BackgroundStyle = target);
        }

        // The far-right button folds the whole panel away to itself, and opens it again.
        private void btnMasterInfo_Click(object? sender, EventArgs e)
        {
            if (_masterCollapsed)
            {
                Restore();
            }
            else
            {
                Collapse(Host?.PointToClient(btnMasterInfo.PointToScreen(Point.Empty)));
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutEditors();
            ApplyRegion();
        }

        /// <summary>Toggles the collapsed state from the Minimize button.</summary>
        internal void Toggle()
        {
            if (_masterCollapsed)
            {
                Restore();
            }
            else
            {
                Collapse(null);
            }
        }

        /// <summary>Reduces the master panel to a small draggable button on the right side.</summary>
        internal void Collapse() => Collapse(null);

        /// <summary>
        /// Folds the whole panel down to its 32 x 32 button. Passing the spot of the button that
        /// was clicked leaves that button exactly where the pointer left it; without one the
        /// button goes to the right edge, vertically centred.
        /// </summary>
        internal void Collapse(Point? anchor)
        {
            if (_masterCollapsed)
            {
                return;
            }

            // The size at the moment it folds away is the size it opens back to.
            _masterRestoreSize = Size;
            _masterCollapsed = true;

            pnlTop.Visible = false;
            pnlBody.Visible = false;
            vScrollMaster.Visible = false;
            pnlColors.Visible = false;
            pnlImages.Visible = false;
            btnMasterRestore.Visible = true;

            Size = new Size(MasterCollapsedSize, MasterCollapsedSize);

            // No anchor: park the folded button where the panel's header sits - the same
            // upper spot the None style leaves behind, not the middle of the right edge.
            Point home = HomeOrigin;

            Location = anchor is { } spot
                ? new Point(
                    Math.Clamp(spot.X, 0, Math.Max(0, HostWidth - MasterCollapsedSize)),
                    Math.Clamp(spot.Y, 0, Math.Max(0, HostHeight - MasterCollapsedSize)))
                : new Point(
                    Math.Clamp(home.X, 0, Math.Max(0, HostWidth - MasterCollapsedSize)),
                    Math.Clamp(home.Y, 0, Math.Max(0, HostHeight - MasterCollapsedSize)));

            Host?.RefreshDesignSurface();
        }

        /// <summary>Puts the master panel back where it was before it was collapsed.</summary>
        internal void Restore()
        {
            if (!_masterCollapsed)
            {
                return;
            }

            _masterCollapsed = false;

            // Always the default place, wherever the small button was dragged to.
            Location = HomeOrigin;

            if (_masterRestoreSize.Width > 0 && _masterRestoreSize.Height > 0)
            {
                // The width is the one it folded at, even when that is wider than the surface - the
                // panel is allowed to run past the edge, so folding must not shrink it.
                Size = new Size(
                    Math.Max(240, _masterRestoreSize.Width),
                    Math.Clamp(_masterRestoreSize.Height, MasterMinimumHeight, Math.Max(MasterMinimumHeight, HostHeight)));
            }

            // Remember this size, so folding and opening again is stable.
            if (!_noneCompressed)
            {
                _masterNoneBounds = Bounds;
            }

            btnMasterRestore.Visible = false;
            pnlTop.Visible = true;
            pnlBody.Visible = true;

            ApplyStyleEditors();
            LayoutEditors();
            Host?.RefreshDesignSurface();
        }

        /// <summary>
        /// Moves the minimized button. Only the minimized button can be moved: the open panel always
        /// goes back to <see cref="HomeOrigin"/>.
        /// </summary>
        internal void MoveTo(Point location)
        {
            if (!_masterCollapsed)
            {
                return;
            }

            Location = new Point(
                Math.Clamp(location.X, 0, Math.Max(0, HostWidth - Width)),
                Math.Clamp(location.Y, 0, Math.Max(0, HostHeight - Height)));

            Host?.RefreshDesignSurface();
        }

        /// <summary>
        /// The master panel's home: right of the L's bottom arm, ten pixels above the line under
        /// its top arm. This is the default location - the panel always sits here, whatever else
        /// happens, and only the minimized button can be moved.
        /// </summary>
        private Point HomeOrigin => new Point(
            Math.Max(0, (Host?.SideArmWidth ?? 0) + MasterGap),
            Math.Max(0, (Host?.TopArmHeight ?? 0) + MasterGap));

        /// <summary>
        /// Places and sizes the master panel in the L's empty notch: right of the vertical arm,
        /// under the top arm, and inset from the control's right and bottom edges. Because it is
        /// recomputed from the shape, dragging D or F (or resizing the control) resizes the panel
        /// with the surface instead of leaving it stranded.
        /// </summary>
        internal void FitToSurface()
        {
            if (_masterCollapsed || Host is null || HostWidth <= 0 || HostHeight <= 0)
            {
                return;
            }

            const int margin = DesignEdgeMargin;
            const int minimumHeight = 160;

            Point home = HomeOrigin;
            int left = home.X;
            int top = home.Y;

            // The panel never runs past the surface that shows it: a wider panel is clipped by
            // the control's edge, which is how header controls used to vanish at small widths.
            int width = Math.Max(1, HostWidth - left - margin);

            int height = Math.Max(minimumHeight, HostHeight - top - margin);

            if (top + height > HostHeight)
            {
                top = Math.Max(0, HostHeight - height - margin);
            }

            var target = new Rectangle(left, top, width, height);

            if (_noneCompressed)
            {
                // None keeps the panel as its header bar only, but the bar still rides the
                // notch: D moves it down with the top arm and F resizes it with the side arm.
                int barHeight = Math.Max(MasterMinimumHeight, pnlTop?.Height ?? MasterMinimumHeight);
                var bar = new Rectangle(left, top, width, barHeight);

                Bounds = bar;
                rbNoneChecked = bar;

                // The full fitted size is what the panel opens back to on Colors or Image.
                _masterNoneBounds = target;
                return;
            }

            Bounds = target;

            // While a page is open this is the size None will shrink back to and then restore.
            _masterNoneBounds = Bounds;
        }

        /// <summary>
        /// Rounds the panel's upper-left corner to match the L's inside radius, so it reads as
        /// part of the shape instead of a square card dropped into the notch.
        /// </summary>
        private void ApplyRegion()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            var bounds = new Rectangle(0, 0, Width, Height);
            int radius = Math.Clamp(Host?.InsideCornerRadius ?? 0, 0, Math.Min(bounds.Width, bounds.Height) / 2);

            Region? previous = Region;
            var path = new GraphicsPath();

            if (radius <= 0)
            {
                path.AddRectangle(bounds);
            }
            else
            {
                int diameter = radius * 2;

                path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                path.AddLine(bounds.X + radius, bounds.Y, bounds.Right, bounds.Y);
                path.AddLine(bounds.Right, bounds.Y, bounds.Right, bounds.Bottom);
                path.AddLine(bounds.Right, bounds.Bottom, bounds.X, bounds.Bottom);
                path.AddLine(bounds.X, bounds.Bottom, bounds.X, bounds.Y + radius);
                path.CloseFigure();
            }

            Region = new Region(path);
            path.Dispose();
            previous?.Dispose();
        }

        /// <summary>
        /// Shows only the editor that belongs to the selected style. None leaves both hidden so
        /// the L keeps its plain BackColor.
        /// </summary>
        internal void ApplyStyleEditors()
        {
            bool editable = !_masterCollapsed;

            // One page per style: Colors shows the colours editor, Image the images editor, and
            // None shows neither - the master panel is then just its header.
            bool colors = CurrentStyle == ImagePanel.LBackgroundStyle.Colors;

            pnlColors.Visible = editable && colors;
            pnlImages.Visible = editable && CurrentStyle == ImagePanel.LBackgroundStyle.Image;
            MinimumSize = new Size(MinimumSize.Width, MasterMinimumHeight);

            ApplyNoStyleHeaderOnly();

            // The header names the page on show, so it is always clear which editor is open.
            if (lblMasterTitle is not null)
            {
                lblMasterTitle.Text = pnlColors.Visible ? "COLOR PANEL"
                    : pnlImages.Visible ? "IMAGE PANEL"
                    : "MAIN PANEL";
            }
        }

        /// <summary>
        /// With no page open (the None style) the master panel shows only its header. The size it
        /// had is remembered, so switching back to Colors or Image brings the panel straight back
        /// as it was, and the panel is never shorter than <see cref="MasterMinimumHeight"/>.
        /// </summary>
        private void ApplyNoStyleHeaderOnly()
        {
            if (pnlTop is null || pnlBody is null || vScrollMaster is null || _masterCollapsed)
            {
                return;
            }

            // The style, not the panels' Visible flag: a hidden body makes its children read as
            // not visible, which would keep the panel closed for ever.
            bool pageOpen = CurrentStyle != ImagePanel.LBackgroundStyle.None;

            if (!pageOpen)
            {
                if (!_noneCompressed)
                {
                    _masterNoneBounds = Bounds;
                    _noneCompressed = true;
                }

                pnlBody.Visible = false;
                vScrollMaster.Visible = false;

                if (rbNoneChecked == Rectangle.Empty)
                {
                    // rbNoneChecked: where the panel sits the first time None is checked. This is
                    // the reference the panel is held to for ever after.
                    Height = Math.Max(MasterMinimumHeight, pnlTop.Height);
                    rbNoneChecked = Bounds;
                }
                else
                {
                    Bounds = rbNoneChecked;
                }

                return;
            }

            if (!_noneCompressed)
            {
                return;
            }

            _noneCompressed = false;
            pnlBody.Visible = true;

            int remembered = _masterNoneBounds.Height;

            if (rbNoneChecked != Rectangle.Empty)
            {
                // The spot and width are the ones rbNone left behind; only the height opens
                // up to the page's own size, so the panel never jumps across the surface.
                int openHeight = remembered > MasterMinimumHeight
                    ? Math.Clamp(remembered, MasterMinimumHeight, Math.Max(MasterMinimumHeight, HostHeight))
                    : Math.Max(MasterMinimumHeight, HostHeight - rbNoneChecked.Y - 3);

                Bounds = new Rectangle(
                    rbNoneChecked.X,
                    rbNoneChecked.Y,
                    rbNoneChecked.Width,
                    openHeight);

                // While a page is open this is the size None will shrink back to and then restore.
                _masterNoneBounds = Bounds;
            }
            else
            {
                // No rbNone spot recorded yet: fall back to fitting the notch, so the header
                // row is always inside the panel.
                FitToSurface();

                if (remembered > MasterMinimumHeight)
                {
                    Height = Math.Clamp(
                        remembered,
                        MasterMinimumHeight,
                        Math.Max(MasterMinimumHeight, HostHeight));
                }
            }

            LayoutEditors();
        }

        // =========================================================
        // RESPONSIVE HEADER
        // =========================================================

        internal const int HeaderPadLeft = 14;
        private const int HeaderPadRight = 4;
        private const int HeaderPadTop = 8;
        private const int HeaderPadBottom = 4;
        private const int HeaderColumnGap = 12;
        private const int HeaderRowGap = 6;
        private const int StyleColumnGap = 10;
        private const int StyleRowGap = 4;

        private readonly List<Control> _styleRowItems = new();
        private readonly List<(Control Control, Rectangle Bounds)> _styleRowDesign = new();
        private Size _styleRowDesignSize;

        /// <summary>Guards the master layout against the re-entry its own re-fit can cause.</summary>
        private bool _layingOutMaster;

        /// <summary>
        /// Remembers the header as the designer drew it. The single row is restored from these
        /// bounds whenever the panel is wide enough, so wrapping never alters the normal look.
        /// </summary>
        private void CaptureMasterHeaderDesign()
        {
            _styleRowItems.Clear();
            _styleRowItems.AddRange(new Control[] { lblBackgroundStyle, rbNone, rbColors, rbImage, btnUndo, btnRedo });

            _styleRowDesign.Clear();

            foreach (Control item in _styleRowItems)
            {
                _styleRowDesign.Add((item, item.Bounds));
            }

            _styleRowDesignSize = pnlStyle.Size;

            _singleRowHeaderHeight = HeaderPadTop + Math.Max(
                Math.Max(lblMasterTitle.Height, btnDone.Height),
                _styleRowDesignSize.Height) + HeaderPadBottom;
        }

        /// <summary>
        /// Lays the header out in as many rows as the width needs, then grows it to fit them.
        /// The title and the Done/fold buttons hold the first row; the background-style row
        /// moves below them when it no longer fits beside them, and wraps its own items across
        /// further rows when even a full line is not enough. Nothing is hidden or clipped.
        /// </summary>
        private void LayoutHeader()
        {
            if (pnlTop is null || pnlStyle is null || lblMasterTitle is null || btnDone is null ||
                btnMasterInfo is null || _styleRowDesignSize.IsEmpty)
            {
                return;
            }

            // The style row is positioned by hand from here on, so it must not resize itself.
            pnlStyle.AutoSize = false;

            // Measured against the panel, not the docked strip: the strip's width is applied by
            // the dock layout, which runs after the size event that asks for this layout.
            int width = Math.Max(1, ClientSize.Width);
            int foldLeft = Math.Max(HeaderPadLeft, width - HeaderPadRight - btnMasterInfo.Width);
            int doneLeft = Math.Max(HeaderPadLeft, foldLeft - MasterHeaderGap - btnDone.Width);
            int buttonsHeight = Math.Max(btnDone.Height, btnMasterInfo.Height);
            int styleLeft = HeaderPadLeft + lblMasterTitle.Width + HeaderColumnGap;

            bool buttonsOwnRow =
                HeaderPadLeft + lblMasterTitle.Width + HeaderColumnGap + btnDone.Width +
                MasterHeaderGap + btnMasterInfo.Width + HeaderPadRight > width;

            // The designed row fits as soon as it no longer runs into Done: the space the two
            // share is the whole test, so widening back to a width that holds it puts the row
            // back on the title's line instead of leaving it wrapped.
            bool styleInline = !buttonsOwnRow &&
                styleLeft + _styleRowDesignSize.Width <= doneLeft;

            int firstRowHeight = Math.Max(lblMasterTitle.Height, buttonsHeight);

            if (styleInline)
            {
                firstRowHeight = Math.Max(firstRowHeight, _styleRowDesignSize.Height);
            }

            int rowTop = HeaderPadTop;

            lblMasterTitle.Left = HeaderPadLeft;
            lblMasterTitle.Top = rowTop + ((firstRowHeight - lblMasterTitle.Height) / 2);

            if (!buttonsOwnRow)
            {
                btnMasterInfo.Location = new Point(
                    foldLeft,
                    rowTop + ((firstRowHeight - btnMasterInfo.Height) / 2));

                btnDone.Location = new Point(
                    doneLeft,
                    rowTop + ((firstRowHeight - btnDone.Height) / 2));
            }

            rowTop += firstRowHeight + HeaderRowGap;

            if (buttonsOwnRow)
            {
                // Too narrow for title and buttons together: the buttons take their own row,
                // still right-aligned, so neither is ever pushed out of sight.
                btnMasterInfo.Location = new Point(
                    foldLeft,
                    rowTop + ((buttonsHeight - btnMasterInfo.Height) / 2));

                btnDone.Location = new Point(
                    doneLeft,
                    rowTop + ((buttonsHeight - btnDone.Height) / 2));

                rowTop += buttonsHeight + HeaderRowGap;
            }

            if (styleInline)
            {
                // Put the designed single row back exactly, centred on the title's line.
                RestoreStyleRowDesign();

                pnlStyle.Bounds = new Rectangle(
                    styleLeft,
                    HeaderPadTop + ((firstRowHeight - _styleRowDesignSize.Height) / 2),
                    _styleRowDesignSize.Width,
                    _styleRowDesignSize.Height);

                rowTop = HeaderPadTop + firstRowHeight;
            }
            else
            {
                // Not enough width beside the title: the style row drops to its own line and,
                // if it still does not fit, wraps across as many lines as it needs.
                Size styleSize = LayoutWrappedStyleRow(Math.Max(1, width - (HeaderPadLeft * 2)));

                pnlStyle.Bounds = new Rectangle(HeaderPadLeft, rowTop, styleSize.Width, styleSize.Height);

                rowTop += styleSize.Height;
            }

            int headerHeight = rowTop + HeaderPadBottom;

            if (pnlTop.Height != headerHeight)
            {
                pnlTop.Height = headerHeight;
            }

            // Design surface only: every row the strip gained is added to the L's top section,
            // so the surface grows with its top panel. Widening the panel removes rows and the
            // arm returns to the height that was designed. With no host there is no L to grow.
            int extra = Host is not null && OnDesignSurface
                ? Math.Max(0, headerHeight - _singleRowHeaderHeight)
                : 0;

            // Never grow the arm so far that the strip would no longer fit beneath it.
            extra = Math.Min(extra, Math.Max(0, HostHeight - (Host?.DesignedTopHeight ?? 0) - MasterGap - 3 - headerHeight));

            if (Host is not null && Host.HeaderExtraHeight != extra)
            {
                Host.SetHeaderExtraHeight(extra);

                // The shape and this panel's home both moved: re-fit them.
                FitToSurface();
            }
        }

        /// <summary>Puts the style row back exactly as the designer laid it out.</summary>
        private void RestoreStyleRowDesign()
        {
            foreach ((Control control, Rectangle bounds) in _styleRowDesign)
            {
                control.Bounds = bounds;
            }

            pnlStyle.Size = _styleRowDesignSize;
        }

        /// <summary>
        /// Flows the style row's own controls across as many lines as the width needs, and
        /// returns the size that holds all of them. Used only when the designed single row
        /// cannot fit, so the usual layout is never disturbed.
        /// </summary>
        private Size LayoutWrappedStyleRow(int availableWidth)
        {
            var rows = new List<List<Control>>();
            var current = new List<Control>();
            int lineWidth = 0;

            foreach (Control item in _styleRowItems)
            {
                if (current.Count > 0 && lineWidth + StyleColumnGap + item.Width > availableWidth)
                {
                    rows.Add(current);
                    current = new List<Control>();
                    lineWidth = 0;
                }

                lineWidth += (current.Count == 0 ? 0 : StyleColumnGap) + item.Width;
                current.Add(item);
            }

            if (current.Count > 0)
            {
                rows.Add(current);
            }

            int top = 0;
            int widest = 0;

            foreach (List<Control> row in rows)
            {
                int rowHeight = 0;

                foreach (Control item in row)
                {
                    rowHeight = Math.Max(rowHeight, item.Height);
                }

                int left = 0;

                foreach (Control item in row)
                {
                    item.Location = new Point(left, top + ((rowHeight - item.Height) / 2));
                    left += item.Width + StyleColumnGap;
                }

                widest = Math.Max(widest, left - StyleColumnGap);
                top += rowHeight + StyleRowGap;
            }

            return new Size(Math.Max(1, widest), Math.Max(1, top - StyleRowGap));
        }

        /// <summary>
        /// Sizes the editor body under the fixed header and, when the Colors editor is taller
        /// than the body, scrolls it under a themed scroll bar pinned to the panel's right edge.
        /// The header and the scroll bar never scroll.
        /// </summary>
        internal void LayoutEditors()
        {
            if (_layingOutMaster || pnlTop is null || pnlBody is null ||
                pnlColors is null || pnlImages is null || colorsEditor is null ||
                vScrollMaster is null || _masterCollapsed)
            {
                return;
            }

            _layingOutMaster = true;

            try
            {
                LayoutEditorsCore();
            }
            finally
            {
                _layingOutMaster = false;
            }
        }

        private void LayoutEditorsCore()
        {
            // If a header control has outgrown the panel, give it the room before laying the
            // strip out; the resize re-fits the shape, so nothing is left clipped.
            Host?.EnsureDesignMinimumWidth();

            const int margin = MasterMargin;

            // The header wraps into as many rows as the width needs, so nothing in it can be
            // pushed past the panel's edge.
            LayoutHeader();

            // With no page open the panel is its header alone, so it has to stay tall enough
            // for however many rows that header just needed.
            if (_noneCompressed)
            {
                int barHeight = Math.Max(MasterMinimumHeight, pnlTop.Height);

                if (Height != barHeight)
                {
                    Height = barHeight;
                }

                rbNoneChecked = Bounds;
            }

            // The body starts under the header, whatever height it ended up needing. Setting
            // the bounds directly keeps that true regardless of how WinForms docks the children.
            int bodyTop = pnlTop.Height;
            pnlBody.SetBounds(
                0,
                bodyTop,
                ClientSize.Width,
                Math.Max(60, ClientSize.Height - bodyTop));

            int needed = ColorsEditor.PreferredEditorHeight + margin;
            int bodyHeight = pnlBody.Height;

            // Only the colours page scrolls, so there is no scroll bar while another page is up.
            bool overflows = pnlColors.Visible && needed > bodyHeight;

            if (vScrollMaster.Visible != overflows)
            {
                vScrollMaster.Visible = overflows;
            }

            int scrollWidth = overflows ? vScrollMaster.Width + 4 : 0;

            vScrollMaster.SetBounds(
                Math.Max(0, ClientSize.Width - vScrollMaster.Width - 6),
                pnlTop.Height + 6,
                vScrollMaster.Width,
                Math.Max(40, ClientSize.Height - pnlTop.Height - 16));

            int maxScroll = Math.Max(0, needed - bodyHeight);

            _syncingScroll = true;

            try
            {
                vScrollMaster.Minimum = 0;
                vScrollMaster.Maximum = maxScroll;
                vScrollMaster.LargeChange = Math.Max(16, bodyHeight / 2);
                _masterScrollOffset = Math.Clamp(_masterScrollOffset, 0, maxScroll);
                vScrollMaster.Value = _masterScrollOffset;
            }
            finally
            {
                _syncingScroll = false;
            }

            int width = Math.Max(120, pnlBody.Width - (margin * 2) - scrollWidth);

            pnlImages.Bounds = new Rectangle(
                margin,
                margin,
                width,
                Math.Max(120, bodyHeight - (margin * 2)));

            pnlColors.Bounds = new Rectangle(
                margin,
                margin - _masterScrollOffset,
                width,
                Math.Max(bodyHeight - (margin * 2), needed));

            // The editor lives inside pnlColors, so it scrolls with the page and hides with it.
            colorsEditor.SetBounds(
                0,
                0,
                Math.Max(120, pnlColors.Width),
                ColorsEditor.PreferredEditorHeight);
        }

        /// <summary>Scrolls the Colors editor while the header and scroll bar stay put.</summary>
        private void vScrollMaster_ValueChanged(object? sender, EventArgs e)
        {
            if (_syncingScroll)
            {
                return;
            }

            _masterScrollOffset = vScrollMaster.Value;

            if (pnlColors is not null && !_masterCollapsed)
            {
                pnlColors.Top = MasterMargin - _masterScrollOffset;
            }
        }

        /// <summary>
        /// Pushes the host's undo/redo stack sizes into the header buttons: a lit glyph means
        /// there is history, a red one means the stack is empty.
        /// </summary>
        internal void RefreshHistoryButtons()
        {
            StyleHistoryButton(btnUndo, (Host?.UndoCount ?? 0) > 0);
            StyleHistoryButton(btnRedo, (Host?.RedoCount ?? 0) > 0);
        }

        /// <summary>Greys the button while its history is there, turns the glyph red while it is not.</summary>
        private static void StyleHistoryButton(Button button, bool hasHistory)
        {
            button.Enabled = true;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = MasterButtonBorder;
            button.BackColor = MasterButtonBack;
            button.ForeColor = hasHistory ? Color.White : MasterButtonEmptyText;
        }

        /// <summary>Pushes the host's background style into the radio row without re-entry.</summary>
        internal void SyncRadios()
        {
            if (rbNone is null)
            {
                return;
            }

            _syncingRadios = true;

            try
            {
                rbNone.Checked = CurrentStyle == ImagePanel.LBackgroundStyle.None;
                rbColors.Checked = CurrentStyle == ImagePanel.LBackgroundStyle.Colors;
                rbImage.Checked = CurrentStyle == ImagePanel.LBackgroundStyle.Image;
            }
            finally
            {
                _syncingRadios = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var outline = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));

            using var border = new Pen(Color.FromArgb(58, 76, 100));
            using var accent = new Pen(Color.FromArgb(0, 200, 255));

            e.Graphics.DrawRectangle(border, outline);
            e.Graphics.DrawLine(accent, 1, 1, Math.Max(1, Width - 2), 1);
        }
    }
}
