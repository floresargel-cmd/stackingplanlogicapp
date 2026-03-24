using System;
using System.Windows.Forms;

namespace StackPlan_LoadTest
{
    /// <summary>
    /// The main entry point for the StackPlan Load Test application.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Configures application-wide settings and starts the main form.
        /// </summary>
        /// <remarks>
        /// - Enables visual styles for the application to match the current Windows theme.
        /// - Sets text rendering to be compatible with GDI+.
        /// - Launches the main form of the application (<see cref="Form1"/>).
        /// </remarks>
        [STAThread]
        private static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
