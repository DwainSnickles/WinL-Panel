#nullable enable

using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// The workspace side of the panel. The panel is an ordinary child control of the host
    /// form, and a borderless <see cref="Form"/> is parented inside it. The form is a real
    /// child window of the panel, so its controls keep their own focus, input and painting,
    /// while the panel keeps painting the L around it.
    /// </summary>
    public partial class ImagePanel
    {
        private Form? _workspace;

        /// <summary>
        /// The borderless form currently hosted inside the panel, or null. It is created and
        /// parented at runtime, so the WinForms designer never sees or serializes it.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Form? Workspace => _workspace;

        /// <summary>
        /// Hosts a borderless form inside the panel, in the space the L leaves free. The form
        /// becomes a child window of the panel: it is not a top-level window, it has no border,
        /// and it is laid out again on every resize and geometry change.
        /// </summary>
        public void HostWorkspace(Form workspace)
        {
            ArgumentNullException.ThrowIfNull(workspace);

            if (ReferenceEquals(_workspace, workspace))
            {
                LayoutWorkspace();
                return;
            }

            if (_workspace is not null)
            {
                DismissWorkspace();
            }

            // A hosted form is a child window: these have to be in place before its handle is
            // created, and TopLevel in particular cannot be changed once that handle exists.
            workspace.FormBorderStyle = FormBorderStyle.None;
            workspace.StartPosition = FormStartPosition.Manual;
            workspace.Dock = DockStyle.None;
            workspace.TopLevel = false;

            _workspace = workspace;
            Controls.Add(workspace);
            workspace.Visible = true;

            LayoutWorkspace();
            KeepEditorAboveWorkspace();
        }

        /// <summary>Takes the hosted form out of the panel and leaves it undisplayed.</summary>
        public void DismissWorkspace()
        {
            Form? workspace = _workspace;

            if (workspace is null)
            {
                return;
            }

            _workspace = null;
            workspace.Visible = false;
            Controls.Remove(workspace);
        }

        /// <summary>
        /// Places the workspace in the notch of the L - right of the side arm and under the top
        /// arm - so the gradient still frames it. The one-pixel inset keeps the L's outline
        /// visible all the way round.
        /// </summary>
        private void LayoutWorkspace()
        {
            Form? workspace = _workspace;

            if (workspace is null || workspace.IsDisposed || Width < 8 || Height < 8)
            {
                return;
            }

            // BuildShapePath stops one pixel short of the control's edge; the workspace does
            // the same so the outline is never covered.
            int right = Math.Max(2, Width - 1);
            int bottom = Math.Max(2, Height - 1);
            int left = Math.Clamp(ShapeSideWidth, 0, Math.Max(0, right - 2));
            int top = Math.Clamp(ShapeTopHeight, 0, Math.Max(0, bottom - 2));

            var bounds = new Rectangle(
                left,
                top,
                Math.Max(1, right - left),
                Math.Max(1, bottom - top));

            if (workspace.Bounds != bounds)
            {
                workspace.Bounds = bounds;
            }

            ApplyWorkspaceRegion(workspace);
        }

        /// <summary>
        /// Rounds only the workspace's upper-left corner, where it meets the L's inside corner.
        /// The other three corners are square because the arms there are straight.
        /// </summary>
        private void ApplyWorkspaceRegion(Form workspace)
        {
            if (workspace.Width <= 0 || workspace.Height <= 0)
            {
                return;
            }

            var bounds = new Rectangle(0, 0, workspace.Width, workspace.Height);
            int radius = Math.Clamp(RadiusInside, 0, Math.Min(bounds.Width, bounds.Height) / 2);

            using var path = new GraphicsPath();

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

            Region? previous = workspace.Region;
            workspace.Region = new Region(path);
            previous?.Dispose();
        }

        /// <summary>
        /// The appearance panel is the panel's own chrome, so it stays in front of the form
        /// hosted in the notch whenever it is shown.
        /// </summary>
        private void KeepEditorAboveWorkspace()
        {
            if (editorMaster is not null)
            {
                editorMaster.BringToFront();
            }
        }
    }
}
