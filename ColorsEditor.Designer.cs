#nullable enable

namespace WinL
{
    partial class ColorsEditor
    {
        private Button _backSwatch = null!;
        private Label _backHex = null!;
        private GroupBox groupGradient = null!;
        private RadioButton radMode0 = null!;
        private RadioButton radMode1 = null!;
        private RadioButton radMode2 = null!;
        private RadioButton radMode3 = null!;
        private RadioButton radMode4 = null!;
        private RadioButton radMode5 = null!;
        private RadioButton radMode6 = null!;
        private RadioButton radMode7 = null!;
        private Label lblColorMix = null!;
        private Button swatch0 = null!;
        private Label hex0 = null!;
        private Label weightValue0 = null!;
        private Button swatch1 = null!;
        private Label hex1 = null!;
        private Label weightValue1 = null!;
        private Button swatch2 = null!;
        private Label hex2 = null!;
        private Label weightValue2 = null!;
        private Button swatch3 = null!;
        private Label hex3 = null!;
        private Label weightValue3 = null!;
        private Button swatch4 = null!;
        private Label hex4 = null!;
        private Label weightValue4 = null!;
        private Label lblFilters = null!;
        private Label lblBrightness = null!;
        private TechTrackBar _brightness = null!;
        private Label brightnessValue = null!;

        private void InitializeComponent()
        {
            _backSwatch = new Button();
            _backHex = new Label();
            groupGradient = new GroupBox();
            radMode0 = new RadioButton();
            radMode1 = new RadioButton();
            radMode2 = new RadioButton();
            radMode3 = new RadioButton();
            radMode4 = new RadioButton();
            radMode5 = new RadioButton();
            radMode6 = new RadioButton();
            radMode7 = new RadioButton();
            lblColorMix = new Label();
            swatch0 = new Button();
            hex0 = new Label();
            weightValue0 = new Label();
            swatch1 = new Button();
            hex1 = new Label();
            weightValue1 = new Label();
            swatch2 = new Button();
            hex2 = new Label();
            weightValue2 = new Label();
            swatch3 = new Button();
            hex3 = new Label();
            weightValue3 = new Label();
            swatch4 = new Button();
            hex4 = new Label();
            weightValue4 = new Label();
            lblFilters = new Label();
            lblBrightness = new Label();
            _brightness = new TechTrackBar();
            brightnessValue = new Label();
            panel1 = new Panel();
            weight4 = new TechTrackBar();
            weight3 = new TechTrackBar();
            weight2 = new TechTrackBar();
            weight1 = new TechTrackBar();
            weight0 = new TechTrackBar();
            groupGradient.SuspendLayout();
            panel1.SuspendLayout();
            SuspendLayout();
            // 
            // _backSwatch
            // 
            _backSwatch.BackColor = Color.FromArgb(30, 41, 59);
            _backSwatch.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _backSwatch.FlatStyle = FlatStyle.Flat;
            _backSwatch.ForeColor = Color.FromArgb(148, 163, 184);
            _backSwatch.Location = new Point(2, 2);
            _backSwatch.Name = "_backSwatch";
            _backSwatch.Size = new Size(24, 21);
            _backSwatch.TabIndex = 0;
            _backSwatch.Text = "–";
            _backSwatch.UseVisualStyleBackColor = false;
            _backSwatch.Click += BackSwatch_Click;
            // 
            // _backHex
            // 
            _backHex.ForeColor = Color.FromArgb(148, 163, 184);
            _backHex.Location = new Point(36, 6);
            _backHex.Name = "_backHex";
            _backHex.Size = new Size(350, 21);
            _backHex.TabIndex = 1;
            _backHex.Text = "Change Back Color";
            _backHex.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // groupGradient
            // 
            groupGradient.BackColor = Color.FromArgb(20, 26, 37);
            groupGradient.Controls.Add(radMode0);
            groupGradient.Controls.Add(radMode1);
            groupGradient.Controls.Add(radMode2);
            groupGradient.Controls.Add(radMode3);
            groupGradient.Controls.Add(radMode4);
            groupGradient.Controls.Add(radMode5);
            groupGradient.Controls.Add(radMode6);
            groupGradient.Controls.Add(radMode7);
            groupGradient.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            groupGradient.ForeColor = Color.FromArgb(226, 232, 240);
            groupGradient.Location = new Point(6, 32);
            groupGradient.Name = "groupGradient";
            groupGradient.Padding = new Padding(4, 0, 4, 2);
            groupGradient.Size = new Size(380, 64);
            groupGradient.TabIndex = 2;
            groupGradient.TabStop = false;
            groupGradient.Text = "Gradient";
            // 
            // radMode0
            // 
            radMode0.BackColor = Color.Transparent;
            radMode0.Font = new Font("Segoe UI", 8F);
            radMode0.ForeColor = Color.FromArgb(226, 232, 240);
            radMode0.Location = new Point(10, 19);
            radMode0.Name = "radMode0";
            radMode0.Size = new Size(70, 18);
            radMode0.TabIndex = 0;
            radMode0.Tag = 0;
            radMode0.Text = "None";
            radMode0.UseVisualStyleBackColor = false;
            radMode0.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode1
            // 
            radMode1.BackColor = Color.Transparent;
            radMode1.Font = new Font("Segoe UI", 8F);
            radMode1.ForeColor = Color.FromArgb(226, 232, 240);
            radMode1.Location = new Point(88, 19);
            radMode1.Name = "radMode1";
            radMode1.Size = new Size(84, 18);
            radMode1.TabIndex = 1;
            radMode1.Tag = 1;
            radMode1.Text = "Mixed Colors";
            radMode1.UseVisualStyleBackColor = false;
            radMode1.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode2
            // 
            radMode2.BackColor = Color.Transparent;
            radMode2.Font = new Font("Segoe UI", 8F);
            radMode2.ForeColor = Color.FromArgb(226, 232, 240);
            radMode2.Location = new Point(208, 19);
            radMode2.Name = "radMode2";
            radMode2.Size = new Size(70, 18);
            radMode2.TabIndex = 2;
            radMode2.Tag = 2;
            radMode2.Text = "Vertical";
            radMode2.UseVisualStyleBackColor = false;
            radMode2.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode3
            // 
            radMode3.BackColor = Color.Transparent;
            radMode3.Font = new Font("Segoe UI", 8F);
            radMode3.ForeColor = Color.FromArgb(226, 232, 240);
            radMode3.Location = new Point(279, 19);
            radMode3.Name = "radMode3";
            radMode3.Size = new Size(80, 18);
            radMode3.TabIndex = 3;
            radMode3.Tag = 3;
            radMode3.Text = "Horizontal";
            radMode3.UseVisualStyleBackColor = false;
            radMode3.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode4
            // 
            radMode4.BackColor = Color.Transparent;
            radMode4.Font = new Font("Segoe UI", 8F);
            radMode4.ForeColor = Color.FromArgb(226, 232, 240);
            radMode4.Location = new Point(10, 39);
            radMode4.Name = "radMode4";
            radMode4.Size = new Size(72, 18);
            radMode4.TabIndex = 4;
            radMode4.Tag = 4;
            radMode4.Text = "Diagonal";
            radMode4.UseVisualStyleBackColor = false;
            radMode4.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode5
            // 
            radMode5.BackColor = Color.Transparent;
            radMode5.Font = new Font("Segoe UI", 8F);
            radMode5.ForeColor = Color.FromArgb(226, 232, 240);
            radMode5.Location = new Point(88, 39);
            radMode5.Name = "radMode5";
            radMode5.Size = new Size(117, 18);
            radMode5.TabIndex = 5;
            radMode5.Tag = 5;
            radMode5.Text = "Reverse Diagonal";
            radMode5.UseVisualStyleBackColor = false;
            radMode5.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode6
            // 
            radMode6.BackColor = Color.Transparent;
            radMode6.Font = new Font("Segoe UI", 8F);
            radMode6.ForeColor = Color.FromArgb(226, 232, 240);
            radMode6.Location = new Point(208, 39);
            radMode6.Name = "radMode6";
            radMode6.Size = new Size(70, 18);
            radMode6.TabIndex = 6;
            radMode6.Tag = 6;
            radMode6.Text = "Radial";
            radMode6.UseVisualStyleBackColor = false;
            radMode6.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // radMode7
            // 
            radMode7.BackColor = Color.Transparent;
            radMode7.Font = new Font("Segoe UI", 8F);
            radMode7.ForeColor = Color.FromArgb(226, 232, 240);
            radMode7.Location = new Point(279, 39);
            radMode7.Name = "radMode7";
            radMode7.Size = new Size(80, 18);
            radMode7.TabIndex = 7;
            radMode7.Tag = 7;
            radMode7.Text = "Diamond";
            radMode7.UseVisualStyleBackColor = false;
            radMode7.CheckedChanged += FillRadio_CheckedChanged;
            // 
            // lblColorMix
            // 
            lblColorMix.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold | FontStyle.Underline, GraphicsUnit.Point, 0);
            lblColorMix.ForeColor = Color.FromArgb(0, 200, 255);
            lblColorMix.Location = new Point(6, 99);
            lblColorMix.Name = "lblColorMix";
            lblColorMix.AutoSize = true;
            lblColorMix.Size = new Size(380, 18);
            lblColorMix.TabIndex = 3;
            lblColorMix.Text = "COLOR SHADES — click a swatch to pick a color, drag a bar to darken or lighten it";
            // 
            // swatch0
            // 
            swatch0.BackColor = Color.FromArgb(30, 41, 59);
            swatch0.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            swatch0.FlatStyle = FlatStyle.Flat;
            swatch0.ForeColor = Color.FromArgb(148, 163, 184);
            swatch0.Location = new Point(6, 117);
            swatch0.Name = "swatch0";
            swatch0.Size = new Size(24, 21);
            swatch0.TabIndex = 0;
            swatch0.Tag = 0;
            swatch0.Text = "–";
            swatch0.UseVisualStyleBackColor = false;
            swatch0.Click += Swatch_Click;
            // 
            // hex0
            // 
            hex0.ForeColor = Color.FromArgb(148, 163, 184);
            hex0.Location = new Point(36, 117);
            hex0.Name = "hex0";
            hex0.Size = new Size(90, 21);
            hex0.TabIndex = 4;
            hex0.Text = "unused";
            hex0.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // weightValue0
            // 
            weightValue0.ForeColor = Color.FromArgb(148, 163, 184);
            weightValue0.Location = new Point(352, 117);
            weightValue0.Name = "weightValue0";
            weightValue0.Size = new Size(34, 21);
            weightValue0.TabIndex = 6;
            weightValue0.Text = "100";
            weightValue0.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // swatch1
            // 
            swatch1.BackColor = Color.FromArgb(30, 41, 59);
            swatch1.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            swatch1.FlatStyle = FlatStyle.Flat;
            swatch1.ForeColor = Color.FromArgb(148, 163, 184);
            swatch1.Location = new Point(6, 142);
            swatch1.Name = "swatch1";
            swatch1.Size = new Size(24, 21);
            swatch1.TabIndex = 1;
            swatch1.Tag = 1;
            swatch1.Text = "–";
            swatch1.UseVisualStyleBackColor = false;
            swatch1.Click += Swatch_Click;
            // 
            // hex1
            // 
            hex1.ForeColor = Color.FromArgb(148, 163, 184);
            hex1.Location = new Point(36, 142);
            hex1.Name = "hex1";
            hex1.Size = new Size(90, 21);
            hex1.TabIndex = 7;
            hex1.Text = "unused";
            hex1.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // weightValue1
            // 
            weightValue1.ForeColor = Color.FromArgb(148, 163, 184);
            weightValue1.Location = new Point(352, 142);
            weightValue1.Name = "weightValue1";
            weightValue1.Size = new Size(34, 21);
            weightValue1.TabIndex = 9;
            weightValue1.Text = "100";
            weightValue1.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // swatch2
            // 
            swatch2.BackColor = Color.FromArgb(30, 41, 59);
            swatch2.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            swatch2.FlatStyle = FlatStyle.Flat;
            swatch2.ForeColor = Color.FromArgb(148, 163, 184);
            swatch2.Location = new Point(6, 167);
            swatch2.Name = "swatch2";
            swatch2.Size = new Size(24, 21);
            swatch2.TabIndex = 2;
            swatch2.Tag = 2;
            swatch2.Text = "–";
            swatch2.UseVisualStyleBackColor = false;
            swatch2.Click += Swatch_Click;
            // 
            // hex2
            // 
            hex2.ForeColor = Color.FromArgb(148, 163, 184);
            hex2.Location = new Point(36, 167);
            hex2.Name = "hex2";
            hex2.Size = new Size(90, 21);
            hex2.TabIndex = 10;
            hex2.Text = "unused";
            hex2.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // weightValue2
            // 
            weightValue2.ForeColor = Color.FromArgb(148, 163, 184);
            weightValue2.Location = new Point(352, 167);
            weightValue2.Name = "weightValue2";
            weightValue2.Size = new Size(34, 21);
            weightValue2.TabIndex = 12;
            weightValue2.Text = "100";
            weightValue2.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // swatch3
            // 
            swatch3.BackColor = Color.FromArgb(30, 41, 59);
            swatch3.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            swatch3.FlatStyle = FlatStyle.Flat;
            swatch3.ForeColor = Color.FromArgb(148, 163, 184);
            swatch3.Location = new Point(6, 192);
            swatch3.Name = "swatch3";
            swatch3.Size = new Size(24, 21);
            swatch3.TabIndex = 3;
            swatch3.Tag = 3;
            swatch3.Text = "–";
            swatch3.UseVisualStyleBackColor = false;
            swatch3.Click += Swatch_Click;
            // 
            // hex3
            // 
            hex3.ForeColor = Color.FromArgb(148, 163, 184);
            hex3.Location = new Point(36, 192);
            hex3.Name = "hex3";
            hex3.Size = new Size(90, 21);
            hex3.TabIndex = 13;
            hex3.Text = "unused";
            hex3.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // weightValue3
            // 
            weightValue3.ForeColor = Color.FromArgb(148, 163, 184);
            weightValue3.Location = new Point(352, 192);
            weightValue3.Name = "weightValue3";
            weightValue3.Size = new Size(34, 21);
            weightValue3.TabIndex = 15;
            weightValue3.Text = "100";
            weightValue3.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // swatch4
            // 
            swatch4.BackColor = Color.FromArgb(30, 41, 59);
            swatch4.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            swatch4.FlatStyle = FlatStyle.Flat;
            swatch4.ForeColor = Color.FromArgb(148, 163, 184);
            swatch4.Location = new Point(6, 217);
            swatch4.Name = "swatch4";
            swatch4.Size = new Size(24, 21);
            swatch4.TabIndex = 4;
            swatch4.Tag = 4;
            swatch4.Text = "–";
            swatch4.UseVisualStyleBackColor = false;
            swatch4.Click += Swatch_Click;
            // 
            // hex4
            // 
            hex4.ForeColor = Color.FromArgb(148, 163, 184);
            hex4.Location = new Point(36, 223);
            hex4.Name = "hex4";
            hex4.Size = new Size(90, 21);
            hex4.TabIndex = 16;
            hex4.Text = "unused";
            hex4.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // weightValue4
            // 
            weightValue4.ForeColor = Color.FromArgb(148, 163, 184);
            weightValue4.Location = new Point(352, 217);
            weightValue4.Name = "weightValue4";
            weightValue4.Size = new Size(34, 21);
            weightValue4.TabIndex = 18;
            weightValue4.Text = "100";
            weightValue4.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblFilters
            // 
            lblFilters.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold | FontStyle.Underline, GraphicsUnit.Point, 0);
            lblFilters.ForeColor = Color.FromArgb(0, 200, 255);
            lblFilters.Location = new Point(6, 248);
            lblFilters.Name = "lblFilters";
            lblFilters.Size = new Size(380, 18);
            lblFilters.TabIndex = 28;
            lblFilters.Text = "FILTERS";
            // 
            // lblBrightness
            // 
            lblBrightness.ForeColor = Color.FromArgb(148, 163, 184);
            lblBrightness.Location = new Point(6, 263);
            lblBrightness.Name = "lblBrightness";
            lblBrightness.Size = new Size(62, 21);
            lblBrightness.TabIndex = 29;
            lblBrightness.Text = "Brightness";
            lblBrightness.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _brightness
            // 
            _brightness.BackColor = Color.Transparent;
            _brightness.ForeColor = Color.FromArgb(226, 232, 240);
            _brightness.Location = new Point(74, 265);
            _brightness.Margin = new Padding(0);
            _brightness.MinValue = -100;
            _brightness.Name = "_brightness";
            _brightness.Size = new Size(272, 17);
            _brightness.TabIndex = 30;
            _brightness.ValueChanged += Brightness_ValueChanged;
            // 
            // brightnessValue
            // 
            brightnessValue.ForeColor = Color.FromArgb(148, 163, 184);
            brightnessValue.Location = new Point(352, 263);
            brightnessValue.Name = "brightnessValue";
            brightnessValue.Size = new Size(34, 21);
            brightnessValue.TabIndex = 31;
            brightnessValue.Text = "0";
            brightnessValue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // panel1
            // 
            panel1.BackColor = Color.Silver;
            panel1.Controls.Add(_backSwatch);
            panel1.Location = new Point(6, 4);
            panel1.Name = "panel1";
            panel1.Size = new Size(28, 25);
            panel1.TabIndex = 32;
            // 
            // weight4
            // 
            weight4.BackColor = Color.Transparent;
            weight4.Enabled = false;
            weight4.ForeColor = Color.FromArgb(226, 232, 240);
            weight4.Location = new Point(114, 217);
            weight4.Margin = new Padding(0);
            weight4.Name = "weight4";
            weight4.Size = new Size(225, 21);
            weight4.TabIndex = 17;
            weight4.Tag = 4;
            weight4.Value = 100;
            weight4.ValueChanged += ShadeBar_ValueChanged;
            // 
            // weight3
            // 
            weight3.BackColor = Color.Transparent;
            weight3.Enabled = false;
            weight3.ForeColor = Color.FromArgb(226, 232, 240);
            weight3.Location = new Point(114, 192);
            weight3.Margin = new Padding(0);
            weight3.Name = "weight3";
            weight3.Size = new Size(225, 21);
            weight3.TabIndex = 14;
            weight3.Tag = 3;
            weight3.Value = 100;
            weight3.ValueChanged += ShadeBar_ValueChanged;
            // 
            // weight2
            // 
            weight2.BackColor = Color.Transparent;
            weight2.Enabled = false;
            weight2.ForeColor = Color.FromArgb(226, 232, 240);
            weight2.Location = new Point(114, 167);
            weight2.Margin = new Padding(0);
            weight2.Name = "weight2";
            weight2.Size = new Size(225, 21);
            weight2.TabIndex = 11;
            weight2.Tag = 2;
            weight2.Value = 100;
            weight2.ValueChanged += ShadeBar_ValueChanged;
            // 
            // weight1
            // 
            weight1.BackColor = Color.Transparent;
            weight1.Enabled = false;
            weight1.ForeColor = Color.FromArgb(226, 232, 240);
            weight1.Location = new Point(114, 142);
            weight1.Margin = new Padding(0);
            weight1.Name = "weight1";
            weight1.Size = new Size(225, 21);
            weight1.TabIndex = 8;
            weight1.Tag = 1;
            weight1.Value = 100;
            weight1.ValueChanged += ShadeBar_ValueChanged;
            // 
            // weight0
            // 
            weight0.BackColor = Color.Transparent;
            weight0.Enabled = false;
            weight0.ForeColor = Color.FromArgb(226, 232, 240);
            weight0.Location = new Point(114, 117);
            weight0.Margin = new Padding(0);
            weight0.Name = "weight0";
            weight0.Size = new Size(225, 21);
            weight0.TabIndex = 5;
            weight0.Tag = 0;
            weight0.Value = 100;
            weight0.ValueChanged += ShadeBar_ValueChanged;
            // 
            // ColorsEditor
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoScroll = true;
            BackColor = Color.FromArgb(20, 26, 37);
            Controls.Add(panel1);
            Controls.Add(_backHex);
            Controls.Add(groupGradient);
            Controls.Add(lblColorMix);
            Controls.Add(swatch0);
            Controls.Add(swatch1);
            Controls.Add(swatch2);
            Controls.Add(swatch3);
            Controls.Add(swatch4);
            Controls.Add(hex0);
            Controls.Add(weight0);
            Controls.Add(weightValue0);
            Controls.Add(hex1);
            Controls.Add(weight1);
            Controls.Add(weightValue1);
            Controls.Add(hex2);
            Controls.Add(weight2);
            Controls.Add(weightValue2);
            Controls.Add(hex3);
            Controls.Add(weight3);
            Controls.Add(weightValue3);
            Controls.Add(hex4);
            Controls.Add(weight4);
            Controls.Add(weightValue4);
            Controls.Add(lblFilters);
            Controls.Add(lblBrightness);
            Controls.Add(_brightness);
            Controls.Add(brightnessValue);
            Font = new Font("Segoe UI", 9F);
            ForeColor = Color.FromArgb(226, 232, 240);
            Margin = new Padding(0);
            Name = "ColorsEditor";
            Size = new Size(614, 296);
            groupGradient.ResumeLayout(false);
            panel1.ResumeLayout(false);
            ResumeLayout(false);
        }

        private Panel panel1 = null!;
        private TechTrackBar weight4;
        private TechTrackBar weight3;
        private TechTrackBar weight2;
        private TechTrackBar weight1;
        private TechTrackBar weight0;
    }
}
