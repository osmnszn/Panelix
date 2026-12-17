using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class Chip : Control, IThemed
	{
		public bool Dot;

		public string Tone = "plain";

		public int PreferredWidth => Ui.Measure(Text, Font).Width + ((!Dot) ? 26 : 38);

		public Chip()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			base.Height = 30;
			Font = UiStyle.F(13f, 2);
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnTextChanged(EventArgs e)
		{
			Invalidate();
			base.OnTextChanged(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Color color = ((Tone == "ok") ? UiStyle.Ok : ((Tone == "bad") ? UiStyle.Bad : ((!(Tone == "warn")) ? UiStyle.Sub : UiStyle.AccentLine)));
			Ui.Fill(graphics, (!(Tone == "plain")) ? Color.FromArgb((!UiStyle.Dark) ? 30 : 40, color) : UiStyle.Surface, new RectangleF(0f, 0f, base.Width, base.Height), (float)base.Height / 2f);
			int num = 12;
			if (Dot)
			{
				float x = ((!Ui.Rtl) ? 12 : (base.Width - 12 - 8));
				using (SolidBrush brush = new SolidBrush(color))
				{
					graphics.FillEllipse(brush, x, (float)base.Height / 2f - 4f, 8f, 8f);
				}
				num = 26;
			}
			Ui.Text(graphics, Text, Font, (!(Tone == "plain")) ? color : UiStyle.Sub, new Rectangle((!Ui.Rtl) ? num : 10, 0, base.Width - num - 10, base.Height));
		}
	}
}
