using Kowalski.Helpers;
using Kowalski.Properties;

namespace Kowalski
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Settings.Default.Upgrade();
            Application.SetColorMode(Settings.Default.Theme switch
            {
                0 => SystemColorMode.System,
                1 => SystemColorMode.Classic,
                2 => SystemColorMode.Dark,
                _ => SystemColorMode.Classic
            });
            
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1());
        }
    }
}