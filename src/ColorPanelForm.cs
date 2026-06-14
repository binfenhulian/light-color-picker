using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace LightColorPicker
{
    // The value panel shown from the tray. Displays the current color in HEX/RGB/HSL with
    // per-format copy buttons, plus the recent-color history. Closing it just hides it.
    internal class ColorPanelForm : Form
    {
        public event Action StartPickRequested;
        public event Action<Color> HistoryColorChosen;

        private readonly Panel _swatch;
        private readonly TextBox _hexBox;
        private readonly TextBox _rgbBox;
        private readonly TextBox _hslBox;
        private readonly FlowLayoutPanel _historyPanel;
        private readonly ToolTip _tip = new ToolTip();

        private Color _current = Color.White;

        public ColorPanelForm()
        {
            Text = "轻量拾色器";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(372, 330);
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = Color.White;

            _swatch = new Panel();
            _swatch.SetBounds(12, 12, 96, 96);
            _swatch.BorderStyle = BorderStyle.FixedSingle;
            _swatch.BackColor = _current;
            Controls.Add(_swatch);

            int rx = 124;
            int rw = 150;
            _hexBox = AddRow("HEX", rx, 14, rw);
            _rgbBox = AddRow("RGB", rx, 48, rw);
            _hslBox = AddRow("HSL", rx, 82, rw);

            var pick = new Button();
            pick.Text = "取色 (Alt+C)";
            pick.SetBounds(12, 122, 348, 32);
            pick.FlatStyle = FlatStyle.System;
            pick.Click += delegate { if (StartPickRequested != null) StartPickRequested(); };
            Controls.Add(pick);

            var hist = new Label();
            hist.Text = "历史";
            hist.SetBounds(12, 164, 100, 18);
            hist.ForeColor = Color.Gray;
            Controls.Add(hist);

            _historyPanel = new FlowLayoutPanel();
            _historyPanel.SetBounds(12, 184, 348, 130);
            _historyPanel.BorderStyle = BorderStyle.FixedSingle;
            _historyPanel.AutoScroll = true;
            _historyPanel.BackColor = Color.FromArgb(248, 248, 248);
            Controls.Add(_historyPanel);
        }

        // One labelled, read-only value field with a Copy button.
        private TextBox AddRow(string label, int x, int y, int width)
        {
            var lbl = new Label();
            lbl.Text = label;
            lbl.SetBounds(x, y + 3, 34, 18);
            lbl.ForeColor = Color.Gray;
            Controls.Add(lbl);

            var box = new TextBox();
            box.SetBounds(x + 34, y, width - 34, 24);
            box.ReadOnly = true;
            box.BackColor = Color.White;
            Controls.Add(box);

            var copy = new Button();
            copy.Text = "复制";
            copy.SetBounds(x + width + 4, y - 1, 56, 26);
            copy.FlatStyle = FlatStyle.System;
            copy.Click += delegate { CopyText(box.Text); };
            Controls.Add(copy);

            return box;
        }

        private void CopyText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try { Clipboard.SetText(text); }
            catch { /* clipboard occasionally busy; ignore */ }
        }

        public void SetColor(Color c)
        {
            _current = c;
            _swatch.BackColor = c;
            _hexBox.Text = ColorUtils.ToHex(c);
            _rgbBox.Text = ColorUtils.ToRgb(c);
            _hslBox.Text = ColorUtils.ToHsl(c);
        }

        public void RefreshHistory(List<Color> history)
        {
            _historyPanel.SuspendLayout();
            _historyPanel.Controls.Clear();
            foreach (var c in history)
            {
                var b = new Button();
                b.BackColor = c;
                b.Size = new Size(28, 28);
                b.Margin = new Padding(3);
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
                b.TabStop = false;
                Color captured = c;
                _tip.SetToolTip(b, ColorUtils.ToHex(c));
                b.Click += delegate
                {
                    SetColor(captured);
                    if (HistoryColorChosen != null) HistoryColorChosen(captured);
                };
                _historyPanel.Controls.Add(b);
            }
            _historyPanel.ResumeLayout();
        }

        // Hide instead of dispose when the user clicks the X, so the tray app keeps running.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        public void ShowPanel()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }
    }
}
