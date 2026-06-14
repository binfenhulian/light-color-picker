using System;
using System.Threading;
using System.Windows.Forms;

namespace LightColorPicker
{
    internal static class Program
    {
        private static Mutex _single;

        [STAThread]
        private static void Main()
        {
            // Belt-and-suspenders: the manifest already declares Per-Monitor-V2, but set it at
            // runtime too in case the manifest is stripped. Must happen before any window exists.
            try { Native.SetProcessDpiAwarenessContext(Native.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); }
            catch { /* older Windows: manifest value still applies */ }

            // Single instance.
            bool created;
            _single = new Mutex(true, "LightColorPicker_SingleInstance_2A6F", out created);
            if (!created) return;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayContext());

            GC.KeepAlive(_single);
        }
    }
}
