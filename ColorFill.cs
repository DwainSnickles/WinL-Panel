using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;

namespace WinL
{
    /// <summary>
    /// The colour side of the surface: the palette and its weights, the fill mode and the colour
    /// brightness. It belongs to the Colors panel, not to the picture side of the control:
    /// <see cref="ImagePanel"/> keeps one and asks it to paint the L, and
    /// <see cref="ColorsEditor"/> is the only thing that edits it.
    /// </summary>
    public sealed class ColorFill
    {
        /// <summary>How the colours are laid on the surface.</summary>
        public enum FillMode
        {
            None,
            Mixed,
            Vertical,
            Horizontal,
            Diagonal,
            ReverseDiagonal,
            Radial,
            Diamond
        }

        /// <summary>The palette the boxes open with: five blues, light to dark to light.</summary>
        private static readonly Color[] DefaultColors =
        {
            Color.FromArgb(227, 241, 255),
            Color.FromArgb(147, 196, 234),
            Color.FromArgb(30, 78, 122),
            Color.FromArgb(93, 147, 196),
            Color.FromArgb(201, 224, 245)
        };

        private static readonly int[] DefaultWeights = { 100, 100, 100, 100, 100 };

        /// <summary>Used only if the palette is emptied, so a fill always has something to paint.</summary>
        private static readonly Color[] FallbackColors =
        {
            Color.FromArgb(0, 120, 215),
            Color.FromArgb(128, 0, 255),
            Color.FromArgb(0, 220, 180)
        };

        private readonly List<Color> _colors = new();
        private readonly List<int> _weights = new();
        private int _mixedSeed = 1787;
        private int _brightness;
        private FillMode _mode = FillMode.None;
        private Bitmap? _mixedCache;
        private long _mixedCacheKey;

        /// <summary>A fill with the default blue palette already loaded.</summary>
        public static ColorFill CreateDefault()
        {
            var fill = new ColorFill();

            fill.SetPalette(DefaultColors, DefaultWeights);

            return fill;
        }

        /// <summary>Raised when the colours, a weight, the mode or the brightness change.</summary>
        public event EventHandler? Changed;

        /// <summary>How the surface is filled.</summary>
        public FillMode Mode
        {
            get => _mode;
            set
            {
                if (_mode == value)
                {
                    return;
                }

                _mode = value;

                // Leaving or switching mixed mode leaves its blend stale straight away.
                ReleaseMixedCache();
                NotifyChanged();
            }
        }

        /// <summary>
        /// Colour brightness: -100 darkens toward black, 100 lightens toward white. It is a real
        /// setting, not a designer preview, so what is chosen while designing is what the running
        /// application paints - the same way the picture's brightness behaves.
        /// </summary>
        public int Brightness
        {
            get => _brightness;
            set
            {
                int clamped = Math.Clamp(value, -100, 100);

                if (clamped == _brightness)
                {
                    return;
                }

                _brightness = clamped;

                // The blend is built from brightness-adjusted stops, so it is stale now.
                ReleaseMixedCache();
                NotifyChanged();
            }
        }

        /// <summary>True when there is a fill to paint.</summary>
        public bool HasFill => _mode != FillMode.None && _colors.Count > 0;

        /// <summary>The palette colours, in the order the editor lists them.</summary>
        public Color[] Palette => _colors.ToArray();

        /// <summary>The blend weight of each palette colour.</summary>
        public int[] Weights => _weights.ToArray();

        /// <summary>Stores the palette and per-colour weights.</summary>
        public void SetPalette(IReadOnlyList<Color> colors, IReadOnlyList<int> weights)
        {
            bool colorsChanged = _colors.Count != colors.Count;

            for (int i = 0; i < colors.Count && !colorsChanged; i++)
            {
                colorsChanged = _colors[i].ToArgb() != colors[i].ToArgb();
            }

            _colors.Clear();
            _weights.Clear();

            for (int i = 0; i < colors.Count; i++)
            {
                _colors.Add(colors[i]);
                _weights.Add(i < weights.Count ? Math.Clamp(weights[i], 0, 100) : 100);
            }

            // A new set of colours gets a new mix, so Mixed looks different rather than keeping
            // the order the previous palette shuffled into. A weight drag is not a colour change,
            // so it leaves the collage alone.
            if (colorsChanged)
            {
                _mixedSeed = unchecked((_mixedSeed * 31) + 17);
            }

            // New colours, new weights, or an emptied palette all make the cached blend stale.
            ReleaseMixedCache();
            NotifyChanged();
        }

        /// <summary>The colour brightness applied to a surface colour.</summary>
        public Color ApplyBrightness(Color color)
        {
            if (_brightness == 0)
            {
                return color;
            }

            float lighten = _brightness > 0 ? _brightness / 100f : 0f;
            float darken = _brightness < 0 ? -_brightness / 100f : 0f;

            return Color.FromArgb(color.A, Blend(color.R), Blend(color.G), Blend(color.B));

            int Blend(int channel)
            {
                float value = darken > 0f
                    ? channel * (1f - darken)
                    : channel + ((255 - channel) * lighten);

                return (int)Math.Round(Math.Clamp(value, 0f, 255f));
            }
        }

        /// <summary>
        /// How much of the surface colour is mixed back over a gradient fill (0-255). Without it
        /// the opaque gradient hides the L's BackColor completely.
        /// </summary>
        private const int SurfaceBlendAlpha = 64;

        /// <summary>
        /// Paints the fill inside an already clipped path. <paramref name="surface"/> is the L's
        /// base colour; it is mixed back over the gradient so a BackColor change stays visible.
        /// </summary>
        public void Paint(Graphics graphics, GraphicsPath path, Size size, Color? surface = null)
        {
            if (!HasFill || size.Width < 1 || size.Height < 1)
            {
                return;
            }

            if (_mode == FillMode.Mixed)
            {
                PaintCollage(graphics, path, size);
                return;
            }

            using Brush brush = CreateBrush(size);

            // Centre-out fills only cover the ellipse or diamond they are built on, so the
            // edges of the L get the outermost shade first instead of showing the BackColor.
            if (_mode is FillMode.Radial or FillMode.Diamond)
            {
                Color[] stops = Stops();

                using var edge = new SolidBrush(stops[stops.Length - 1]);
                graphics.FillPath(edge, path);
            }

            graphics.FillPath(brush, path);

            // The gradient is opaque on its own, so mixing a little of the surface colour back
            // over it keeps the L's BackColor visible - that is what lets the colour picker
            // preview a background change live while a gradient is selected.
            if (surface is { } baseColor)
            {
                using var tint = new SolidBrush(Color.FromArgb(SurfaceBlendAlpha, baseColor));
                graphics.FillPath(tint, path);
            }
        }

        /// <summary>The brush for the current mode, built from the palette stops.</summary>
        public Brush CreateBrush(Size size)
        {
            var bounds = new Rectangle(0, 0, Math.Max(2, size.Width), Math.Max(2, size.Height));
            Color[] colors = Stops();

            if (colors.Length == 1)
            {
                colors = new[] { colors[0], colors[0] };
            }

            switch (_mode)
            {
                case FillMode.Vertical:
                    return StraightBlend(bounds, colors, LinearGradientMode.Vertical);

                case FillMode.Horizontal:
                    return StraightBlend(bounds, colors, LinearGradientMode.Horizontal);

                case FillMode.Diagonal:
                    return StraightBlend(bounds, colors, LinearGradientMode.ForwardDiagonal);

                case FillMode.ReverseDiagonal:
                    return StraightBlend(bounds, colors, LinearGradientMode.BackwardDiagonal);

                case FillMode.Radial:
                    return RadialBlend(bounds, colors, diamond: false);

                case FillMode.Diamond:
                    return RadialBlend(bounds, colors, diamond: true);

                default:
                    return StraightBlend(bounds, colors, LinearGradientMode.Vertical);
            }
        }

        /// <summary>The palette as paint colours, brightness applied.</summary>
        private Color[] Stops()
        {
            IReadOnlyList<Color> source = _colors.Count > 0 ? _colors : FallbackColors;
            var stops = new Color[source.Count];

            for (int i = 0; i < source.Count; i++)
            {
                stops[i] = ApplyBrightness(source[i]);
            }

            return stops;
        }

        /// <summary>
        /// Lays the palette on as soft fields: every pixel blends the nearby anchors by inverse
        /// distance, warped by low-frequency noise, so the colours flow into each other with no
        /// patches, tiles or outlines to see.
        /// </summary>
        private void PaintCollage(Graphics graphics, GraphicsPath path, Size size)
        {
            Color[] colors = Stops();

            if (colors.Length == 0 || size.Width < 1 || size.Height < 1)
            {
                return;
            }

            // Not disposed here: this is the cached blend, reused until the palette changes.
            Bitmap blend = MixedBitmap(size, colors);

            GraphicsState clip = graphics.Save();

            graphics.SetClip(path, CombineMode.Replace);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            try
            {
                graphics.DrawImage(blend, new Rectangle(0, 0, size.Width, size.Height));
            }
            finally
            {
                graphics.Restore(clip);
            }
        }

        /// <summary>
        /// The mixed blend for this size and palette. It is rendered small and scaled up by the
        /// paint, because the blend carries no fine detail, and cached until the colours,
        /// weights or seed change.
        /// </summary>
        private Bitmap MixedBitmap(Size size, Color[] colors)
        {
            const int MaxSide = 200;

            int longest = Math.Max(size.Width, size.Height);
            float scale = longest > MaxSide ? MaxSide / (float)longest : 1f;

            int width = Math.Max(2, (int)Math.Round(size.Width * scale));
            int height = Math.Max(2, (int)Math.Round(size.Height * scale));

            long key = MixedKey(width, height, colors);

            if (_mixedCache is not null && _mixedCacheKey == key)
            {
                return _mixedCache;
            }

            ReleaseMixedCache();
            _mixedCache = RenderMixed(width, height, colors);
            _mixedCacheKey = key;

            return _mixedCache;
        }

        /// <summary>
        /// Drops the cached blend. It is called on every change that invalidates it and when the
        /// fill stops being used, so the last bitmap is never kept alive once it is stale.
        /// </summary>
        private void ReleaseMixedCache()
        {
            _mixedCache?.Dispose();
            _mixedCache = null;
            _mixedCacheKey = 0;
        }

        private long MixedKey(int width, int height, Color[] colors)
        {
            long key = 17;

            key = (key * 31) + width;
            key = (key * 31) + height;
            key = (key * 31) + _mixedSeed;

            foreach (Color color in colors)
            {
                key = (key * 31) + color.ToArgb();
            }

            foreach (int weight in _weights)
            {
                key = (key * 31) + weight;
            }

            return key;
        }

        /// <summary>Scatters each colour as a soft field and blends every pixel by inverse distance.</summary>
        private Bitmap RenderMixed(int width, int height, Color[] colors)
        {
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData data = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);

            try
            {
                int[] pixels = new int[width * height];
                int count = colors.Length;
                int anchors = Math.Max(count, 3);

                var random = new Random(_mixedSeed);
                var anchorX = new float[anchors];
                var anchorY = new float[anchors];
                var anchorColor = new int[anchors];

                float marginX = width * 0.12f;
                float marginY = height * 0.12f;

                for (int i = 0; i < anchors; i++)
                {
                    anchorX[i] = marginX + ((float)random.NextDouble() * (width - (marginX * 2f)));
                    anchorY[i] = marginY + ((float)random.NextDouble() * (height - (marginY * 2f)));
                    anchorColor[i] = i % count;
                }

                float maxDistance = (float)Math.Sqrt((width * (float)width) + (height * (float)height));

                for (int y = 0; y < height; y++)
                {
                    float fy = y / (float)height;

                    for (int x = 0; x < width; x++)
                    {
                        float fx = x / (float)width;

                        // Warp the sampling point so the fields bend organically instead of
                        // meeting in straight bands or rings.
                        float nx = fx + (0.35f * Noise2(fx * 3f, fy * 3f, _mixedSeed));
                        float ny = fy + (0.35f * Noise2((fx * 3f) + 17f, (fy * 3f) + 31f, _mixedSeed + 1));

                        float red = 0f;
                        float green = 0f;
                        float blue = 0f;
                        float total = 0f;

                        for (int i = 0; i < anchors; i++)
                        {
                            float dx = (nx * width) - anchorX[i];
                            float dy = (ny * height) - anchorY[i];
                            float distance = (float)Math.Sqrt((dx * dx) + (dy * dy)) / maxDistance;

                            // Sharp falloff keeps each colour readable near its anchor while
                            // still blending smoothly between them.
                            float weight = 1f / Math.Max(distance, 0.02f);
                            weight = weight * weight * weight;

                            int index = anchorColor[i];

                            if (_weights.Count == count)
                            {
                                weight *= Math.Max(0, _weights[index]) / 100f;
                            }

                            Color color = colors[index];
                            red += weight * color.R;
                            green += weight * color.G;
                            blue += weight * color.B;
                            total += weight;
                        }

                        int pixel;

                        if (total <= 0f)
                        {
                            // Every weight is zero: paint the first colour rather than black.
                            Color only = colors[0];
                            pixel = (255 << 24) | (only.R << 16) | (only.G << 8) | only.B;
                        }
                        else
                        {
                            pixel =
                                (255 << 24) |
                                ((int)(red / total) << 16) |
                                ((int)(green / total) << 8) |
                                (int)(blue / total);
                        }

                        pixels[(y * width) + x] = pixel;
                    }
                }

                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }

            return bitmap;
        }

        /// <summary>Low-frequency value noise, for bending the field boundaries.</summary>
        private static float Noise2(float x, float y, int seed)
        {
            int xi = (int)Math.Floor(x);
            int yi = (int)Math.Floor(y);
            float xf = x - xi;
            float yf = y - yi;

            float u = xf * xf * (3f - (2f * xf));
            float v = yf * yf * (3f - (2f * yf));

            float n00 = Hash(xi, yi, seed);
            float n10 = Hash(xi + 1, yi, seed);
            float n01 = Hash(xi, yi + 1, seed);
            float n11 = Hash(xi + 1, yi + 1, seed);

            return
                n00 + ((n10 - n00) * u) +
                ((n01 - n00) * v) +
                ((n00 - n10 - n01 + n11) * u * v);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)((x * 374761393) + (y * 668265263) + (seed * 1442695041));
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        private Brush StraightBlend(Rectangle bounds, Color[] colors, LinearGradientMode mode)
        {
            var brush = new LinearGradientBrush(bounds, colors[0], colors[colors.Length - 1], mode);

            brush.InterpolationColors = new ColorBlend
            {
                Colors = colors,
                Positions = WeightedPositions(colors.Length)
            };

            return brush;
        }

        private Brush RadialBlend(Rectangle bounds, Color[] colors, bool diamond)
        {
            var path = new GraphicsPath();

            if (diamond)
            {
                int cx = bounds.Width / 2;
                int cy = bounds.Height / 2;

                path.AddPolygon(new[]
                {
                    new Point(cx, bounds.Top),
                    new Point(bounds.Right, cy),
                    new Point(cx, bounds.Bottom),
                    new Point(bounds.Left, cy)
                });
            }
            else
            {
                path.AddEllipse(bounds);
            }

            // The brush clones the path, so the local one is released straight away instead of
            // leaving a GDI+ handle behind on every repaint.
            using var disposal = path;

            var brush = new PathGradientBrush(path)
            {
                CenterPoint = new PointF(bounds.Width / 2f, bounds.Height / 2f),
                CenterColor = colors[0]
            };

            Color[] surround = brush.SurroundColors;

            for (int i = 0; i < surround.Length; i++)
            {
                float t = surround.Length == 1 ? 0f : i / (float)(surround.Length - 1);
                surround[i] = colors[WeightedIndex(t, colors.Length)];
            }

            brush.SurroundColors = surround;

            return brush;
        }

        /// <summary>
        /// Stop positions sized by blend weight: each colour owns a share of the gradient span
        /// proportional to its weight, so a heavier colour gets a wider band. Even weights
        /// reproduce the old even spacing exactly.
        /// </summary>
        private float[] WeightedPositions(int count)
        {
            if (count < 2)
            {
                return EvenPositions(count);
            }

            int[] weights = _weights.Count == count
                ? _weights.Select(w => Math.Max(0, w)).ToArray()
                : Enumerable.Repeat(100, count).ToArray();

            long tail = weights.Sum() - weights[count - 1];

            if (tail <= 0)
            {
                return EvenPositions(count);
            }

            var positions = new float[count];
            long cumulative = 0;

            for (int i = 1; i < count; i++)
            {
                cumulative += weights[i - 1];
                positions[i] = cumulative / (float)tail;

                // A zero weight would tie two stops together; nudge it epsilon forward.
                if (positions[i] <= positions[i - 1])
                {
                    positions[i] = positions[i - 1] + 0.0001f;
                }
            }

            return positions[count - 1] <= 1f ? positions : EvenPositions(count);
        }

        /// <summary>The palette index a normalized position lands on, weighted by blend weight.</summary>
        private int WeightedIndex(float t, int count)
        {
            if (_weights.Count != count)
            {
                return Math.Clamp((int)Math.Round(t * (count - 1)), 0, count - 1);
            }

            int total = _weights.Sum(w => Math.Max(0, w));

            if (total <= 0)
            {
                return Math.Clamp((int)Math.Round(t * (count - 1)), 0, count - 1);
            }

            int threshold = (int)(t * total);
            int cumulative = 0;

            for (int i = 0; i < count; i++)
            {
                cumulative += Math.Max(0, _weights[i]);

                if (threshold < cumulative)
                {
                    return i;
                }
            }

            return count - 1;
        }

        private static float[] EvenPositions(int count)
        {
            var positions = new float[count];

            for (int i = 0; i < count; i++)
            {
                positions[i] = count == 1 ? 0f : i / (float)(count - 1);
            }

            return positions;
        }

        private void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
