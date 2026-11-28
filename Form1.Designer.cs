namespace WinL
{
    partial class Form1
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            imagePanel1 = new ImagePanel();
            richTextBox1 = new RichTextBox();
            button1 = new Button();
            imagePanel1.SuspendLayout();
            SuspendLayout();
            // 
            // imagePanel1
            // 
            imagePanel1.BackColor = Color.FromArgb(0, 176, 80);
            imagePanel1.BackgroundStyle = ImagePanel.LBackgroundStyle.Image;
            imagePanel1.ColorBrightness = -7;
            imagePanel1.ColorFillMode = ColorFill.FillMode.Vertical;
            imagePanel1.ColorPalette = "FF1388FF;FFF2F8FD;FF3282CC;FF407AB0;FFE7F1FB";
            imagePanel1.Controls.Add(richTextBox1);
            imagePanel1.ForeColor = Color.White;
            imagePanel1.ImagePanY = 29;
            imagePanel1.ImageSharpen = 85;
            imagePanel1.Location = new Point(0, 0);
            imagePanel1.MinimumSize = new Size(180, 140);
            imagePanel1.Name = "imagePanel1";
            imagePanel1.SideWidth = 215;
            imagePanel1.Size = new Size(742, 520);
            imagePanel1.SourceImage = (Image)resources.GetObject("imagePanel1.SourceImage");
            imagePanel1.SourceImagePath = "E:\\Downloads\\Designer (3).png";
            imagePanel1.TabIndex = 0;
            // 
            // richTextBox1
            // 
            richTextBox1.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            richTextBox1.Location = new Point(233, 146);
            richTextBox1.Name = "richTextBox1";
            richTextBox1.Size = new Size(506, 374);
            richTextBox1.TabIndex = 2;
            richTextBox1.Text = resources.GetString("richTextBox1.Text");
            // 
            // button1
            // 
            button1.Location = new Point(664, 531);
            button1.Name = "button1";
            button1.Size = new Size(75, 23);
            button1.TabIndex = 1;
            button1.Text = "Next >>";
            button1.UseVisualStyleBackColor = true;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(784, 566);
            Controls.Add(button1);
            Controls.Add(imagePanel1);
            MinimumSize = new Size(560, 420);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "OMG what the \"L\"";
            imagePanel1.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private ImagePanel imagePanel1;
        private RichTextBox richTextBox1;
        private Button button1;
    }
}
