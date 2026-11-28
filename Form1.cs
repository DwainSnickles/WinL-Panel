namespace WinL
{
    /// <summary>
    /// The host form. The <see cref="ImagePanel"/> is its only child control, and at runtime
    /// the panel paints nothing but its own L-shaped surface. The workspace form is not
    /// hosted here; <see cref="ImagePanel.HostWorkspace"/> stays available for callers that
    /// want it, but this application shows the panel by itself.
    /// </summary>
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }
    }
}
