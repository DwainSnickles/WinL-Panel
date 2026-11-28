#nullable enable

using Microsoft.DotNet.DesignTools.Designers;
using Microsoft.DotNet.DesignTools.Designers.Behaviors;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace WinL
{
    partial class ImagePanel
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer? components = null;

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            editorMaster = new EditorMaster();
            SuspendLayout();
            // 
            // editorMaster
            // 
            editorMaster.Location = new Point(163, 112);
            editorMaster.Name = "editorMaster";
            editorMaster.Size = new Size(634, 435);
            editorMaster.TabIndex = 1;
            editorMaster.Visible = false;
            // 
            // ImagePanel
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(editorMaster);
            Name = "ImagePanel";
            Size = new Size(787, 456);
            ResumeLayout(false);
        }

        #endregion

        private EditorMaster editorMaster = null!;
    }

    /// <summary>
    /// Design-time support for <see cref="ImagePanel"/>. Adds an adorner layer with the
    /// draggable A-H geometry handles and the movable Brightness tool. Nothing here is a
    /// real control, so the tools can never be deleted, renamed or serialized into a form.
    /// </summary>
    public partial class ImagePanelDesigner : ParentControlDesigner
    {
        private Adorner? _adorner;

        public override void Initialize(IComponent component)
        {
            base.Initialize(component);

            if (BehaviorService == null)
            {
                return;
            }

            var panel = (ImagePanel)Control;
            panel.DesignAppearanceChanged += Panel_DesignAppearanceChanged;

            _adorner = new Adorner();
            BehaviorService.Adorners.Add(_adorner);

            // Added first so the A-H handle glyphs stay on top of the master panel's drag
            // surface where the two overlap.
            _adorner.Glyphs.Add(new EditorMasterGlyph(BehaviorService, panel));

            foreach ((ImagePanel.DragHandle handle, string _, Point position) in panel.HandlePoints())
            {
                _adorner.Glyphs.Add(
                    new ImagePanelHandleGlyph(BehaviorService, panel, handle, position));
            }

        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (Control is ImagePanel panel)
                    panel.DesignAppearanceChanged -= Panel_DesignAppearanceChanged;

                if (_adorner != null && BehaviorService != null)
                {
                    BehaviorService.Adorners.Remove(_adorner);
                    _adorner = null;
                }
            }

            base.Dispose(disposing);
        }

        private void Panel_DesignAppearanceChanged(object? sender, EventArgs e)
        {
            BehaviorService?.Invalidate();
        }

        internal sealed class ImagePanelHandleGlyph : Glyph
        {
            private readonly BehaviorService _behaviorService;
            private readonly ImagePanel _control;
            private readonly ImagePanel.DragHandle _handle;
            private readonly Point _fallbackPosition;

            private const int GlyphSize = 14;

            public ImagePanelHandleGlyph(
                BehaviorService behaviorService,
                ImagePanel control,
                ImagePanel.DragHandle handle,
                Point position) : base(new ImagePanelHandleBehavior(behaviorService, control, handle))
            {
                _behaviorService = behaviorService;
                _control = control;
                _handle = handle;
                _fallbackPosition = position;
            }

            /// <summary>
            /// The badge's live position. HandlePoints() is recomputed from the control's
            /// current geometry, so the glyph hit-rect tracks the painted badge even after
            /// resizes or property changes that happened after the designer initialized.
            /// </summary>
            private Point CurrentPosition
            {
                get
                {
                    foreach (var point in _control.HandlePoints())
                    {
                        if (point.Handle == _handle)
                        {
                            return point.Position;
                        }
                    }

                    return _fallbackPosition;
                }
            }

            public override Rectangle Bounds
            {
                get
                {
                    Point origin = _behaviorService.ControlToAdornerWindow(_control);
                    Point position = CurrentPosition;

                    return new Rectangle(
                        origin.X + position.X - GlyphSize / 2,
                        origin.Y + position.Y - GlyphSize / 2,
                        GlyphSize,
                        GlyphSize);
                }
            }

            public override Cursor? GetHitTest(Point point)
            {
                if (!Bounds.Contains(point))
                {
                    return null;
                }

                return ImagePanel.CursorFor(_handle);
            }

            public override void Paint(PaintEventArgs e)
            {
                // The badge is a 9x9 square centred on the handle position; Bounds is the
                // larger 14x14 hit rect centred on the same point.
                string label = string.Empty;

                foreach (var point in _control.HandlePoints())
                {
                    if (point.Handle == _handle)
                    {
                        label = point.Label;
                        break;
                    }
                }

                var box = new Rectangle(Bounds.X + 2, Bounds.Y + 2, 9, 9);

                using var fill = new SolidBrush(Color.FromArgb(215, 16, 20, 28));
                using var border = new Pen(Color.FromArgb(235, 120, 190, 255));
                using var text = new SolidBrush(Color.FromArgb(240, 226, 240, 255));
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                e.Graphics.FillRectangle(fill, box);
                e.Graphics.DrawRectangle(border, box);
                e.Graphics.DrawString(label, ImagePanel.LabelFont, text, box, format);
            }
        }

        internal sealed class ImagePanelHandleBehavior : Behavior
        {
            private readonly BehaviorService _behaviorService;
            private readonly ImagePanel _control;
            private readonly ImagePanel.DragHandle _handle;

            private Point _lastPoint;

            public ImagePanelHandleBehavior(
                BehaviorService behaviorService,
                ImagePanel control,
                ImagePanel.DragHandle handle)
            {
                _behaviorService = behaviorService;
                _control = control;
                _handle = handle;
            }

            public override bool OnMouseDown(Glyph g, MouseButtons button, Point mouseLoc)
            {
                if (button != MouseButtons.Left)
                {
                    return false;
                }

                _lastPoint = ToControlPoint(mouseLoc);
                _behaviorService.PushCaptureBehavior(this);

                return true;
            }

            public override bool OnMouseMove(Glyph g, MouseButtons button, Point mouseLoc)
            {
                if (button == MouseButtons.None)
                {
                    return false;
                }

                Point current = ToControlPoint(mouseLoc);

                int dx = current.X - _lastPoint.X;
                int dy = current.Y - _lastPoint.Y;

                if (dx != 0 || dy != 0)
                {
                    _control.Drag(_handle, dx, dy);
                    _lastPoint = current;
                    _behaviorService.Invalidate();
                }

                return true;
            }

            public override bool OnMouseUp(Glyph? glyph, MouseButtons button, Point adornerCoordinates)
            {
                _behaviorService.PopBehavior(this);
                return true;
            }

            private Point ToControlPoint(Point point)
            {
                Point screen = _behaviorService.AdornerWindowPointToScreen(point);
                return _control.PointToClient(screen);
            }
        }


    }
}