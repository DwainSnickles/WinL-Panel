namespace WinL
{
    partial class ImagePanelWorkspace
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnlBody = new Panel();
            pnlCard = new Panel();
            txtNotes = new TextBox();
            chkWrap = new CheckBox();
            btnAddNote = new Button();
            txtNote = new TextBox();
            lblCardHint = new Label();
            lblCardTitle = new Label();
            pnlHeader = new Panel();
            pnlHeaderRule = new Panel();
            lblTitle = new Label();
            lblCaption = new Label();
            pnlBody.SuspendLayout();
            pnlCard.SuspendLayout();
            pnlHeader.SuspendLayout();
            SuspendLayout();
            // 
            // pnlBody
            // 
            pnlBody.BackColor = Color.FromArgb(17, 23, 33);
            pnlBody.Controls.Add(pnlCard);
            pnlBody.Dock = DockStyle.Fill;
            pnlBody.Location = new Point(0, 58);
            pnlBody.Name = "pnlBody";
            pnlBody.Padding = new Padding(16, 14, 16, 16);
            pnlBody.Size = new Size(801, 514);
            pnlBody.TabIndex = 2;
            // 
            // pnlCard
            // 
            pnlCard.BackColor = Color.FromArgb(23, 31, 44);
            pnlCard.Controls.Add(txtNotes);
            pnlCard.Controls.Add(chkWrap);
            pnlCard.Controls.Add(btnAddNote);
            pnlCard.Controls.Add(txtNote);
            pnlCard.Controls.Add(lblCardHint);
            pnlCard.Controls.Add(lblCardTitle);
            pnlCard.Dock = DockStyle.Fill;
            pnlCard.Location = new Point(16, 14);
            pnlCard.Name = "pnlCard";
            pnlCard.Size = new Size(769, 484);
            pnlCard.TabIndex = 0;
            pnlCard.Paint += pnlCard_Paint;
            // 
            // txtNotes
            // 
            txtNotes.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            txtNotes.BackColor = Color.FromArgb(15, 21, 30);
            txtNotes.BorderStyle = BorderStyle.FixedSingle;
            txtNotes.Font = new Font("Segoe UI", 9F);
            txtNotes.ForeColor = Color.FromArgb(226, 232, 240);
            txtNotes.Location = new Point(20, 130);
            txtNotes.Multiline = true;
            txtNotes.Name = "txtNotes";
            txtNotes.ReadOnly = true;
            txtNotes.ScrollBars = ScrollBars.Vertical;
            txtNotes.Size = new Size(729, 334);
            txtNotes.TabIndex = 4;
            // 
            // chkWrap
            // 
            chkWrap.AutoSize = true;
            chkWrap.BackColor = Color.Transparent;
            chkWrap.Checked = true;
            chkWrap.CheckState = CheckState.Checked;
            chkWrap.ForeColor = Color.FromArgb(226, 232, 240);
            chkWrap.Location = new Point(20, 102);
            chkWrap.Name = "chkWrap";
            chkWrap.Size = new Size(88, 19);
            chkWrap.TabIndex = 3;
            chkWrap.Text = "Wrap notes";
            chkWrap.UseVisualStyleBackColor = false;
            chkWrap.CheckedChanged += chkWrap_CheckedChanged;
            // 
            // btnAddNote
            // 
            btnAddNote.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAddNote.BackColor = Color.FromArgb(30, 38, 52);
            btnAddNote.Cursor = Cursors.Hand;
            btnAddNote.FlatAppearance.BorderColor = Color.FromArgb(52, 66, 88);
            btnAddNote.FlatStyle = FlatStyle.Flat;
            btnAddNote.Font = new Font("Segoe UI", 9F);
            btnAddNote.ForeColor = Color.FromArgb(0, 200, 255);
            btnAddNote.Location = new Point(653, 68);
            btnAddNote.Name = "btnAddNote";
            btnAddNote.Size = new Size(96, 28);
            btnAddNote.TabIndex = 2;
            btnAddNote.Text = "Add note";
            btnAddNote.UseVisualStyleBackColor = false;
            btnAddNote.Click += btnAddNote_Click;
            // 
            // txtNote
            // 
            txtNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtNote.BackColor = Color.FromArgb(15, 21, 30);
            txtNote.BorderStyle = BorderStyle.FixedSingle;
            txtNote.Font = new Font("Segoe UI", 9F);
            txtNote.ForeColor = Color.FromArgb(226, 232, 240);
            txtNote.Location = new Point(20, 70);
            txtNote.Name = "txtNote";
            txtNote.PlaceholderText = "Type a note, then press Enter";
            txtNote.Size = new Size(625, 23);
            txtNote.TabIndex = 1;
            txtNote.KeyDown += txtNote_KeyDown;
            // 
            // lblCardHint
            // 
            lblCardHint.AutoSize = true;
            lblCardHint.Font = new Font("Segoe UI", 8.25F);
            lblCardHint.ForeColor = Color.FromArgb(148, 163, 184);
            lblCardHint.Location = new Point(20, 38);
            lblCardHint.Name = "lblCardHint";
            lblCardHint.Size = new Size(321, 13);
            lblCardHint.TabIndex = 5;
            lblCardHint.Text = "These controls live inside the form hosted by the ImagePanel.";
            // 
            // lblCardTitle
            // 
            lblCardTitle.AutoSize = true;
            lblCardTitle.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblCardTitle.ForeColor = Color.FromArgb(0, 200, 255);
            lblCardTitle.Location = new Point(20, 18);
            lblCardTitle.Name = "lblCardTitle";
            lblCardTitle.Size = new Size(89, 13);
            lblCardTitle.TabIndex = 6;
            lblCardTitle.Text = "SCRATCHPAD";
            // 
            // pnlHeader
            // 
            pnlHeader.BackColor = Color.FromArgb(22, 29, 41);
            pnlHeader.Controls.Add(pnlHeaderRule);
            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblCaption);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Name = "pnlHeader";
            pnlHeader.Size = new Size(801, 58);
            pnlHeader.TabIndex = 1;
            // 
            // pnlHeaderRule
            // 
            pnlHeaderRule.BackColor = Color.FromArgb(45, 58, 78);
            pnlHeaderRule.Dock = DockStyle.Bottom;
            pnlHeaderRule.Location = new Point(0, 57);
            pnlHeaderRule.Name = "pnlHeaderRule";
            pnlHeaderRule.Size = new Size(801, 1);
            pnlHeaderRule.TabIndex = 0;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(0, 200, 255);
            lblTitle.Location = new Point(20, 11);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(93, 17);
            lblTitle.TabIndex = 1;
            lblTitle.Text = "WORKSPACE";
            // 
            // lblCaption
            // 
            lblCaption.AutoSize = true;
            lblCaption.Font = new Font("Segoe UI", 8.25F);
            lblCaption.ForeColor = Color.FromArgb(148, 163, 184);
            lblCaption.Location = new Point(20, 33);
            lblCaption.Name = "lblCaption";
            lblCaption.Size = new Size(262, 13);
            lblCaption.TabIndex = 2;
            lblCaption.Text = "Borderless form hosted inside the ImagePanel on Form1";
            // 
            // ImagePanelWorkspace
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(17, 23, 33);
            ClientSize = new Size(801, 572);
            Controls.Add(pnlBody);
            Controls.Add(pnlHeader);
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.None;
            Name = "ImagePanelWorkspace";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "ImagePanel Workspace";
            pnlBody.ResumeLayout(false);
            pnlCard.ResumeLayout(false);
            pnlCard.PerformLayout();
            pnlHeader.ResumeLayout(false);
            pnlHeader.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlBody;
        private Panel pnlCard;
        private TextBox txtNotes;
        private CheckBox chkWrap;
        private Button btnAddNote;
        private TextBox txtNote;
        private Label lblCardHint;
        private Label lblCardTitle;
        private Panel pnlHeader;
        private Panel pnlHeaderRule;
        private Label lblTitle;
        private Label lblCaption;
    }
}
