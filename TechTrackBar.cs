using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// A dark, glowing horizontal slider used by the colours editor. Drag anywhere on the
    /// control to change <see cref="Value"/>.
    /// </summary>
    [DefaultEvent(nameof(ValueChanged))]
    [ToolboxItem(false)]
    public class TechTrackBar : Control
    {
        private const int TrackHeight = 4;
        private const int ThumbRadius = 4;

        private static readonly Color TrackBack = Color.FromArgb(30, 41, 59);
        private static readonly Color TrackEdge = Color.FromArgb(71, 85, 105);
        private static readonly Color FillStart = Color.FromArgb(34, 211, 238);
        private static readonly Color FillEnd = Color.FromArgb(99, 102, 241);
        private static readonly Color ThumbCore = Color.FromArgb(224, 242, 254);

        private int _value = 50;
        private int _min;
        private int _max = 100;
        private bool _dragging;
        private int _lastPressTime = int.MinValue;
        private Point _lastPressPoint;

        public TechTrackBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = Color.Transparent;
            ForeColor = Color.FromArgb(226, 232, 240);
            Height = 16;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        public event EventHandler? ValueChanged;

        [Category("Appearance")]
        [DefaultValue(50)]
        public int Value
        {
            get => _value;
            set
            {
                int clamped = Math.Clamp(value, _min, _max);

                if (clamped == _value)
                {
                    return;
                }

                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Appearance")]
        [DefaultValue(0)]
        public int MinValue
        {
            get => _min;
            set
            {
                _min = value;
                Value = _value; // re-clamp
            }
        }

        [Category("Appearance")]
        [DefaultValue(100)]
        public int MaxValue
        {
            get => _max;
            set
            {
                _max = value;
                Value = _value; // re-clamp
            }
        }

        private Rectangle TrackBounds =>
            new(ThumbRadius + 2, (Height / 2) - (TrackHeight / 2),
                Math.Max(2, Width - ((ThumbRadius + 2) * 2)), TrackHeight);

        private float Fraction =>
            _max == _min ? 0f : (_value - _min) / (float)(_max - _min);

        private int ThumbX =>
            TrackBounds.Left + (int)Math.Round(Fraction * (TrackBounds.Width - 1));

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle track = TrackBounds;

            if (track.Width < 4 || track.Height < 4)
            {
                return;
            }

            // Disabled sliders are drawn flat and grey, so there is no doubt they are inactive.
            if (!Enabled)
            {
                using (GraphicsPath idle = RoundRect(track, track.Height / 2f))
                using (var groove = new SolidBrush(TrackBack))
                using (var edge = new Pen(TrackEdge))
                {
                    graphics.FillPath(groove, idle);
                    graphics.DrawPath(edge, idle);
                }

                int idleX = ThumbX;
                int idleY = Height / 2;

                using var thumb = new SolidBrush(Color.FromArgb(100, 116, 139));
                graphics.FillEllipse(thumb,
                    idleX - ThumbRadius, idleY - ThumbRadius, ThumbRadius * 2, ThumbRadius * 2);

                return;
            }

            using (GraphicsPath trackPath = RoundRect(track, track.Height / 2f))
            using (var groove = new SolidBrush(TrackBack))
            using (var edge = new Pen(TrackEdge))
            {
                graphics.FillPath(groove, trackPath);
                graphics.DrawPath(edge, trackPath);
            }

            if (Fraction > 0f)
            {
                var filled = new Rectangle(
                    track.X, track.Y,
                    Math.Max(TrackHeight, (int)Math.Round(track.Width * Fraction)),
                    track.Height);

                using GraphicsPath fillPath = RoundRect(filled, filled.Height / 2f);
                using var brush = new LinearGradientBrush(filled, FillStart, FillEnd, LinearGradientMode.Horizontal);

                graphics.FillPath(brush, fillPath);
            }

            int thumbX = ThumbX;
            int thumbY = Height / 2;

            using (var glow = new SolidBrush(Color.FromArgb(90, FillStart)))
            {
                graphics.FillEllipse(glow,
                    thumbX - ThumbRadius - 3, thumbY - ThumbRadius - 3,
                    (ThumbRadius + 3) * 2, (ThumbRadius + 3) * 2);
            }

            using (var core = new SolidBrush(ThumbCore))
            {
                graphics.FillEllipse(core,
                    thumbX - ThumbRadius, thumbY - ThumbRadius,
                    ThumbRadius * 2, ThumbRadius * 2);
            }

            using (var rim = new Pen(FillStart, 1.5f))
            {
                graphics.DrawEllipse(rim,
                    thumbX - ThumbRadius, thumbY - ThumbRadius,
                    ThumbRadius * 2, ThumbRadius * 2);
            }
        }

        /// <summary>Sets the value from a point in the control's own coordinates.</summary>
        internal void SetValueFromPoint(Point point) => UpdateFromX(point.X);

        private static GraphicsPath RoundRect(Rectangle rectangle, float radius)
        {
            var path = new GraphicsPath();
            float diameter = radius * 2f;

            path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            return path;
        }

        private void UpdateFromX(int x)
        {
            Rectangle track = TrackBounds;

            float fraction = track.Width <= 1
                ? 0f
                : (x - track.Left) / (float)(track.Width - 1);

            Value = _min + (int)Math.Round(Math.Clamp(fraction, 0f, 1f) * (_max - _min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            // Control does not report double clicks unless asked to, so the second press is
            // recognised here. It is a command, not a drag: the value is left to the handler.
            uint sinceLastPress = unchecked((uint)(Environment.TickCount - _lastPressTime));

            bool repeated = sinceLastPress <= (uint)SystemInformation.DoubleClickTime &&
                Math.Abs(e.X - _lastPressPoint.X) <= SystemInformation.DoubleClickSize.Width &&
                Math.Abs(e.Y - _lastPressPoint.Y) <= SystemInformation.DoubleClickSize.Height;

            _lastPressTime = Environment.TickCount;
            _lastPressPoint = e.Location;

            if (repeated)
            {
                _lastPressTime = int.MinValue;
                OnDoubleClick(EventArgs.Empty);
                return;
            }

            Focus();

            // Capture first: the capture-changed notification on a failed acquisition must not
            // cancel a drag that has not started yet.
            Capture = true;
            _dragging = true;
            UpdateFromX(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragging)
            {
                // Capture is what delivers the mouse-up: if it is gone, the press is already
                // over even when no mouse-up ever arrived, so the drag ends here instead of
                // following the pointer on plain hover.
                if (Capture)
                {
                    UpdateFromX(e.X);
                }
                else
                {
                    StopDrag();
                }
            }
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

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            StopDrag();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);

            // The editors grey sliders out when their setting stops applying; a disabled
            // control can lose capture without a mouse-up, so the drag ends with it.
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

            int step = Math.Max(1, (_max - _min) / 100);

            switch (e.KeyCode)
            {
                case Keys.Left:
                    Value -= step;
                    break;

                case Keys.Right:
                    Value += step;
                    break;

                case Keys.Home:
                    Value = _min;
                    break;

                case Keys.End:
                    Value = _max;
                    break;

                default:
                    return;
            }

            e.Handled = true;
        }
    }
}
