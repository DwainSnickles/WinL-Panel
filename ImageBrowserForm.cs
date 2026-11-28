using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// A standalone Windows-style image browser for use by WinForms design-time tools.
    /// It returns the selected image path; it does not modify or load images into the host control.
    /// </summary>
    public sealed class ImageBrowserForm : Form
    {
        private static readonly string[] ImageExtensions =
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp"
        };

        /// <summary>The Open button's caption while nothing is selected.</summary>
        private static readonly Color DisabledCaption = Color.FromArgb(248, 113, 113);

        private readonly TreeView _folders = new();
        private readonly ListView _images = new();
        private readonly ImageList _thumbnails = new();
        private readonly TextBox _address = new();
        private readonly TextBox _fileName = new();
        private readonly Label _status = new();
        private readonly Button _open = new();
        private string? _selectedPath;
        private bool _loadingFolders;
        private List<(ListViewItem Item, string Path)>? _pendingThumbnails;
        private CancellationTokenSource? _thumbnailCancellation;
        private int _thumbnailGeneration;

        public ImageBrowserForm() : this(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures))
        {
        }

        public ImageBrowserForm(string? initialDirectory)
        {
            Text = "Select an Image";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(600, 380);
            Size = new Size(760, 480);
            BackColor = Color.FromArgb(30, 41, 59);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Segoe UI", 9F);
            ShowInTaskbar = false;
            MinimizeBox = false;
            // The editor shows this window modeless, where AcceptButton/CancelButton and
            // their Enter/Esc shortcuts do not apply, so the keys are handled directly.
            KeyPreview = true;

            BuildLayout();
            BuildFolderTree();

            string start = ValidDirectory(initialDirectory)
                ? initialDirectory!
                : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

            if (!ValidDirectory(start))
                start = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            NavigateTo(start);
        }

        /// <summary>The full path of the image accepted by the user, or null if cancelled.</summary>
        public string? SelectedImagePath => _selectedPath;

        private void BuildLayout()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(8),
                BackColor = BackColor
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            Controls.Add(root);

            var addressBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                BackColor = BackColor
            };
            addressBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
            addressBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            addressBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
            root.Controls.Add(addressBar, 0, 0);

            var up = MakeButton("Up");
            up.Click += (_, _) =>
            {
                try
                {
                    var parent = Directory.GetParent(_address.Text);
                    if (parent != null) NavigateTo(parent.FullName);
                }
                catch { }
            };
            addressBar.Controls.Add(up, 0, 0);

            _address.Dock = DockStyle.Fill;
            _address.BorderStyle = BorderStyle.FixedSingle;
            _address.BackColor = Color.FromArgb(20, 26, 37);
            _address.ForeColor = ForeColor;
            _address.Margin = new Padding(4, 3, 4, 3);
            _address.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    NavigateTo(_address.Text);
                    e.SuppressKeyPress = true;
                }
            };
            addressBar.Controls.Add(_address, 1, 0);

            var refresh = MakeButton("Refresh");
            refresh.Click += (_, _) => NavigateTo(_address.Text);
            addressBar.Controls.Add(refresh, 2, 0);

            // Size before SplitterDistance: the setter rejects a distance wider than the
            // container, and a newly created SplitContainer is only 150 px across.
            var content = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Size = new Size(744, 400),
                SplitterDistance = 200,
                BackColor = BackColor,
                FixedPanel = FixedPanel.Panel1
            };
            root.Controls.Add(content, 0, 1);

            _folders.Dock = DockStyle.Fill;
            _folders.BorderStyle = BorderStyle.FixedSingle;
            _folders.BackColor = Color.FromArgb(20, 26, 37);
            _folders.ForeColor = ForeColor;
            _folders.HideSelection = false;
            _folders.BeforeExpand += Folders_BeforeExpand;
            _folders.AfterSelect += (_, e) =>
            {
                if (e.Node?.Tag is string path && Directory.Exists(path))
                    NavigateTo(path);
            };
            content.Panel1.Controls.Add(_folders);

            _thumbnails.ImageSize = new Size(32, 32);
            _thumbnails.ColorDepth = ColorDepth.Depth32Bit;
            _images.Dock = DockStyle.Fill;
            _images.View = View.Details;
            _images.SmallImageList = _thumbnails;
            _images.MultiSelect = false;
            _images.HideSelection = false;
            _images.FullRowSelect = true;
            _images.BackColor = Color.FromArgb(20, 26, 37);
            _images.ForeColor = ForeColor;
            _images.BorderStyle = BorderStyle.FixedSingle;
            _images.Columns.Add("File name", 240);
            _images.Columns.Add("File size", 95, HorizontalAlignment.Right);
            _images.Columns.Add("Dimensions", 110);
            _images.SelectedIndexChanged += Images_SelectedIndexChanged;
            _images.DoubleClick += (_, _) => AcceptSelection();
            content.Panel2.Controls.Add(_images);

            _status.Dock = DockStyle.Fill;
            _status.ForeColor = Color.FromArgb(148, 163, 184);
            _status.TextAlign = ContentAlignment.MiddleLeft;
            root.Controls.Add(_status, 0, 2);

            var bottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = BackColor
            };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82));
            root.Controls.Add(bottom, 0, 3);

            var nameLabel = new Label
            {
                Text = "File name:",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = ForeColor
            };
            bottom.Controls.Add(nameLabel, 0, 0);

            _fileName.Dock = DockStyle.Fill;
            _fileName.Margin = new Padding(3, 8, 8, 5);
            _fileName.BackColor = Color.FromArgb(20, 26, 37);
            _fileName.ForeColor = ForeColor;
            _fileName.BorderStyle = BorderStyle.FixedSingle;
            bottom.Controls.Add(_fileName, 1, 0);

            _open.Text = "Open";
            _open.Dock = DockStyle.Fill;
            _open.Margin = new Padding(3, 5, 3, 5);
            _open.Enabled = false;
            _open.ForeColor = DisabledCaption;
            _open.EnabledChanged += (_, _) =>
                _open.ForeColor = _open.Enabled ? ForeColor : DisabledCaption;
            _open.Paint += PaintDisabledCaption;
            _open.Click += (_, _) => AcceptSelection();
            bottom.Controls.Add(_open, 2, 0);

            var cancel = MakeButton("Cancel");
            cancel.Dock = DockStyle.Fill;
            cancel.Margin = new Padding(3, 5, 3, 5);
            cancel.DialogResult = DialogResult.Cancel;
            // DialogResult only closes the form under ShowDialog; the editor now shows this
            // window modeless, so the button has to close it explicitly.
            cancel.Click += (_, _) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            bottom.Controls.Add(cancel, 3, 0);

            AcceptButton = _open;
            CancelButton = cancel;

            _status.Text = "Choose an image.";
        }

        private Button MakeButton(string text)
        {
            return new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = ForeColor,
                UseVisualStyleBackColor = false,
                FlatAppearance = { BorderColor = Color.FromArgb(51, 65, 85) },
                Margin = new Padding(2)
            };
        }

        /// <summary>
        /// A disabled button normally has its caption greyed by the system renderer, which loses
        /// the red. While Open is disabled the flat button is repainted with the red caption.
        /// </summary>
        private void PaintDisabledCaption(object? sender, PaintEventArgs e)
        {
            if (_open.Enabled)
            {
                return;
            }

            Rectangle bounds = _open.ClientRectangle;

            using var background = new SolidBrush(_open.BackColor);
            using var border = new Pen(_open.FlatAppearance.BorderColor);

            e.Graphics.FillRectangle(background, bounds);
            e.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
            TextRenderer.DrawText(
                e.Graphics,
                _open.Text,
                _open.Font,
                bounds,
                DisabledCaption,
                _open.BackColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void BuildFolderTree()
        {
            _loadingFolders = true;
            _folders.BeginUpdate();
            try
            {
                _folders.Nodes.Clear();

                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (!drive.IsReady) continue;

                    var node = new TreeNode(drive.Name) { Tag = drive.RootDirectory.FullName };
                    AddDummyIfHasDirectories(node, drive.RootDirectory.FullName);
                    _folders.Nodes.Add(node);
                }

            }
            catch
            {
                // Some removable or protected drives may disappear while the tree is built.
            }
            finally
            {
                _folders.EndUpdate();
                _loadingFolders = false;
            }
        }

        private void Folders_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
        {
            if (_loadingFolders || e.Node == null || e.Node.Nodes.Count != 1 ||
                e.Node.Nodes[0].Tag is not null)
                return;

            string? path = e.Node.Tag as string;
            if (path == null) return;

            _loadingFolders = true;
            e.Node.Nodes.Clear();
            try
            {
                foreach (string directory in SafeDirectories(path))
                {
                    var child = new TreeNode(Path.GetFileName(directory)) { Tag = directory };
                    AddDummyIfHasDirectories(child, directory);
                    e.Node.Nodes.Add(child);
                }
            }
            finally
            {
                _loadingFolders = false;
            }
        }

        private static void AddDummyIfHasDirectories(TreeNode node, string path)
        {
            if (SafeDirectories(path).Any())
                node.Nodes.Add(new TreeNode("..."));
        }

        private static string[] SafeDirectories(string path)
        {
            try { return Directory.GetDirectories(path); }
            catch { return Array.Empty<string>(); }
        }

        private void NavigateTo(string path)
        {
            if (!ValidDirectory(path))
            {
                MessageBox.Show(this, "That folder could not be opened.", "Image Browser",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            path = Path.GetFullPath(path);
            _address.Text = path;
            _selectedPath = null;
            _fileName.Clear();
            _open.Enabled = false;
            _thumbnailCancellation?.Cancel();

            var pending = new List<(ListViewItem Item, string Path)>();

            _images.BeginUpdate();
            try
            {
                _images.Items.Clear();
                _thumbnails.Images.Clear();

                // The rows are listed from names and sizes alone; decoding happens on a worker.
                foreach (string file in SafeImageFiles(path))
                {
                    var item = new ListViewItem(Path.GetFileName(file)) { Tag = file };
                    item.SubItems.Add(FormatFileSize(SafeLength(file)));
                    item.SubItems.Add("…");
                    _images.Items.Add(item);
                    pending.Add((item, file));
                }
            }
            finally
            {
                _images.EndUpdate();
            }

            _status.Text = $"{_images.Items.Count} image(s)";
            Text = $"Select an Image — {path}";

            _thumbnailGeneration++;
            _pendingThumbnails = pending;
            StartThumbnailLoad();

            SelectTreeNode(path);
        }

        private static string[] SafeImageFiles(string path)
        {
            try
            {
                return Directory.EnumerateFiles(path)
                    .Where(file => ImageExtensions.Contains(Path.GetExtension(file),
                        StringComparer.OrdinalIgnoreCase))
                    .OrderBy(file => Path.GetFileName(file), StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch { return Array.Empty<string>(); }
        }

        private static string FormatFileSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }
            return unit == 0 ? $"{bytes:N0} {units[unit]}" : $"{size:0.##} {units[unit]}";
        }

        private static Image CreateThumbnail(Image source, Size bounds)
        {
            var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using Graphics graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Color.FromArgb(30, 41, 59));

            float scale = Math.Min((float)bounds.Width / source.Width,
                                   (float)bounds.Height / source.Height);
            int width = Math.Max(1, (int)(source.Width * scale));
            int height = Math.Max(1, (int)(source.Height * scale));
            int x = (bounds.Width - width) / 2;
            int y = (bounds.Height - height) / 2;

            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(source, new Rectangle(x, y, width, height));
            return bitmap;
        }

        private void Images_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_images.SelectedItems.Count == 0) return;

            string? path = _images.SelectedItems[0].Tag as string;
            if (path == null || !File.Exists(path)) return;

            _selectedPath = path;
            _fileName.Text = Path.GetFileName(path);
            _open.Enabled = true;

        }

        private void SelectTreeNode(string path)
        {
            // Select the matching node when it is already present in the visible tree.
            foreach (TreeNode root in _folders.Nodes)
            {
                TreeNode? found = FindNode(root, path);
                if (found != null)
                {
                    _folders.SelectedNode = found;
                    found.EnsureVisible();
                    break;
                }
            }
        }

        private static TreeNode? FindNode(TreeNode node, string path)
        {
            if (node.Tag is string nodePath &&
                string.Equals(Path.GetFullPath(nodePath), Path.GetFullPath(path),
                    StringComparison.OrdinalIgnoreCase))
                return node;

            foreach (TreeNode child in node.Nodes)
            {
                TreeNode? found = FindNode(child, path);
                if (found != null) return found;
            }
            return null;
        }

        private void AcceptSelection()
        {
            if (string.IsNullOrWhiteSpace(_fileName.Text)) return;

            string candidate = Path.Combine(_address.Text, _fileName.Text);
            if (!File.Exists(candidate) ||
                !ImageExtensions.Contains(Path.GetExtension(candidate), StringComparer.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Select an image file from the list.", "Image Browser",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _selectedPath = candidate;
            DialogResult = DialogResult.OK;
            Close();
        }

        private static long SafeLength(string path)
        {
            try { return new FileInfo(path).Length; }
            catch { return 0; }
        }

        /// <summary>
        /// Starts decoding the listed images on a worker thread, so opening a folder with many
        /// large pictures no longer blocks the UI. Results arrive one at a time.
        /// </summary>
        private void StartThumbnailLoad()
        {
            if (_pendingThumbnails is not { Count: > 0 } batch || IsDisposed || !IsHandleCreated)
            {
                // Before the handle exists the list is kept; OnHandleCreated starts the load.
                return;
            }

            _pendingThumbnails = null;
            _thumbnailCancellation?.Dispose();
            _thumbnailCancellation = new CancellationTokenSource();

            CancellationToken token = _thumbnailCancellation.Token;
            int generation = _thumbnailGeneration;
            Size bounds = _thumbnails.ImageSize;

            Task.Run(() => DecodeThumbnails(batch, bounds, generation, token), token);
        }

        private void DecodeThumbnails(
            List<(ListViewItem Item, string Path)> batch,
            Size bounds,
            int generation,
            CancellationToken token)
        {
            foreach ((ListViewItem item, string path) in batch)
            {
                if (token.IsCancellationRequested)
                {
                    return;
                }

                Image? thumbnail = null;
                Size dimensions = Size.Empty;

                try
                {
                    using Image source = Image.FromFile(path);
                    dimensions = source.Size;
                    thumbnail = CreateThumbnail(source, bounds);
                }
                catch
                {
                    // Corrupt, locked or unsupported files simply keep the placeholder.
                }

                if (thumbnail is null)
                {
                    continue;
                }

                try
                {
                    if (IsDisposed || !IsHandleCreated)
                    {
                        thumbnail.Dispose();
                        return;
                    }

                    Image ready = thumbnail;
                    BeginInvoke(() => ApplyThumbnail(item, ready, dimensions, generation));
                }
                catch (InvalidOperationException)
                {
                    // The window closed between the check and the marshal.
                    thumbnail.Dispose();
                    return;
                }
            }
        }

        private void ApplyThumbnail(ListViewItem item, Image thumbnail, Size dimensions, int generation)
        {
            if (generation != _thumbnailGeneration || IsDisposed)
            {
                // The user already moved to another folder; this result is stale.
                thumbnail.Dispose();
                return;
            }

            // The ImageList owns the bitmap from here; it is released with the list.
            _thumbnails.Images.Add(thumbnail);
            item.ImageIndex = _thumbnails.Images.Count - 1;

            if (dimensions.Width > 0 && item.SubItems.Count > 2)
            {
                item.SubItems[2].Text = $"{dimensions.Width} × {dimensions.Height}";
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            StartThumbnailLoad();
        }

        /// <summary>
        /// Enter accepts the highlighted image and Esc cancels. AcceptButton/CancelButton only
        /// work under ShowDialog, and the editor shows this window modeless.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && _open.Enabled)
            {
                _open.PerformClick();
                e.Handled = true;
            }
        }

        private static bool ValidDirectory(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try { return Directory.Exists(path); }
            catch { return false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // StartThumbnailLoad may already have disposed the source when a new
                // batch began; Cancel on a disposed source throws.
                try { _thumbnailCancellation?.Cancel(); }
                catch (ObjectDisposedException) { }
                _thumbnailCancellation?.Dispose();
                _thumbnailCancellation = null;
                _thumbnails.Dispose();
            }
            base.Dispose(disposing);
        }

    }
}
