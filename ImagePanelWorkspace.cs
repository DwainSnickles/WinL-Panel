using System;
using System.Windows.Forms;

namespace WinL
{
    /// <summary>
    /// The borderless workspace form that is hosted inside <see cref="ImagePanel"/>.
    /// It owns nothing but its own controls - a scratchpad that proves the embedded form
    /// receives focus, typing, clicks and layout normally - and it never knows whether it
    /// is being hosted by the panel or shown on its own.
    /// </summary>
    public partial class ImagePanelWorkspace : Form
    {
        public ImagePanelWorkspace()
        {
            InitializeComponent();
        }

        /// <summary>Puts the caret in the first field once the host form is up.</summary>
        public void FocusFirstControl() => txtNote.Focus();

        private void btnAddNote_Click(object? sender, EventArgs e)
        {
            string note = txtNote.Text.Trim();

            if (note.Length == 0)
            {
                txtNote.Focus();
                return;
            }

            if (txtNotes.TextLength > 0)
            {
                txtNotes.AppendText(Environment.NewLine);
            }

            txtNotes.AppendText("\u2022 " + note);

            txtNote.Clear();
            txtNotes.SelectionStart = txtNotes.TextLength;
            txtNotes.ScrollToCaret();
            txtNote.Focus();
        }

        private void txtNote_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            btnAddNote.PerformClick();
        }

        private void chkWrap_CheckedChanged(object? sender, EventArgs e) =>
            txtNotes.WordWrap = chkWrap.Checked;

        private void pnlCard_Paint(object? sender, PaintEventArgs e)
        {
            var border = new Rectangle(0, 0, Math.Max(1, pnlCard.Width - 1), Math.Max(1, pnlCard.Height - 1));

            using var pen = new Pen(Color.FromArgb(45, 58, 78));
            e.Graphics.DrawRectangle(pen, border);
        }
    }
}
