using System;
using System.Windows.Forms;

namespace StackPlan_LoadTest
{
    internal static class Program
    {
        [STAThread]
        private static void Main() {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
