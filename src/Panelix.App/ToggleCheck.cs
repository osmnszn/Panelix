using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class ToggleCheck : CheckBox, IThemed
	{
		public ToggleCheck()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnCheckedChanged(EventArgs e)
		{
			Invalidate();
			base.OnCheckedChanged(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			float num = ((!Ui.Rtl) ? (base.Width - 44 - 2) : 2);
			float num2 = (float)(base.Height - 26) / 2f;
			RectangleF r = new RectangleF(num, num2, 44f, 26f);
			Color color = UiStyle.Accent;
			Color color2 = ((!UiStyle.Dark) ? Color.FromArgb(209, 209, 214) : Color.FromArgb(UiStyle.Surface.R + (UiStyle.Fore.R - UiStyle.Surface.R) / 4, UiStyle.Surface.G + (UiStyle.Fore.G - UiStyle.Surface.G) / 4, UiStyle.Surface.B + (UiStyle.Fore.B - UiStyle.Surface.B) / 4));
			if (!base.Enabled)
			{
				color = Color.FromArgb(110, color);
				color2 = Color.FromArgb(110, color2);
			}
			Ui.Fill(graphics, (!base.Checked) ? color2 : color, r, 3f);
			float x = ((base.Checked == Ui.Rtl) ? (num + 2f) : (num + 44f - 26f + 2f));
			Ui.Fill(graphics, Color.FromArgb(50, 0, 0, 0), new RectangleF(x, num2 + 3f, 22f, 22f), 2f);
			Ui.Fill(graphics, Color.White, new RectangleF(x, num2 + 2f, 22f, 22f), 2f);
			Rectangle r2 = new Rectangle(Ui.Rtl ? 58 : 0, 0, base.Width - 44 - 14, base.Height);
			Ui.Text(graphics, Text, Font, (!base.Enabled) ? UiStyle.Sub : UiStyle.Fore, r2);
			if (Focused && ShowFocusCues)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, new RectangleF(r.X - 2f, r.Y - 2f, r.Width + 4f, r.Height + 4f), 5f, 2f);
			}
		}
	}
}
