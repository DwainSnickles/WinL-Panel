using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// Slim, dark vertical scroll bar for the master panel. The design surface claims mouse
    /// input, so the master panel's glyph forwards presses here; dragging anywhere on the strip
    /// scrolls the master panel's content.
    /// </summary>
    [DefaultEvent(nameof(ValueChanged))]
    [ToolboxItem(false)]
    public sealed class TechScrollBar : Control
    {
        private const int ThumbInset = 2;
        private const int MinimumThumb = 26;

        private static readonly Color TrackBack = Color.FromArgb(24, 32, 44);
        private static readonly Color FillStart = Color.FromArgb(34, 211, 238);
        private static readonly Color FillEnd = Color.FromArgb(99, 102, 241);
        private static readonly Color ThumbCore = Color.FromArgb(190, 224, 242, 254);

        private int _minimum;
        private int _maximum;
        private int _value;
        private int _largeChange = 10;
        private bool _dragging;

        public TechScrollBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint |
                ControlStyles.SupportsTransparentBackColor,
                true);

            BackColor = TrackBack;
            Width = 12;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        /// <summary>Raised when <see cref="Value"/> changes.</summary>
        public event EventHandler? ValueChanged;

        [Category("Behavior")]
        [DefaultValue(0)]
        public int Minimum
        {
            get => _minimum;
            set
            {
                _minimum = value;
                Value = _value; // re-clamp
            }
        }

        [Category("Behavior")]
        [DefaultValue(0)]
        public int Maximum
        {
            get => _maximum;
            set
            {
                _maximum = Math.Max(value, _minimum);
                Value = _value; // re-clamp
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(10)]
        public int LargeChange
        {
            get => _largeChange;
            set
            {
                _largeChange = Math.Max(1, value);
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(0)]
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

        private int Range => Math.Max(0, _maximum - _minimum);

        private Rectangle TrackBounds =>
            new(ThumbInset, ThumbInset * 2,
                Math.Max(2, Width - (ThumbInset * 2)),
                Math.Max(2, Height - (ThumbInset * 4)));

        private int ThumbHeight
        {
            get
            {
                Rectangle track = TrackBounds;
                int span = Math.Max(1, Range + _largeChange);
                int height = (int)Math.Round(track.Height * (_largeChange / (float)span));

                return Math.Clamp(height, Math.Min(MinimumThumb, track.Height), track.Height);
            }
        }

        private int ThumbTop
        {
            get
            {
                Rectangle track = TrackBounds;
                int travel = Math.Max(0, track.Height - ThumbHeight);
                float fraction = Range == 0 ? 0f : (_value - _minimum) / (float)Range;

                return track.Y + (int)Math.Round(Math.Clamp(fraction, 0f, 1f) * travel);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle track = TrackBounds;

            using (GraphicsPath trackPath = RoundedRect(track, track.Width / 2f))
            using (var groove = new SolidBrush(TrackBack))
            {
                graphics.FillPath(groove, trackPath);
            }

            if (Range <= 0)
            {
                return;
            }

            int height = ThumbHeight;
            var thumb = new Rectangle(track.X, ThumbTop, track.Width, height);

            using (GraphicsPath thumbPath = RoundedRect(thumb, thumb.Width / 2f))
            using (var fill = new LinearGradientBrush(
                       thumb, FillStart, FillEnd, LinearGradientMode.Vertical))
            {
                graphics.FillPath(fill, thumbPath);
            }

            using (var core = new SolidBrush(ThumbCore))
            {
                var grip = new Rectangle(
                    thumb.X + (thumb.Width / 2) - 1,
                    thumb.Y + (height / 2) - Math.Min(8, height / 4),
                    2,
                    Math.Max(2, Math.Min(16, height / 2)));

                graphics.FillRectangle(core, grip);
            }
        }

        /// <summary>Sets the value from a point in the control's own coordinates.</summary>
        internal void SetValueFromPoint(Point point)
        {
            Rectangle track = TrackBounds;
            int travel = Math.Max(0, track.Height - ThumbHeight);

            if (travel <= 0)
            {
                return;
            }

            float fraction = Math.Clamp(
                (point.Y - track.Y - (ThumbHeight / 2f)) / travel, 0f, 1f);

            Value = _minimum + (int)Math.Round(fraction * Range);
        }

        private static GraphicsPath RoundedRect(Rectangle rectangle, float radius)
        {
            var path = new GraphicsPath();
            float diameter = Math.Max(2f, radius * 2f);

            path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
            path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            return path;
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
            SetValueFromPoint(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragging)
            {
                SetValueFromPoint(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            _dragging = false;
            Capture = false;
        }
    }
}
