using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace WinL
{
    /// <summary>
    /// The picture side of <see cref="ImagePanel"/>: the filters, zoom and pan that shape how
    /// the source picture is painted on the L. The palette, the fill mode and the colour
    /// brightness live on <see cref="ColorFill" />, not here. The filtered copy is cached and
    /// only rebuilt when a setting or the picture changes.
    /// </summary>
    public partial class ImagePanel
    {
        private int _imageBrightness;
        private int _imageContrast;
        private int _imageSaturation;
        private int _imageSharpen;
        private int _imageBlur;
        private int _imageZoom = 100;
        private int _imagePanX;
        private int _imagePanY;

        // Orientation is stored, not baked: the source bitmap is never touched. The pair
        // (quarter turns clockwise, mirror) names every dihedral transform - mirror first,
        // then rotate - so the four editor verbs are just compositions of it.
        private int _imageRotation;
        private bool _imageMirror;

        private Bitmap? _displayCache;
        private Image? _displayCacheSource;
        private int _displayCacheKey;

        /// <summary>Brightness applied to the source picture.</summary>
        [Category("ImagePanel")]
        [Description("Brightness applied to the source picture.")]
        [DefaultValue(0)]
        public int ImageBrightness
        {
            get => _imageBrightness;
            set => SetImageSetting(ref _imageBrightness, value, -100, 100);
        }

        /// <summary>Contrast applied to the source picture.</summary>
        [Category("ImagePanel")]
        [Description("Contrast applied to the source picture.")]
        [DefaultValue(0)]
        public int ImageContrast
        {
            get => _imageContrast;
            set => SetImageSetting(ref _imageContrast, value, -100, 100);
        }

        /// <summary>Saturation applied to the source picture.</summary>
        [Category("ImagePanel")]
        [Description("Saturation applied to the source picture.")]
        [DefaultValue(0)]
        public int ImageSaturation
        {
            get => _imageSaturation;
            set => SetImageSetting(ref _imageSaturation, value, -100, 100);
        }

        /// <summary>Sharpen amount for the source picture.</summary>
        [Category("ImagePanel")]
        [Description("Sharpen amount for the source picture.")]
        [DefaultValue(0)]
        public int ImageSharpen
        {
            get => _imageSharpen;
            set => SetImageSetting(ref _imageSharpen, value, 0, 100);
        }

        /// <summary>Blur amount for the source picture.</summary>
        [Category("ImagePanel")]
        [Description("Blur amount for the source picture.")]
        [DefaultValue(0)]
        public int ImageBlur
        {
            get => _imageBlur;
            set => SetImageSetting(ref _imageBlur, value, 0, 100);
        }

        /// <summary>Zoom of the picture, as a percentage of its cover fit.</summary>
        [Category("ImagePanel")]
        [Description("Zoom of the picture, as a percentage of its cover fit.")]
        [DefaultValue(100)]
        public int ImageZoom
        {
            get => _imageZoom;
            set
            {
                int clamped = Math.Clamp(value, 25, 400);

                if (clamped == _imageZoom)
                {
                    return;
                }

                _imageZoom = clamped;
                Invalidate();
                ImageSettingsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        /// <summary>Horizontal pan of the picture, -100 to 100.</summary>
        [Category("ImagePanel")]
        [Description("Horizontal pan of the picture.")]
        [DefaultValue(0)]
        public int ImagePanX
        {
            get => _imagePanX;
            set => SetImageOffset(ref _imagePanX, value);
        }

        /// <summary>Vertical pan of the picture, -100 to 100.</summary>
        [Category("ImagePanel")]
        [Description("Vertical pan of the picture.")]
        [DefaultValue(0)]
        public int ImagePanY
        {
            get => _imagePanY;
            set => SetImageOffset(ref _imagePanY, value);
        }

        /// <summary>Quarter turns clockwise the picture is rotated through.</summary>
        [Category("ImagePanel")]
        [Description("Quarter turns clockwise the picture is rotated through.")]
        [DefaultValue(0)]
        public int ImageRotation
        {
            get => _imageRotation;
            set => SetOrientation(value, _imageMirror);
        }

        /// <summary>Whether the picture is mirrored before its rotation is applied.</summary>
        [Category("ImagePanel")]
        [Description("Whether the picture is mirrored before its rotation is applied.")]
        [DefaultValue(false)]
        public bool ImageMirror
        {
            get => _imageMirror;
            set => SetOrientation(_imageRotation, value);
        }

        /// <summary>True while the picture sits in its original orientation.</summary>
        internal bool HasImageOrientation => _imageRotation != 0 || _imageMirror;

        /// <summary>Rotates the picture a quarter turn counter-clockwise.</summary>
        public void RotateImageLeft() => SetOrientation((_imageRotation + 3) % 4, _imageMirror);

        /// <summary>Rotates the picture a quarter turn clockwise.</summary>
        public void RotateImageRight() => SetOrientation((_imageRotation + 1) % 4, _imageMirror);

        /// <summary>Mirrors the picture left-to-right as it is currently shown.</summary>
        public void FlipImageHorizontal() => SetOrientation((4 - _imageRotation) % 4, !_imageMirror);

        /// <summary>Mirrors the picture top-to-bottom as it is currently shown.</summary>
        public void FlipImageVertical() => SetOrientation((2 - _imageRotation + 4) % 4, !_imageMirror);

        /// <summary>Puts the picture back the way it was loaded, leaving every adjustment alone.</summary>
        public void ResetImageOrientation() => SetOrientation(0, false);

        private void SetOrientation(int rotation, bool mirror)
        {
            int turns = ((rotation % 4) + 4) % 4;

            if (turns == _imageRotation && mirror == _imageMirror)
            {
                return;
            }

            _imageRotation = turns;
            _imageMirror = mirror;
            InvalidateDisplayCache();
            Invalidate();
            ImageSettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>The picture to paint: the filtered copy, or the source when there is none.</summary>
        internal Image? DisplayImage => EnsureDisplayImage();

        /// <summary>
        /// Raised after one of the eight picture settings changes. The editors write through
        /// <see cref="ApplyDesignEdit"/> and already resync themselves, but the Visual Studio
        /// Properties window writes the property directly, so this is how they hear about it.
        /// </summary>
        internal event EventHandler? ImageSettingsChanged;

        private void SetImageSetting(ref int field, int value, int min, int max)
        {
            int clamped = Math.Clamp(value, min, max);

            if (field == clamped)
            {
                return;
            }

            field = clamped;
            InvalidateDisplayCache();
            Invalidate();
            ImageSettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Pan moves the picture when it is painted; it does not change its pixels, so the
        /// filtered copy stays valid and only a repaint is needed.
        /// </summary>
        private void SetImageOffset(ref int field, int value)
        {
            int clamped = Math.Clamp(value, -100, 100);

            if (field == clamped)
            {
                return;
            }

            field = clamped;
            Invalidate();
            ImageSettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        private void InvalidateDisplayCache()
        {
            _displayCache?.Dispose();
            _displayCache = null;
            _displayCacheSource = null;
        }

        private Image? EnsureDisplayImage()
        {
            if (_sourceImage is null)
            {
                return null;
            }

            bool plain = _imageBrightness == 0 && _imageContrast == 0 && _imageSaturation == 0 &&
                         _imageSharpen == 0 && _imageBlur == 0;
            bool upright = _imageRotation == 0 && !_imageMirror;

            if (plain && upright)
            {
                // Nothing is filtered, so the copy can never be used again: free it now rather
                // than hold a full-size bitmap for a picture that is painted straight from source.
                if (_displayCache is not null)
                {
                    InvalidateDisplayCache();
                }

                return _sourceImage;
            }

            int key = HashCode.Combine(
                _imageBrightness, _imageContrast, _imageSaturation, _imageSharpen, _imageBlur,
                _imageRotation, _imageMirror);

            if (_displayCache is not null &&
                _displayCacheKey == key &&
                ReferenceEquals(_displayCacheSource, _sourceImage))
            {
                return _displayCache;
            }

            Bitmap built = Process(_sourceImage);

            _displayCache?.Dispose();
            _displayCache = built;
            _displayCacheSource = _sourceImage;
            _displayCacheKey = key;

            return _displayCache;
        }

        private Bitmap Process(Image source)
        {
            var current = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);

            using (Graphics graphics = Graphics.FromImage(current))
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(BuildColorMatrix(), ColorMatrixFlag.Default, ColorAdjustType.Bitmap);

                graphics.DrawImage(
                    source,
                    new Rectangle(0, 0, current.Width, current.Height),
                    0, 0, source.Width, source.Height,
                    GraphicsUnit.Pixel,
                    attributes);
            }

            if (_imageBlur > 0)
            {
                Bitmap blurred = BoxBlur(current, Math.Max(1, (int)Math.Round(_imageBlur / 100f * 12f)));
                current.Dispose();
                current = blurred;
            }

            if (_imageSharpen > 0)
            {
                Bitmap sharpened = UnsharpMask(current, _imageSharpen / 100f);
                current.Dispose();
                current = sharpened;
            }

            // Orientation goes last: the filters are spatially symmetric, so rotating or
            // mirroring the finished copy is the same picture the verbs describe, and the
            // source bitmap is never touched.
            if (_imageRotation != 0 || _imageMirror)
            {
                Bitmap oriented = Orient(current);
                current.Dispose();
                current = oriented;
            }

            return current;
        }

        /// <summary>
        /// Re-lays the pixels for the stored orientation: mirror the source horizontally when
        /// the mirror bit is set, then rotate it the stored number of quarter turns clockwise.
        /// Quarter turns and flips only move pixels - nothing is resampled - so the result is
        /// exact and the output is always 32bpp for the next stage.
        /// </summary>
        private Bitmap Orient(Bitmap source)
        {
            int width = source.Width;
            int height = source.Height;
            bool swap = _imageRotation is 1 or 3;
            int outWidth = swap ? height : width;
            int outHeight = swap ? width : height;

            var result = new Bitmap(outWidth, outHeight, PixelFormat.Format32bppArgb);
            var rectangle = new Rectangle(0, 0, outWidth, outHeight);

            BitmapData sourceData = source.LockBits(
                new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData targetData = result.LockBits(rectangle, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            try
            {
                int[] pixels = new int[width * height];
                int[] output = new int[outWidth * outHeight];

                Marshal.Copy(sourceData.Scan0, pixels, 0, pixels.Length);

                for (int y = 0; y < outHeight; y++)
                {
                    for (int x = 0; x < outWidth; x++)
                    {
                        // Where this destination pixel reads from in the mirrored frame.
                        int ix, iy;

                        switch (_imageRotation)
                        {
                            case 1: ix = y; iy = height - 1 - x; break;
                            case 2: ix = width - 1 - x; iy = height - 1 - y; break;
                            case 3: ix = width - 1 - y; iy = x; break;
                            default: ix = x; iy = y; break;
                        }

                        if (_imageMirror)
                        {
                            ix = width - 1 - ix;
                        }

                        output[(y * outWidth) + x] = pixels[(iy * width) + ix];
                    }
                }

                Marshal.Copy(output, 0, targetData.Scan0, output.Length);
            }
            finally
            {
                source.UnlockBits(sourceData);
                result.UnlockBits(targetData);
            }

            return result;
        }

        private ColorMatrix BuildColorMatrix()
        {
            float saturation = Math.Max(0f, 1f + (_imageSaturation / 100f));
            float contrast = Math.Max(0f, 1f + (_imageContrast / 100f));
            float brightness = _imageBrightness / 200f;

            return Multiply(
                BrightnessMatrix(brightness),
                Multiply(ContrastMatrix(contrast), SaturationMatrix(saturation)));
        }

        private static ColorMatrix SaturationMatrix(float saturation)
        {
            float oneMinus = 1f - saturation;
            float r = 0.299f * oneMinus;
            float g = 0.587f * oneMinus;
            float b = 0.114f * oneMinus;

            return new ColorMatrix(new[]
            {
                new[] { r + saturation, g, b, 0f, 0f },
                new[] { r, g + saturation, b, 0f, 0f },
                new[] { r, g, b + saturation, 0f, 0f },
                new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { 0f, 0f, 0f, 0f, 1f }
            });
        }

        private static ColorMatrix ContrastMatrix(float contrast)
        {
            float translate = 0.5f * (1f - contrast);

            return new ColorMatrix(new[]
            {
                new[] { contrast, 0f, 0f, 0f, 0f },
                new[] { 0f, contrast, 0f, 0f, 0f },
                new[] { 0f, 0f, contrast, 0f, 0f },
                new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { translate, translate, translate, 0f, 1f }
            });
        }

        private static ColorMatrix BrightnessMatrix(float offset) => new(new[]
        {
            new[] { 1f, 0f, 0f, 0f, 0f },
            new[] { 0f, 1f, 0f, 0f, 0f },
            new[] { 0f, 0f, 1f, 0f, 0f },
            new[] { 0f, 0f, 0f, 1f, 0f },
            new[] { offset, offset, offset, 0f, 1f }
        });

        private static ColorMatrix Multiply(ColorMatrix a, ColorMatrix b)
        {
            var result = new ColorMatrix();

            for (int row = 0; row < 5; row++)
            {
                for (int column = 0; column < 5; column++)
                {
                    float sum = 0f;

                    for (int k = 0; k < 5; k++)
                    {
                        sum += a[row, k] * b[k, column];
                    }

                    result[row, column] = sum;
                }
            }

            return result;
        }

        /// <summary>Separable box blur; the radius is in source pixels.</summary>
        private static Bitmap BoxBlur(Bitmap source, int radius)
        {
            int width = source.Width;
            int height = source.Height;
            var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            var rectangle = new Rectangle(0, 0, width, height);

            BitmapData sourceData = source.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData targetData = result.LockBits(rectangle, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            try
            {
                int[] pixels = new int[width * height];
                Marshal.Copy(sourceData.Scan0, pixels, 0, pixels.Length);

                int[] pass = new int[pixels.Length];
                int window = (radius * 2) + 1;

                for (int y = 0; y < height; y++)
                {
                    int row = y * width;

                    for (int x = 0; x < width; x++)
                    {
                        int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                        for (int offset = -radius; offset <= radius; offset++)
                        {
                            int sample = pixels[row + Math.Clamp(x + offset, 0, width - 1)];
                            sumB += sample & 0xFF;
                            sumG += (sample >> 8) & 0xFF;
                            sumR += (sample >> 16) & 0xFF;
                            sumA += (sample >> 24) & 0xFF;
                        }

                        pass[row + x] = ((sumA / window) << 24) | ((sumR / window) << 16) |
                                        ((sumG / window) << 8) | (sumB / window);
                    }
                }

                int[] blurred = new int[pixels.Length];

                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int sumB = 0, sumG = 0, sumR = 0, sumA = 0;

                        for (int offset = -radius; offset <= radius; offset++)
                        {
                            int sample = pass[(Math.Clamp(y + offset, 0, height - 1) * width) + x];
                            sumB += sample & 0xFF;
                            sumG += (sample >> 8) & 0xFF;
                            sumR += (sample >> 16) & 0xFF;
                            sumA += (sample >> 24) & 0xFF;
                        }

                        blurred[(y * width) + x] = ((sumA / window) << 24) | ((sumR / window) << 16) |
                                                   ((sumG / window) << 8) | (sumB / window);
                    }
                }

                Marshal.Copy(blurred, 0, targetData.Scan0, blurred.Length);
            }
            finally
            {
                source.UnlockBits(sourceData);
                result.UnlockBits(targetData);
            }

            return result;
        }

        /// <summary>Unsharp mask built on a one-pixel blur.</summary>
        private static Bitmap UnsharpMask(Bitmap source, float amount)
        {
            using Bitmap soft = BoxBlur(source, 1);

            int width = source.Width;
            int height = source.Height;
            var result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            var rectangle = new Rectangle(0, 0, width, height);

            BitmapData sourceData = source.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData softData = soft.LockBits(rectangle, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData targetData = result.LockBits(rectangle, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            try
            {
                int[] sharp = new int[width * height];
                int[] blurred = new int[width * height];

                Marshal.Copy(sourceData.Scan0, sharp, 0, sharp.Length);
                Marshal.Copy(softData.Scan0, blurred, 0, blurred.Length);

                int[] output = new int[sharp.Length];

                for (int i = 0; i < sharp.Length; i++)
                {
                    int original = sharp[i];
                    int smooth = blurred[i];

                    int a = (original >> 24) & 0xFF;
                    int r = Sharpen((original >> 16) & 0xFF, (smooth >> 16) & 0xFF, amount);
                    int g = Sharpen((original >> 8) & 0xFF, (smooth >> 8) & 0xFF, amount);
                    int b = Sharpen(original & 0xFF, smooth & 0xFF, amount);

                    output[i] = (a << 24) | (r << 16) | (g << 8) | b;
                }

                Marshal.Copy(output, 0, targetData.Scan0, output.Length);
            }
            finally
            {
                source.UnlockBits(sourceData);
                soft.UnlockBits(softData);
                result.UnlockBits(targetData);
            }

            return result;
        }

        private static int Sharpen(int original, int smooth, float amount)
        {
            int value = (int)Math.Round(original + ((original - smooth) * amount));
            return Math.Clamp(value, 0, 255);
        }
    }
}
