using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LightColorPicker
{
    // The application's root: a tray icon + menu, the global hotkey, and the orchestration
    // between the pick session and the value panel. Runs as an ApplicationContext so there is
    // no main window.
    internal class TrayContext : ApplicationContext
    {
        private readonly Settings _settings;
        private readonly NotifyIcon _tray;
        private readonly HotkeyWindow _hotkey;
        private ColorPanelForm _panel;
        private PickSession _session;

        private ToolStripMenuItem _miHex, _miRgb, _miHsl, _miAutoStart;

        public TrayContext()
        {
            _settings = Settings.Load();

            _tray = new NotifyIcon();
            _tray.Icon = BuildIcon();
            _tray.Text = "轻量拾色器";
            _tray.Visible = true;
            _tray.ContextMenuStrip = BuildMenu();
            _tray.DoubleClick += delegate { ShowPanel(); };

            _hotkey = new HotkeyWindow();
            _hotkey.HotkeyPressed += StartPick;
            bool ok = _hotkey.Register(Native.MOD_ALT, 0x43 /* 'C' */);
            if (!ok)
                _tray.ShowBalloonTip(2500, "快捷键被占用",
                    "Alt+C 已被其它程序占用，可用托盘菜单或面板取色。", ToolTipIcon.Warning);
        }

        // ---------- menu ----------
        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            var pick = new ToolStripMenuItem("取色 (Alt+C)");
            pick.Click += delegate { StartPick(); };
            menu.Items.Add(pick);

            var show = new ToolStripMenuItem("显示面板");
            show.Click += delegate { ShowPanel(); };
            menu.Items.Add(show);

            menu.Items.Add(new ToolStripSeparator());

            var fmt = new ToolStripMenuItem("复制格式");
            _miHex = new ToolStripMenuItem("HEX  #RRGGBB", null, delegate { SetFormat(ColorUtils.FormatHex); });
            _miRgb = new ToolStripMenuItem("RGB  rgb(r, g, b)", null, delegate { SetFormat(ColorUtils.FormatRgb); });
            _miHsl = new ToolStripMenuItem("HSL  hsl(h, s%, l%)", null, delegate { SetFormat(ColorUtils.FormatHsl); });
            fmt.DropDownItems.Add(_miHex);
            fmt.DropDownItems.Add(_miRgb);
            fmt.DropDownItems.Add(_miHsl);
            menu.Items.Add(fmt);
            UpdateFormatChecks();

            _miAutoStart = new ToolStripMenuItem("开机自启");
            _miAutoStart.Checked = Settings.IsAutoStartEnabled();
            _miAutoStart.Click += delegate
            {
                bool enable = !_miAutoStart.Checked;
                Settings.SetAutoStart(enable);
                _miAutoStart.Checked = Settings.IsAutoStartEnabled();
            };
            menu.Items.Add(_miAutoStart);

            menu.Items.Add(new ToolStripSeparator());

            var exit = new ToolStripMenuItem("退出");
            exit.Click += delegate { ExitApp(); };
            menu.Items.Add(exit);

            return menu;
        }

        private void SetFormat(string fmt)
        {
            _settings.CopyFormat = fmt;
            _settings.Save();
            UpdateFormatChecks();
        }

        private void UpdateFormatChecks()
        {
            _miHex.Checked = _settings.CopyFormat == ColorUtils.FormatHex;
            _miRgb.Checked = _settings.CopyFormat == ColorUtils.FormatRgb;
            _miHsl.Checked = _settings.CopyFormat == ColorUtils.FormatHsl;
        }

        // ---------- panel ----------
        private void EnsurePanel()
        {
            if (_panel != null && !_panel.IsDisposed) return;
            _panel = new ColorPanelForm();
            _panel.StartPickRequested += StartPick;
            _panel.HistoryColorChosen += delegate(Color c) { CopyToClipboard(c); };
            _panel.RefreshHistory(_settings.History);
            if (_settings.History.Count > 0)
                _panel.SetColor(_settings.History[0]);
        }

        private void ShowPanel()
        {
            EnsurePanel();
            _panel.ShowPanel();
        }

        // ---------- picking ----------
        private void StartPick()
        {
            if (_session != null && _session.IsActive) return;
            _session = new PickSession();
            _session.Picked += OnPicked;
            _session.Cancelled += delegate { _session = null; };
            _session.Start();
        }

        private void OnPicked(Color c)
        {
            _session = null;
            _settings.AddHistory(c);
            _settings.Save();

            CopyToClipboard(c);

            if (_panel != null && !_panel.IsDisposed)
            {
                _panel.SetColor(c);
                _panel.RefreshHistory(_settings.History);
            }

            string copied = ColorUtils.Format(c, _settings.CopyFormat);
            _tray.ShowBalloonTip(1500, "已取色并复制", copied, ToolTipIcon.None);
        }

        private void CopyToClipboard(Color c)
        {
            string text = ColorUtils.Format(c, _settings.CopyFormat);
            try { Clipboard.SetText(text); }
            catch { /* clipboard busy */ }
        }

        // ---------- lifecycle ----------
        private void ExitApp()
        {
            try { _settings.Save(); }
            catch { }

            if (_session != null && _session.IsActive)
            {
                // nothing else to do; session owns its own teardown on next event,
                // but force-hide tray now.
            }

            _tray.Visible = false;
            _tray.Dispose();
            _hotkey.Dispose();
            if (_panel != null && !_panel.IsDisposed) _panel.Dispose();

            ExitThread();
        }

        // A small palette + crosshair glyph generated at runtime, so there is no .ico file to ship.
        private static Icon BuildIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    var rect = new Rectangle(2, 2, 28, 28);
                    using (var lg = new LinearGradientBrush(rect, Color.Red, Color.Blue, 45f))
                    {
                        var blend = new ColorBlend();
                        blend.Colors = new Color[]
                        {
                            Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta
                        };
                        blend.Positions = new float[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f };
                        lg.InterpolationColors = blend;
                        g.FillEllipse(lg, rect);
                    }
                    using (var pen = new Pen(Color.White, 2f))
                    {
                        g.DrawLine(pen, 16, 8, 16, 24);
                        g.DrawLine(pen, 8, 16, 24, 16);
                    }
                    using (var pen = new Pen(Color.FromArgb(60, 60, 60), 1f))
                        g.DrawEllipse(pen, rect);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        // Hidden message window that owns the global hotkey.
        private class HotkeyWindow : NativeWindow, IDisposable
        {
            public event Action HotkeyPressed;
            private const int Id = 0xA01;

            public HotkeyWindow()
            {
                CreateHandle(new CreateParams());
            }

            public bool Register(uint modifiers, uint vk)
            {
                return Native.RegisterHotKey(this.Handle, Id, modifiers, vk);
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == Id)
                {
                    if (HotkeyPressed != null) HotkeyPressed();
                }
                base.WndProc(ref m);
            }

            public void Dispose()
            {
                try { Native.UnregisterHotKey(this.Handle, Id); }
                catch { }
                DestroyHandle();
            }
        }
    }
}
