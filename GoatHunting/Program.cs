using System;
using System.Windows.Forms;
using GoatHunting.Audio;
using GoatHunting.UI;

namespace GoatHunting
{
    internal static class Program
    {
        /// <summary>
        /// Application entry point. Initialises high-DPI/WinForms config and the centralised
        /// audio manager once, then launches the polished main menu. (The original Program only
        /// ran the menu; audio is now warmed up here so the first sound has no delay.)
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            AudioManager.Initialize();
            Application.Run(new MainForm());
        }
    }
}
