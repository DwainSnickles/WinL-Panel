#nullable enable

namespace WinL
{
    partial class ImagesEditor
    {
        private Button _browseButton = null!;
        private Button _useButton = null!;
        private Button _clearButton = null!;
        private Button _resetButton = null!;
        private Label lblImageSection = null!;
        private Label _caption = null!;
        private TechTrackBar _brightness = null!;
        private Label _valueLabel = null!;
        private Label lblFiltersSection = null!;
        private Label lblContrast = null!;
        private TechTrackBar _contrast = null!;
        private Label contrastValue = null!;
        private Label lblSaturation = null!;
        private TechTrackBar _saturation = null!;
        private Label saturationValue = null!;
        private Label lblSharpen = null!;
        private TechTrackBar _sharpen = null!;
        private Label sharpenValue = null!;
        private Label lblBlur = null!;
        private TechTrackBar _blur = null!;
        private Label blurValue = null!;
        private Label lblViewSection = null!;
        private Label lblPanX = null!;
        private TechTrackBar _panX = null!;
        private Button _panXOutButton = null!;
        private Button _panXInButton = null!;
        private Label lblPanY = null!;
        private TechTrackBar _panY = null!;
        private Button _panYOutButton = null!;
        private Button _panYInButton = null!;
        private Label lblOrientationSection = null!;
        private Button _rotateLeftButton = null!;
        private Button _rotateRightButton = null!;
        private Button _flipHorizontalButton = null!;
        private Button _flipVerticalButton = null!;
        private Button _resetOrientationButton = null!;

        private void InitializeComponent()
        {
            _browseButton = new Button();
            _useButton = new Button();
            _clearButton = new Button();
            _resetButton = new Button();
            lblImageSection = new Label();
            _caption = new Label();
            _brightness = new TechTrackBar();
            _valueLabel = new Label();
            lblFiltersSection = new Label();
            lblContrast = new Label();
            _contrast = new TechTrackBar();
            contrastValue = new Label();
            lblSaturation = new Label();
            _saturation = new TechTrackBar();
            saturationValue = new Label();
            lblSharpen = new Label();
            _sharpen = new TechTrackBar();
            sharpenValue = new Label();
            lblBlur = new Label();
            _blur = new TechTrackBar();
            blurValue = new Label();
            lblViewSection = new Label();
            lblPanX = new Label();
            _panX = new TechTrackBar();
            _panXOutButton = new Button();
            _panXInButton = new Button();
            lblPanY = new Label();
            _panY = new TechTrackBar();
            _panYOutButton = new Button();
            _panYInButton = new Button();
            lblOrientationSection = new Label();
            _rotateLeftButton = new Button();
            _rotateRightButton = new Button();
            _flipHorizontalButton = new Button();
            _flipVerticalButton = new Button();
            _resetOrientationButton = new Button();
            SuspendLayout();
            // 
            // _browseButton
            // 
            _browseButton.BackColor = Color.FromArgb(30, 41, 59);
            _browseButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _browseButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _browseButton.FlatStyle = FlatStyle.Flat;
            _browseButton.Font = new Font("Segoe UI", 8.25F);
            _browseButton.ForeColor = Color.FromArgb(226, 232, 240);
            _browseButton.Location = new Point(10, 10);
            _browseButton.Name = "_browseButton";
            _browseButton.Size = new Size(78, 26);
            _browseButton.TabIndex = 0;
            _browseButton.Text = "Browse…";
            _browseButton.UseVisualStyleBackColor = false;
            _browseButton.Click += BrowseButton_Click;
            // 
            // _useButton
            // 
            _useButton.BackColor = Color.FromArgb(30, 41, 59);
            _useButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _useButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _useButton.FlatStyle = FlatStyle.Flat;
            _useButton.Font = new Font("Segoe UI", 8.25F);
            _useButton.ForeColor = Color.FromArgb(226, 232, 240);
            _useButton.Location = new Point(96, 10);
            _useButton.Name = "_useButton";
            _useButton.Size = new Size(56, 26);
            _useButton.TabIndex = 31;
            _useButton.Text = "Use";
            _useButton.UseVisualStyleBackColor = false;
            _useButton.Click += UseImageButton_Click;
            // 
            // _clearButton
            // 
            _clearButton.BackColor = Color.FromArgb(30, 41, 59);
            _clearButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _clearButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _clearButton.FlatStyle = FlatStyle.Flat;
            _clearButton.Font = new Font("Segoe UI", 8.25F);
            _clearButton.ForeColor = Color.FromArgb(226, 232, 240);
            _clearButton.Location = new Point(160, 10);
            _clearButton.Name = "_clearButton";
            _clearButton.Size = new Size(70, 26);
            _clearButton.TabIndex = 32;
            _clearButton.Text = "Remove";
            _clearButton.UseVisualStyleBackColor = false;
            _clearButton.Click += ClearImageButton_Click;
            // 
            // _resetButton
            // 
            _resetButton.BackColor = Color.FromArgb(30, 41, 59);
            _resetButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _resetButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _resetButton.FlatStyle = FlatStyle.Flat;
            _resetButton.Font = new Font("Segoe UI", 8.25F);
            _resetButton.ForeColor = Color.FromArgb(226, 232, 240);
            _resetButton.Location = new Point(238, 10);
            _resetButton.Name = "_resetButton";
            _resetButton.Size = new Size(58, 26);
            _resetButton.TabIndex = 33;
            _resetButton.Text = "Reset";
            _resetButton.UseVisualStyleBackColor = false;
            _resetButton.Click += ResetButton_Click;
            // 
            // lblImageSection
            // 
            lblImageSection.AutoEllipsis = true;
            lblImageSection.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblImageSection.ForeColor = Color.FromArgb(0, 200, 255);
            lblImageSection.Location = new Point(10, 48);
            lblImageSection.Name = "lblImageSection";
            lblImageSection.Size = new Size(594, 18);
            lblImageSection.TabIndex = 4;
            lblImageSection.Text = "IMAGE — brightness of the loaded picture";
            // 
            // _caption
            // 
            _caption.ForeColor = Color.FromArgb(148, 163, 184);
            _caption.Location = new Point(10, 68);
            _caption.Name = "_caption";
            _caption.Size = new Size(76, 24);
            _caption.TabIndex = 5;
            _caption.Text = "Brightness";
            _caption.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _brightness
            // 
            _brightness.BackColor = Color.Transparent;
            _brightness.ForeColor = Color.FromArgb(226, 232, 240);
            _brightness.Location = new Point(94, 70);
            _brightness.Margin = new Padding(0);
            _brightness.MinValue = -100;
            _brightness.Name = "_brightness";
            _brightness.Size = new Size(464, 20);
            _brightness.TabIndex = 6;
            _brightness.ValueChanged += Brightness_ValueChanged;
            // 
            // _valueLabel
            // 
            _valueLabel.ForeColor = Color.FromArgb(148, 163, 184);
            _valueLabel.Location = new Point(564, 68);
            _valueLabel.Name = "_valueLabel";
            _valueLabel.Size = new Size(40, 24);
            _valueLabel.TabIndex = 7;
            _valueLabel.Text = "0";
            _valueLabel.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblFiltersSection
            // 
            lblFiltersSection.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblFiltersSection.ForeColor = Color.FromArgb(0, 200, 255);
            lblFiltersSection.Location = new Point(10, 100);
            lblFiltersSection.Name = "lblFiltersSection";
            lblFiltersSection.Size = new Size(594, 18);
            lblFiltersSection.TabIndex = 8;
            lblFiltersSection.Text = "FILTERS";
            // 
            // lblContrast
            // 
            lblContrast.ForeColor = Color.FromArgb(148, 163, 184);
            lblContrast.Location = new Point(10, 120);
            lblContrast.Name = "lblContrast";
            lblContrast.Size = new Size(76, 24);
            lblContrast.TabIndex = 9;
            lblContrast.Text = "Contrast";
            lblContrast.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _contrast
            // 
            _contrast.BackColor = Color.Transparent;
            _contrast.ForeColor = Color.FromArgb(226, 232, 240);
            _contrast.Location = new Point(94, 122);
            _contrast.Margin = new Padding(0);
            _contrast.MinValue = -100;
            _contrast.Name = "_contrast";
            _contrast.Size = new Size(156, 20);
            _contrast.TabIndex = 10;
            _contrast.ValueChanged += Contrast_ValueChanged;
            // 
            // contrastValue
            // 
            contrastValue.ForeColor = Color.FromArgb(148, 163, 184);
            contrastValue.Location = new Point(256, 120);
            contrastValue.Name = "contrastValue";
            contrastValue.Size = new Size(40, 24);
            contrastValue.TabIndex = 11;
            contrastValue.Text = "0";
            contrastValue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblSaturation
            // 
            lblSaturation.ForeColor = Color.FromArgb(148, 163, 184);
            lblSaturation.Location = new Point(318, 120);
            lblSaturation.Name = "lblSaturation";
            lblSaturation.Size = new Size(76, 24);
            lblSaturation.TabIndex = 12;
            lblSaturation.Text = "Saturation";
            lblSaturation.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _saturation
            // 
            _saturation.BackColor = Color.Transparent;
            _saturation.ForeColor = Color.FromArgb(226, 232, 240);
            _saturation.Location = new Point(402, 122);
            _saturation.Margin = new Padding(0);
            _saturation.MinValue = -100;
            _saturation.Name = "_saturation";
            _saturation.Size = new Size(156, 20);
            _saturation.TabIndex = 13;
            _saturation.ValueChanged += Saturation_ValueChanged;
            // 
            // saturationValue
            // 
            saturationValue.ForeColor = Color.FromArgb(148, 163, 184);
            saturationValue.Location = new Point(564, 120);
            saturationValue.Name = "saturationValue";
            saturationValue.Size = new Size(40, 24);
            saturationValue.TabIndex = 14;
            saturationValue.Text = "0";
            saturationValue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblSharpen
            // 
            lblSharpen.ForeColor = Color.FromArgb(148, 163, 184);
            lblSharpen.Location = new Point(10, 146);
            lblSharpen.Name = "lblSharpen";
            lblSharpen.Size = new Size(76, 24);
            lblSharpen.TabIndex = 15;
            lblSharpen.Text = "Sharpen";
            lblSharpen.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _sharpen
            // 
            _sharpen.BackColor = Color.Transparent;
            _sharpen.ForeColor = Color.FromArgb(226, 232, 240);
            _sharpen.Location = new Point(94, 148);
            _sharpen.Margin = new Padding(0);
            _sharpen.Name = "_sharpen";
            _sharpen.Size = new Size(156, 20);
            _sharpen.TabIndex = 16;
            _sharpen.ValueChanged += Sharpen_ValueChanged;
            // 
            // sharpenValue
            // 
            sharpenValue.ForeColor = Color.FromArgb(148, 163, 184);
            sharpenValue.Location = new Point(256, 146);
            sharpenValue.Name = "sharpenValue";
            sharpenValue.Size = new Size(40, 24);
            sharpenValue.TabIndex = 17;
            sharpenValue.Text = "0";
            sharpenValue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblBlur
            // 
            lblBlur.ForeColor = Color.FromArgb(148, 163, 184);
            lblBlur.Location = new Point(318, 146);
            lblBlur.Name = "lblBlur";
            lblBlur.Size = new Size(76, 24);
            lblBlur.TabIndex = 18;
            lblBlur.Text = "Blur";
            lblBlur.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _blur
            // 
            _blur.BackColor = Color.Transparent;
            _blur.ForeColor = Color.FromArgb(226, 232, 240);
            _blur.Location = new Point(402, 148);
            _blur.Margin = new Padding(0);
            _blur.Name = "_blur";
            _blur.Size = new Size(156, 20);
            _blur.TabIndex = 19;
            _blur.ValueChanged += Blur_ValueChanged;
            // 
            // blurValue
            // 
            blurValue.ForeColor = Color.FromArgb(148, 163, 184);
            blurValue.Location = new Point(564, 146);
            blurValue.Name = "blurValue";
            blurValue.Size = new Size(40, 24);
            blurValue.TabIndex = 20;
            blurValue.Text = "0";
            blurValue.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // lblViewSection
            // 
            lblViewSection.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblViewSection.ForeColor = Color.FromArgb(0, 200, 255);
            lblViewSection.Location = new Point(10, 178);
            lblViewSection.Name = "lblViewSection";
            lblViewSection.Size = new Size(594, 18);
            lblViewSection.TabIndex = 21;
            lblViewSection.Text = "PAN";
            // 
            // lblPanX
            // 
            lblPanX.ForeColor = Color.FromArgb(148, 163, 184);
            lblPanX.Location = new Point(215, 198);
            lblPanX.Name = "lblPanX";
            lblPanX.Size = new Size(56, 24);
            lblPanX.TabIndex = 25;
            lblPanX.Text = "Pan X";
            lblPanX.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _panX
            // 
            _panX.BackColor = Color.Transparent;
            _panX.ForeColor = Color.FromArgb(226, 232, 240);
            _panX.Location = new Point(279, 200);
            _panX.Margin = new Padding(0);
            _panX.MaxValue = 50;
            _panX.MinValue = -50;
            _panX.Name = "_panX";
            _panX.Size = new Size(79, 20);
            _panX.TabIndex = 26;
            _panX.ValueChanged += PanX_ValueChanged;
            // 
            // _panXOutButton
            // 
            _panXOutButton.BackColor = Color.FromArgb(30, 41, 59);
            _panXOutButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _panXOutButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _panXOutButton.FlatStyle = FlatStyle.Flat;
            _panXOutButton.Font = new Font("Segoe UI", 8.25F);
            _panXOutButton.ForeColor = Color.FromArgb(226, 232, 240);
            _panXOutButton.Location = new Point(364, 200);
            _panXOutButton.Name = "_panXOutButton";
            _panXOutButton.Size = new Size(22, 20);
            _panXOutButton.TabIndex = 27;
            _panXOutButton.Text = "−";
            _panXOutButton.UseVisualStyleBackColor = false;
            _panXOutButton.Click += PanXOutButton_Click;
            // 
            // _panXInButton
            // 
            _panXInButton.BackColor = Color.FromArgb(30, 41, 59);
            _panXInButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _panXInButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _panXInButton.FlatStyle = FlatStyle.Flat;
            _panXInButton.Font = new Font("Segoe UI", 8.25F);
            _panXInButton.ForeColor = Color.FromArgb(226, 232, 240);
            _panXInButton.Location = new Point(390, 200);
            _panXInButton.Name = "_panXInButton";
            _panXInButton.Size = new Size(22, 20);
            _panXInButton.TabIndex = 28;
            _panXInButton.Text = "+";
            _panXInButton.UseVisualStyleBackColor = false;
            _panXInButton.Click += PanXInButton_Click;
            // 
            // lblPanY
            // 
            lblPanY.ForeColor = Color.FromArgb(148, 163, 184);
            lblPanY.Location = new Point(420, 198);
            lblPanY.Name = "lblPanY";
            lblPanY.Size = new Size(56, 24);
            lblPanY.TabIndex = 28;
            lblPanY.Text = "Pan Y";
            lblPanY.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _panY
            // 
            _panY.BackColor = Color.Transparent;
            _panY.ForeColor = Color.FromArgb(226, 232, 240);
            _panY.Location = new Point(484, 200);
            _panY.Margin = new Padding(0);
            _panY.MaxValue = 50;
            _panY.MinValue = -50;
            _panY.Name = "_panY";
            _panY.Size = new Size(80, 20);
            _panY.TabIndex = 29;
            _panY.ValueChanged += PanY_ValueChanged;
            // 
            // _panYOutButton
            // 
            _panYOutButton.BackColor = Color.FromArgb(30, 41, 59);
            _panYOutButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _panYOutButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _panYOutButton.FlatStyle = FlatStyle.Flat;
            _panYOutButton.Font = new Font("Segoe UI", 8.25F);
            _panYOutButton.ForeColor = Color.FromArgb(226, 232, 240);
            _panYOutButton.Location = new Point(570, 200);
            _panYOutButton.Name = "_panYOutButton";
            _panYOutButton.Size = new Size(22, 20);
            _panYOutButton.TabIndex = 30;
            _panYOutButton.Text = "−";
            _panYOutButton.UseVisualStyleBackColor = false;
            _panYOutButton.Click += PanYOutButton_Click;
            // 
            // _panYInButton
            // 
            _panYInButton.BackColor = Color.FromArgb(30, 41, 59);
            _panYInButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _panYInButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _panYInButton.FlatStyle = FlatStyle.Flat;
            _panYInButton.Font = new Font("Segoe UI", 8.25F);
            _panYInButton.ForeColor = Color.FromArgb(226, 232, 240);
            _panYInButton.Location = new Point(596, 200);
            _panYInButton.Name = "_panYInButton";
            _panYInButton.Size = new Size(22, 20);
            _panYInButton.TabIndex = 31;
            _panYInButton.Text = "+";
            _panYInButton.UseVisualStyleBackColor = false;
            _panYInButton.Click += PanYInButton_Click;
            // 
            // lblOrientationSection
            // 
            lblOrientationSection.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            lblOrientationSection.ForeColor = Color.FromArgb(0, 200, 255);
            lblOrientationSection.Location = new Point(10, 230);
            lblOrientationSection.Name = "lblOrientationSection";
            lblOrientationSection.Size = new Size(594, 18);
            lblOrientationSection.TabIndex = 34;
            lblOrientationSection.Text = "ORIENTATION";
            // 
            // _rotateLeftButton
            // 
            _rotateLeftButton.BackColor = Color.FromArgb(30, 41, 59);
            _rotateLeftButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _rotateLeftButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _rotateLeftButton.FlatStyle = FlatStyle.Flat;
            _rotateLeftButton.Font = new Font("Segoe UI", 8.25F);
            _rotateLeftButton.ForeColor = Color.FromArgb(226, 232, 240);
            _rotateLeftButton.Location = new Point(10, 250);
            _rotateLeftButton.Name = "_rotateLeftButton";
            _rotateLeftButton.Size = new Size(112, 26);
            _rotateLeftButton.TabIndex = 35;
            _rotateLeftButton.Text = "Rotate Left";
            _rotateLeftButton.UseVisualStyleBackColor = false;
            _rotateLeftButton.Click += RotateLeftButton_Click;
            // 
            // _rotateRightButton
            // 
            _rotateRightButton.BackColor = Color.FromArgb(30, 41, 59);
            _rotateRightButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _rotateRightButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _rotateRightButton.FlatStyle = FlatStyle.Flat;
            _rotateRightButton.Font = new Font("Segoe UI", 8.25F);
            _rotateRightButton.ForeColor = Color.FromArgb(226, 232, 240);
            _rotateRightButton.Location = new Point(130, 250);
            _rotateRightButton.Name = "_rotateRightButton";
            _rotateRightButton.Size = new Size(112, 26);
            _rotateRightButton.TabIndex = 36;
            _rotateRightButton.Text = "Rotate Right";
            _rotateRightButton.UseVisualStyleBackColor = false;
            _rotateRightButton.Click += RotateRightButton_Click;
            // 
            // _flipHorizontalButton
            // 
            _flipHorizontalButton.BackColor = Color.FromArgb(30, 41, 59);
            _flipHorizontalButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _flipHorizontalButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _flipHorizontalButton.FlatStyle = FlatStyle.Flat;
            _flipHorizontalButton.Font = new Font("Segoe UI", 8.25F);
            _flipHorizontalButton.ForeColor = Color.FromArgb(226, 232, 240);
            _flipHorizontalButton.Location = new Point(250, 250);
            _flipHorizontalButton.Name = "_flipHorizontalButton";
            _flipHorizontalButton.Size = new Size(112, 26);
            _flipHorizontalButton.TabIndex = 37;
            _flipHorizontalButton.Text = "Flip Horizontal";
            _flipHorizontalButton.UseVisualStyleBackColor = false;
            _flipHorizontalButton.Click += FlipHorizontalButton_Click;
            // 
            // _flipVerticalButton
            // 
            _flipVerticalButton.BackColor = Color.FromArgb(30, 41, 59);
            _flipVerticalButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _flipVerticalButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _flipVerticalButton.FlatStyle = FlatStyle.Flat;
            _flipVerticalButton.Font = new Font("Segoe UI", 8.25F);
            _flipVerticalButton.ForeColor = Color.FromArgb(226, 232, 240);
            _flipVerticalButton.Location = new Point(370, 250);
            _flipVerticalButton.Name = "_flipVerticalButton";
            _flipVerticalButton.Size = new Size(112, 26);
            _flipVerticalButton.TabIndex = 38;
            _flipVerticalButton.Text = "Flip Vertical";
            _flipVerticalButton.UseVisualStyleBackColor = false;
            _flipVerticalButton.Click += FlipVerticalButton_Click;
            // 
            // _resetOrientationButton
            // 
            _resetOrientationButton.BackColor = Color.FromArgb(30, 41, 59);
            _resetOrientationButton.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            _resetOrientationButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 55, 72);
            _resetOrientationButton.FlatStyle = FlatStyle.Flat;
            _resetOrientationButton.Font = new Font("Segoe UI", 8.25F);
            _resetOrientationButton.ForeColor = Color.FromArgb(226, 232, 240);
            _resetOrientationButton.Location = new Point(490, 250);
            _resetOrientationButton.Name = "_resetOrientationButton";
            _resetOrientationButton.Size = new Size(112, 26);
            _resetOrientationButton.TabIndex = 39;
            _resetOrientationButton.Text = "Reset Orientation";
            _resetOrientationButton.UseVisualStyleBackColor = false;
            _resetOrientationButton.Click += ResetOrientationButton_Click;
            // 
            // ImagesEditor
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(20, 26, 37);
            Controls.Add(_useButton);
            Controls.Add(_clearButton);
            Controls.Add(_resetButton);
            Controls.Add(_browseButton);
            Controls.Add(lblImageSection);
            Controls.Add(_caption);
            Controls.Add(_brightness);
            Controls.Add(_valueLabel);
            Controls.Add(lblFiltersSection);
            Controls.Add(lblContrast);
            Controls.Add(_contrast);
            Controls.Add(contrastValue);
            Controls.Add(lblSaturation);
            Controls.Add(_saturation);
            Controls.Add(saturationValue);
            Controls.Add(lblSharpen);
            Controls.Add(_sharpen);
            Controls.Add(sharpenValue);
            Controls.Add(lblBlur);
            Controls.Add(_blur);
            Controls.Add(blurValue);
            Controls.Add(lblViewSection);
            Controls.Add(lblPanX);
            Controls.Add(_panX);
            Controls.Add(_panXOutButton);
            Controls.Add(_panXInButton);
            Controls.Add(lblPanY);
            Controls.Add(_panY);
            Controls.Add(_panYOutButton);
            Controls.Add(_panYInButton);
            Controls.Add(lblOrientationSection);
            Controls.Add(_rotateLeftButton);
            Controls.Add(_rotateRightButton);
            Controls.Add(_flipHorizontalButton);
            Controls.Add(_flipVerticalButton);
            Controls.Add(_resetOrientationButton);
            Font = new Font("Segoe UI", 9F);
            ForeColor = Color.FromArgb(226, 232, 240);
            Margin = new Padding(0);
            Name = "ImagesEditor";
            Size = new Size(614, 286);
            ResumeLayout(false);
        }
    }
}
