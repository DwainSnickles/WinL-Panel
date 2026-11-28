#nullable enable

using System.ComponentModel;

namespace WinL
{
    partial class EditorMaster
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer? components = null;

        private void InitializeComponent()
        {
            components = new Container();
            pnlTop = new Panel();
            lblMasterTitle = new Label();
            pnlStyle = new Panel();
            lblBackgroundStyle = new Label();
            rbNone = new RadioButton();
            rbColors = new RadioButton();
            rbImage = new RadioButton();
            btnUndo = new Button();
            btnRedo = new Button();
            btnDone = new Button();
            btnMasterInfo = new Button();
            pnlBody = new Panel();
            pnlColors = new Panel();
            colorsEditor = new ColorsEditor();
            pnlImages = new Panel();
            imagesEditor = new ImagesEditor();
            vScrollMaster = new TechScrollBar();
            btnMasterRestore = new Button();
            toolTipMaster = new ToolTip(components);
            pnlTop.SuspendLayout();
            pnlStyle.SuspendLayout();
            pnlBody.SuspendLayout();
            pnlColors.SuspendLayout();
            pnlImages.SuspendLayout();
            SuspendLayout();
            // 
            // pnlTop
            // 
            pnlTop.BackColor = Color.FromArgb(22, 29, 41);
            pnlTop.Controls.Add(lblMasterTitle);
            pnlTop.Controls.Add(pnlStyle);
            pnlTop.Controls.Add(btnDone);
            pnlTop.Controls.Add(btnMasterInfo);
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Location = new Point(0, 0);
            pnlTop.Name = "pnlTop";
            pnlTop.Size = new Size(634, 39);
            pnlTop.TabIndex = 0;
            // 
            // lblMasterTitle
            // 
            lblMasterTitle.AutoSize = true;
            lblMasterTitle.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblMasterTitle.ForeColor = Color.FromArgb(0, 200, 255);
            lblMasterTitle.Location = new Point(14, 16);
            lblMasterTitle.Name = "lblMasterTitle";
            lblMasterTitle.Size = new Size(81, 13);
            lblMasterTitle.TabIndex = 0;
            lblMasterTitle.Text = "IMAGE PANEL";
            toolTipMaster.SetToolTip(lblMasterTitle, "The panel you are editing: the colour panel or the image panel.");
            // 
            // pnlStyle
            // 
            pnlStyle.AutoSize = true;
            pnlStyle.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            pnlStyle.BackColor = Color.Transparent;
            pnlStyle.Controls.Add(lblBackgroundStyle);
            pnlStyle.Controls.Add(rbNone);
            pnlStyle.Controls.Add(rbColors);
            pnlStyle.Controls.Add(rbImage);
            pnlStyle.Controls.Add(btnUndo);
            pnlStyle.Controls.Add(btnRedo);
            pnlStyle.ForeColor = Color.FromArgb(226, 236, 248);
            pnlStyle.Location = new Point(110, 9);
            pnlStyle.Name = "pnlStyle";
            pnlStyle.Size = new Size(385, 27);
            pnlStyle.TabIndex = 0;
            // 
            // lblBackgroundStyle
            // 
            lblBackgroundStyle.AutoSize = true;
            lblBackgroundStyle.BackColor = Color.Transparent;
            lblBackgroundStyle.ForeColor = Color.FromArgb(150, 175, 205);
            lblBackgroundStyle.Location = new Point(0, 4);
            lblBackgroundStyle.Name = "lblBackgroundStyle";
            lblBackgroundStyle.Size = new Size(133, 15);
            lblBackgroundStyle.TabIndex = 0;
            lblBackgroundStyle.Text = "Select Background Style";
            toolTipMaster.SetToolTip(lblBackgroundStyle, "What fills the L: nothing, the palette colours, or a picture.");
            // 
            // rbNone
            // 
            rbNone.AutoSize = true;
            rbNone.BackColor = Color.Transparent;
            rbNone.Checked = true;
            rbNone.ForeColor = Color.FromArgb(226, 236, 248);
            rbNone.Location = new Point(136, 2);
            rbNone.Name = "rbNone";
            rbNone.Size = new Size(54, 19);
            rbNone.TabIndex = 1;
            rbNone.TabStop = true;
            rbNone.Text = "None";
            toolTipMaster.SetToolTip(rbNone, "Plain BackColor, no fill.");
            rbNone.UseVisualStyleBackColor = false;
            rbNone.CheckedChanged += StyleRadio_CheckedChanged;
            // 
            // rbColors
            // 
            rbColors.AutoSize = true;
            rbColors.BackColor = Color.Transparent;
            rbColors.ForeColor = Color.FromArgb(226, 236, 248);
            rbColors.Location = new Point(194, 2);
            rbColors.Name = "rbColors";
            rbColors.Size = new Size(59, 19);
            rbColors.TabIndex = 2;
            rbColors.Text = "Colors";
            toolTipMaster.SetToolTip(rbColors, "Fill the L with the colour palette.");
            rbColors.UseVisualStyleBackColor = false;
            rbColors.CheckedChanged += StyleRadio_CheckedChanged;
            // 
            // rbImage
            // 
            rbImage.AutoSize = true;
            rbImage.BackColor = Color.Transparent;
            rbImage.ForeColor = Color.FromArgb(226, 236, 248);
            rbImage.Location = new Point(254, 2);
            rbImage.Name = "rbImage";
            rbImage.Size = new Size(58, 19);
            rbImage.TabIndex = 3;
            rbImage.Text = "Image";
            toolTipMaster.SetToolTip(rbImage, "Fill the L with a picture.");
            rbImage.UseVisualStyleBackColor = false;
            rbImage.CheckedChanged += StyleRadio_CheckedChanged;
            // 
            // btnUndo
            // 
            btnUndo.FlatStyle = FlatStyle.Flat;
            btnUndo.Font = new Font("Segoe MDL2 Assets", 12F);
            btnUndo.Location = new Point(322, 2);
            btnUndo.Name = "btnUndo";
            btnUndo.Size = new Size(28, 22);
            btnUndo.TabIndex = 4;
            btnUndo.Text = "";
            toolTipMaster.SetToolTip(btnUndo, "Undo the last change. Red means there is nothing to undo.");
            btnUndo.UseVisualStyleBackColor = true;
            btnUndo.Click += btnUndo_Click;
            // 
            // btnRedo
            // 
            btnRedo.FlatStyle = FlatStyle.Flat;
            btnRedo.Font = new Font("Segoe MDL2 Assets", 12F);
            btnRedo.Location = new Point(354, 2);
            btnRedo.Name = "btnRedo";
            btnRedo.Size = new Size(28, 22);
            btnRedo.TabIndex = 5;
            btnRedo.Text = "";
            toolTipMaster.SetToolTip(btnRedo, "Redo the change you undid. Red means there is nothing to redo.");
            btnRedo.UseVisualStyleBackColor = true;
            btnRedo.Click += btnRedo_Click;
            // 
            // btnDone
            // 
            btnDone.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDone.BackColor = Color.FromArgb(0, 120, 212);
            btnDone.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 255);
            btnDone.FlatStyle = FlatStyle.Flat;
            btnDone.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            btnDone.ForeColor = Color.White;
            btnDone.Location = new Point(522, 10);
            btnDone.Name = "btnDone";
            btnDone.Size = new Size(74, 24);
            btnDone.TabIndex = 2;
            btnDone.Text = "Done";
            toolTipMaster.SetToolTip(btnDone, "Collapse the panel to its small button so you see the surface as it runs. Drag that button if it is in the way.");
            btnDone.UseVisualStyleBackColor = false;
            btnDone.Click += btnDone_Click;
            // 
            // btnMasterInfo
            // 
            btnMasterInfo.BackColor = Color.FromArgb(30, 38, 52);
            btnMasterInfo.FlatAppearance.BorderColor = Color.FromArgb(62, 80, 104);
            btnMasterInfo.FlatStyle = FlatStyle.Flat;
            btnMasterInfo.Font = new Font("Elephant", 8.999999F, FontStyle.Bold, GraphicsUnit.Point, 0);
            btnMasterInfo.ForeColor = Color.White;
            btnMasterInfo.Image = Properties.Resources.Minimize24Black;
            btnMasterInfo.Location = new Point(604, 8);
            btnMasterInfo.Name = "btnMasterInfo";
            btnMasterInfo.Size = new Size(26, 24);
            btnMasterInfo.TabIndex = 3;
            btnMasterInfo.TextAlign = ContentAlignment.TopCenter;
            toolTipMaster.SetToolTip(btnMasterInfo, "Collapse the panel to this button. Click the small button to open it back to its last size.");
            btnMasterInfo.UseVisualStyleBackColor = false;
            btnMasterInfo.Click += btnMasterInfo_Click;
            // 
            // pnlBody
            // 
            pnlBody.BackColor = Color.FromArgb(16, 21, 30);
            pnlBody.Controls.Add(pnlColors);
            pnlBody.Controls.Add(pnlImages);
            pnlBody.Location = new Point(0, 84);
            pnlBody.Name = "pnlBody";
            pnlBody.Size = new Size(634, 351);
            pnlBody.TabIndex = 1;
            // 
            // pnlColors
            // 
            pnlColors.BackColor = Color.FromArgb(20, 26, 37);
            pnlColors.Controls.Add(colorsEditor);
            pnlColors.Location = new Point(7, 6);
            pnlColors.Name = "pnlColors";
            pnlColors.Size = new Size(614, 331);
            pnlColors.TabIndex = 1;
            pnlColors.Visible = false;
            // 
            // colorsEditor
            // 
            colorsEditor.BackColor = Color.FromArgb(20, 26, 37);
            colorsEditor.Font = new Font("Segoe UI", 9F);
            colorsEditor.ForeColor = Color.FromArgb(226, 232, 240);
            colorsEditor.Location = new Point(7, 3);
            colorsEditor.Name = "colorsEditor";
            colorsEditor.Size = new Size(614, 374);
            colorsEditor.TabIndex = 4;
            // 
            // pnlImages
            // 
            pnlImages.BackColor = Color.FromArgb(20, 26, 37);
            pnlImages.Controls.Add(imagesEditor);
            pnlImages.Location = new Point(10, 94);
            pnlImages.Name = "pnlImages";
            pnlImages.Size = new Size(614, 331);
            pnlImages.TabIndex = 2;
            pnlImages.Visible = false;
            // 
            // imagesEditor
            // 
            imagesEditor.BackColor = Color.FromArgb(20, 26, 37);
            imagesEditor.Dock = DockStyle.Fill;
            imagesEditor.Font = new Font("Segoe UI", 9F);
            imagesEditor.ForeColor = Color.FromArgb(226, 232, 240);
            imagesEditor.Location = new Point(0, 0);
            imagesEditor.Name = "imagesEditor";
            imagesEditor.Size = new Size(614, 331);
            imagesEditor.TabIndex = 0;
            // 
            // vScrollMaster
            // 
            vScrollMaster.BackColor = Color.FromArgb(24, 32, 44);
            vScrollMaster.Location = new Point(608, 90);
            vScrollMaster.Name = "vScrollMaster";
            vScrollMaster.Size = new Size(14, 320);
            vScrollMaster.TabIndex = 5;
            vScrollMaster.TabStop = false;
            vScrollMaster.Visible = false;
            vScrollMaster.ValueChanged += vScrollMaster_ValueChanged;
            // 
            // btnMasterRestore
            // 
            btnMasterRestore.BackColor = Color.FromArgb(22, 29, 41);
            btnMasterRestore.Dock = DockStyle.Fill;
            btnMasterRestore.FlatAppearance.BorderColor = Color.FromArgb(0, 200, 255);
            btnMasterRestore.FlatStyle = FlatStyle.Flat;
            btnMasterRestore.Font = new Font("Segoe MDL2 Assets", 11F);
            btnMasterRestore.ForeColor = Color.FromArgb(0, 200, 255);
            btnMasterRestore.Location = new Point(0, 0);
            btnMasterRestore.Name = "btnMasterRestore";
            btnMasterRestore.Size = new Size(634, 435);
            btnMasterRestore.TabIndex = 4;
            btnMasterRestore.Text = "";
            toolTipMaster.SetToolTip(btnMasterRestore, "Restore the appearance panel. Drag to move it.");
            btnMasterRestore.UseVisualStyleBackColor = false;
            btnMasterRestore.Visible = false;
            btnMasterRestore.Click += btnMasterRestore_Click;
            // 
            // EditorMaster
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(16, 21, 30);
            Controls.Add(pnlTop);
            Controls.Add(pnlBody);
            Controls.Add(vScrollMaster);
            Controls.Add(btnMasterRestore);
            Name = "EditorMaster";
            Size = new Size(634, 435);
            pnlTop.ResumeLayout(false);
            pnlTop.PerformLayout();
            pnlStyle.ResumeLayout(false);
            pnlStyle.PerformLayout();
            pnlBody.ResumeLayout(false);
            pnlColors.ResumeLayout(false);
            pnlImages.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Panel pnlTop = null!;
        private Label lblMasterTitle = null!;
        private Panel pnlStyle = null!;
        private Label lblBackgroundStyle = null!;
        private RadioButton rbNone = null!;
        private RadioButton rbColors = null!;
        private RadioButton rbImage = null!;
        private Button btnUndo = null!;
        private Button btnRedo = null!;
        private Button btnDone = null!;
        private Button btnMasterInfo = null!;
        private Panel pnlBody = null!;
        private Panel pnlColors = null!;
        private ColorsEditor colorsEditor = null!;
        private Panel pnlImages = null!;
        private ImagesEditor imagesEditor = null!;
        private TechScrollBar vScrollMaster = null!;
        private Button btnMasterRestore = null!;
        private ToolTip toolTipMaster = null!;
    }

    /// <summary>Disposes the field declarations' designer container.</summary>
    public partial class EditorMaster
    {
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
