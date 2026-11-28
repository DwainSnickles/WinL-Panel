using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// Flat, fully owner-painted slider for the design-time Brightness editor. The stock
    /// <see cref="TrackBar"/> cannot be themed, so this keeps the same 0-100 value model while
    /// drawing a high-contrast groove, accent fill and glowing thumb that match the master panel.
    /// </summary>
    [ToolboxItem(false)]
    [DesignerCategory("Code")]
    public sealed class BrightnessTrackBar : Control
    {
        private const int Inset = 4;
        private const int TrackThickness = 6;
        private const int ThumbRadius = 8;

        private int _minimum;
        private int _maximum = 100;
        private int _value = 100;
        private bool _dragging;

        public BrightnessTrackBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.UserPaint |
                     ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.Transparent;
            ForeColor = Color.FromArgb(0, 200, 255);
            Size = new Size(280, 34);
            MinimumSize = new Size(120, 24);
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public event EventHandler? ValueChanged;

        [Category("Behavior")]
        [DefaultValue(0)]
        [Description("Lowest value the slider can reach.")]
        public int Minimum
        {
            get => _minimum;
            set
            {
                _minimum = Math.Min(value, _maximum);

                if (_value < _minimum)
                {
                    Value = _minimum;
                }

                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(100)]
        [Description("Highest value the slider can reach.")]
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(value, _minimum);

                if (_value > _maximum)
                {
                    Value = _maximum;
                }

                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(100)]
        [Description("Current slider value.")]
        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Clamp(value, _minimum, _maximum);

                if (clamped == _value)
                {
                    return;
                }

                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private float Fraction =>
            _maximum == _minimum ? 0f : (_value - _minimum) / (float)(_maximum - _minimum);

        private Rectangle TrackBounds()
        {
            int thickness = Math.Min(TrackThickness, Math.Max(2, Height - 2));
            int left = Inset + ThumbRadius;
            int right = Math.Max(left + 1, Width - Inset - ThumbRadius);

            return new Rectangle(left, (Height - thickness) / 2, right - left, thickness);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle track = TrackBounds();
            float fraction = Math.Clamp(Fraction, 0f, 1f);

            using (GraphicsPath groove = RoundedRectangle(track, track.Height / 2))
            using (var grooveFill = new SolidBrush(Color.FromArgb(28, 36, 50)))
            using (var grooveEdge = new Pen(Color.FromArgb(52, 68, 92)))
            {
                graphics.FillPath(grooveFill, groove);
                graphics.DrawPath(grooveEdge, groove);
            }

            int fillWidth = (int)Math.Round(track.Width * fraction);

            if (fillWidth > 1)
            {
                var filled = new Rectangle(track.X, track.Y, fillWidth, track.Height);

                using GraphicsPath fillPath = RoundedRectangle(filled, filled.Height / 2);
                using var fillBrush = new LinearGradientBrush(
                    new Rectangle(track.X, track.Y, Math.Max(2, track.Width), Math.Max(2, track.Height)),
                    Color.FromArgb(0, 190, 255),
                    Color.FromArgb(132, 108, 255),
                    LinearGradientMode.Horizontal);

                graphics.FillPath(fillBrush, fillPath);
            }

            int thumbX = track.X + (int)Math.Round(track.Width * fraction);
            int thumbY = track.Y + (track.Height / 2);

            using (var glow = new SolidBrush(Color.FromArgb(Focused ? 70 : 38, 0, 200, 255)))
            {
                graphics.FillEllipse(glow,
                    thumbX - ThumbRadius - 4, thumbY - ThumbRadius - 4,
                    (ThumbRadius * 2) + 8, (ThumbRadius * 2) + 8);
            }

            var thumb = new Rectangle(
                thumbX - ThumbRadius, thumbY - ThumbRadius,
                ThumbRadius * 2, ThumbRadius * 2);

            using (var face = new SolidBrush(Color.FromArgb(236, 244, 255)))
            using (var ring = new Pen(Color.FromArgb(160, 0, 200, 255)))
            using (var core = new SolidBrush(Color.FromArgb(0, 200, 255)))
            {
                graphics.FillEllipse(face, thumb);
                graphics.DrawEllipse(ring, thumb);
                graphics.FillEllipse(core, new Rectangle(thumbX - 3, thumbY - 3, 6, 6));
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Focus();

            // Capture first: the capture-changed notification on a failed acquisition must not
            // cancel a drag that has not started yet.
            Capture = true;
            _dragging = true;
            SetFromPoint(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragging)
            {
                // Capture delivers the mouse-up: without it the press is already over, so a
                // lost capture must not leave the slider following the pointer on hover.
                if (Capture)
                {
                    SetFromPoint(e.X);
                }
                else
                {
                    StopDrag();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            StopDrag();
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);

            // Without capture no mouse-up will arrive here, so the drag has to end now.
            if (!Capture)
            {
                StopDrag();
            }
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);

            if (!Enabled)
            {
                StopDrag();
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            base.OnHandleDestroyed(e);
            StopDrag();
        }

        /// <summary>Ends a drag and gives the capture back, without re-entering itself.</summary>
        private void StopDrag()
        {
            _dragging = false;

            if (Capture)
            {
                Capture = false;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            switch (e.KeyCode)
            {
                case Keys.Left:
                    Value -= 1;
                    e.Handled = true;
                    break;

                case Keys.Right:
                    Value += 1;
                    e.Handled = true;
                    break;

                case Keys.Home:
                    Value = _minimum;
                    e.Handled = true;
                    break;

                case Keys.End:
                    Value = _maximum;
                    e.Handled = true;
                    break;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        /// <summary>Sets the value from a point in the control's own coordinates.</summary>
        internal void SetValueFromPoint(Point point) => SetFromPoint(point.X);

        private void SetFromPoint(int x)
        {
            Rectangle track = TrackBounds();

            if (track.Width <= 0)
            {
                return;
            }

            float fraction = Math.Clamp((x - track.X) / (float)track.Width, 0f, 1f);

            Value = (int)Math.Round(_minimum + (fraction * (_maximum - _minimum)));
        }

        private static GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            int diameter = Math.Max(2, Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height)));

            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            return path;
        }
    }
}
