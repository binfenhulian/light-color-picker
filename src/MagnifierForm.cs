using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace LightColorPicker
{
    // A borderless, non-activating, top-most loupe that follows the cursor and shows a
    // zoomed-in view of the pixels under it, with the exact center pixel marked.
    internal class MagnifierForm : Form
    {
        public const int CaptureSize = 31;   // odd so there is a true center pixel
        private const int Zoom = 9;           // each captured pixel -> 9x9 on screen
        private const int Content = CaptureSize * Zoom;  // 279
        private const int InfoH = 52;
        private const int CursorOffset = 24;

        private Bitmap _zoom;
        private Color _center = Color.Black;
        private int _px, _py;

        public MagnifierForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            Width = Content + 2;
            Height = Content + InfoH + 2;
            BackColor = Color.FromArgb(30, 30, 30);
        }

        // Never take focus away from whatever the user is hovering.
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOPMOST;
                return cp;
            }
        }

        // Called from the pick session on every cursor move.
        public void UpdateView(Bitmap zoomSource, Color center, int physX, int physY)
        {
            Bitmap old = _zoom;
            _zoom = zoomSource;
            _center = center;
            _px = physX;
            _py = physY;
            if (old != null) old.Dispose();

            Reposition(physX, physY);
            Invalidate();
        }

        private void Reposition(int x, int y)
        {
            Rectangle scr = Screen.FromPoint(new Point(x, y)).Bounds;
            int left = x + CursorOffset;
            int top = y + CursorOffset;
            if (left + Width > scr.Right) left = x - CursorOffset - Width;
            if (top + Height > scr.Bottom) top = y - CursorOffset - Height;
            if (left < scr.Left) left = scr.Left;
            if (top < scr.Top) top = scr.Top;
            Location = new Point(left, top);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // Zoomed pixels.
            if (_zoom != null)
            {
                g.DrawImage(_zoom, new Rectangle(1, 1, Content, Content),
                    new Rectangle(0, 0, _zoom.Width, _zoom.Height), GraphicsUnit.Pixel);
            }

            // Center-pixel reticle: a white box with a black outline so it's visible on any color.
            int c = CaptureSize / 2; // 15
            Rectangle pixRect = new Rectangle(1 + c * Zoom, 1 + c * Zoom, Zoom, Zoom);
            using (Pen black = new Pen(Color.Black, 1f))
            using (Pen white = new Pen(Color.White, 1f))
            {
                Rectangle outer = Rectangle.Inflate(pixRect, 1, 1);
                g.DrawRectangle(black, outer);
                g.DrawRectangle(white, pixRect);
            }

            // Border.
            using (Pen border = new Pen(Color.FromArgb(80, 80, 80), 1f))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            // Info strip.
            int iy = Content + 2;
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(30, 30, 30)))
                g.FillRectangle(bg, 0, iy, Width, InfoH);

            // Swatch of the exact picked color.
            Rectangle sw = new Rectangle(6, iy + 6, 40, 40);
            using (SolidBrush b = new SolidBrush(_center))
                g.FillRectangle(b, sw);
            using (Pen p = new Pen(Color.FromArgb(120, 120, 120), 1f))
                g.DrawRectangle(p, sw);

            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (Font f = new Font("Consolas", 9f))
            using (Font fs = new Font("Consolas", 8f))
            using (SolidBrush text = new SolidBrush(Color.White))
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(170, 170, 170)))
            {
                int tx = sw.Right + 8;
                g.DrawString(ColorUtils.ToHex(_center), f, text, tx, iy + 5);
                g.DrawString(ColorUtils.ToRgb(_center), fs, dim, tx, iy + 21);
                g.DrawString(string.Format("x:{0}  y:{1}", _px, _py), fs, dim, tx, iy + 35);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _zoom != null)
            {
                _zoom.Dispose();
                _zoom = null;
            }
            base.Dispose(disposing);
        }
    }
}
