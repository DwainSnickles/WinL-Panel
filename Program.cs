namespace WinL
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // MainForm is the one and only entry point. The workspace is never a window of its
            // own: Form1 hosts it inside imagePanel1.
            Application.Run(new Form1());
        }
    }
}
