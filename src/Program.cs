using System;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("VolumeDesk")]
[assembly: AssemblyProduct("VolumeDesk")]
[assembly: AssemblyDescription("File transfers for mounted APFS and HFS+ volumes")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

namespace VolumeDesk
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Desk());
        }
    }
}
