using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Show a friendly message instead of crashing on an unexpected error
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show(
                    "Something went wrong:\n" + e.Exception.Message,
                    "Mystery Mansion",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            // Load settings and prepare the save system
            AppState.Initialize();

            Application.ApplicationExit += delegate { AudioManager.StopMusic(); };

            Application.Run(new MainMenuForm());
        }
    }
}
