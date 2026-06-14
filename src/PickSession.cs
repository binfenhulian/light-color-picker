using System;
using System.Drawing;
using System.Windows.Forms;

namespace LightColorPicker
{
    // Drives a single "eyedropper" interaction:
    //   * a loupe follows the cursor,
    //   * a low-level mouse hook captures the click anywhere on the (multi-monitor) desktop
    //     and swallows it so the underlying app isn't disturbed,
    //   * left click picks, right click / Esc cancels.
    //
    // Because the process is Per-Monitor-V2 DPI aware, GetCursorPos and CopyFromScreen both
    // operate in true physical pixels across the whole virtual desktop, so the picked pixel
    // matches the cursor exactly on every monitor regardless of per-screen scaling.
    internal class PickSession
    {
        public event Action<Color> Picked;
        public event Action Cancelled;

        private MagnifierForm _loupe;
        private Timer _timer;
        private IntPtr _hookHandle = IntPtr.Zero;
        private Native.HookProc _hookProc;   // keep alive: GC would otherwise collect it
        private bool _finishing;

        public bool IsActive { get; private set; }

        public void Start()
        {
            if (IsActive) return;
            IsActive = true;
            _finishing = false;

            _loupe = new MagnifierForm();
            _loupe.Show();

            _hookProc = MouseHookCallback;
            IntPtr hMod = Native.GetModuleHandle(null);
            _hookHandle = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _hookProc, hMod, 0);

            _timer = new Timer();
            _timer.Interval = 24;
            _timer.Tick += OnTick;
            _timer.Start();

            // Prime the first frame immediately.
            OnTick(null, EventArgs.Empty);
        }

        private void OnTick(object sender, EventArgs e)
        {
            // Esc cancels.
            if ((Native.GetAsyncKeyState(Native.VK_ESCAPE) & 0x8000) != 0)
            {
                Finish(false, Color.Black);
                return;
            }

            Native.POINT p;
            if (!Native.GetCursorPos(out p)) return;

            Color center;
            Bitmap zoom = CaptureRegion(p.X, p.Y, out center);
            if (zoom != null && _loupe != null && !_loupe.IsDisposed)
                _loupe.UpdateView(zoom, center, p.X, p.Y);
        }

        // Captures a CaptureSize x CaptureSize block centered on (x,y) and returns the center color.
        private static Bitmap CaptureRegion(int x, int y, out Color center)
        {
            center = Color.Black;
            int size = MagnifierForm.CaptureSize;
            int half = size / 2;
            Bitmap bmp = new Bitmap(size, size);
            try
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(x - half, y - half, 0, 0,
                        new Size(size, size), CopyPixelOperation.SourceCopy);
                }
                center = bmp.GetPixel(half, half);
                return bmp;
            }
            catch
            {
                bmp.Dispose();
                return null;
            }
        }

        // Reads the exact pixel under a point (used at the moment of click).
        private static Color CapturePoint(int x, int y)
        {
            try
            {
                using (Bitmap bmp = new Bitmap(1, 1))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                        g.CopyFromScreen(x, y, 0, 0, new Size(1, 1), CopyPixelOperation.SourceCopy);
                    return bmp.GetPixel(0, 0);
                }
            }
            catch
            {
                return Color.Black;
            }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && IsActive && !_finishing)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_LBUTTONDOWN)
                {
                    var data = (Native.MSLLHOOKSTRUCT)System.Runtime.InteropServices.Marshal.PtrToStructure(
                        lParam, typeof(Native.MSLLHOOKSTRUCT));
                    Color c = CapturePoint(data.pt.X, data.pt.Y);
                    _finishing = true;
                    BeginFinish(true, c);
                    return new IntPtr(1); // swallow the click
                }
                if (msg == Native.WM_RBUTTONDOWN)
                {
                    _finishing = true;
                    BeginFinish(false, Color.Black);
                    return new IntPtr(1);
                }
            }
            return Native.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        // The hook runs on the UI thread, but we still defer teardown to avoid unhooking from
        // inside the hook callback itself.
        private void BeginFinish(bool ok, Color color)
        {
            if (_loupe != null && !_loupe.IsDisposed)
                _loupe.BeginInvoke((MethodInvoker)delegate { Finish(ok, color); });
            else
                Finish(ok, color);
        }

        private void Finish(bool ok, Color color)
        {
            if (!IsActive) return;
            IsActive = false;

            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= OnTick;
                _timer.Dispose();
                _timer = null;
            }

            if (_hookHandle != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_hookHandle);
                _hookHandle = IntPtr.Zero;
            }
            _hookProc = null;

            if (_loupe != null)
            {
                if (!_loupe.IsDisposed) _loupe.Close();
                _loupe = null;
            }

            if (ok)
            {
                if (Picked != null) Picked(color);
            }
            else
            {
                if (Cancelled != null) Cancelled();
            }
        }
    }
}
