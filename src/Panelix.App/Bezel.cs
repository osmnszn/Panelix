using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public class Bezel : Control, IThemed
	{
		private Image _img;

		public Image Image
		{
			get
			{
				return _img;
			}
			set
			{
				Image img = _img;
				_img = value;
				Invalidate();
				if (img != null && !object.ReferenceEquals(img, value))
				{
					img.Dispose();
				}
			}
		}

		public Bezel()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			RectangleF r = new RectangleF(0f, 0f, base.Width, base.Height);
			Ui.Fill(graphics, Color.FromArgb(14, 19, 27), r, 18f);
			Ui.Stroke(graphics, (!UiStyle.Dark) ? Color.FromArgb(60, 70, 85) : UiStyle.Border, r, 18f, 1f);
			RectangleF rectangleF = new RectangleF(16f, 16f, base.Width - 32, base.Height - 32);
			if (_img != null)
			{
				float num = Math.Min(rectangleF.Width / (float)_img.Width, rectangleF.Height / (float)_img.Height);
				float num2 = (float)_img.Width * num;
				float num3 = (float)_img.Height * num;
				graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
				graphics.DrawImage(_img, rectangleF.X + (rectangleF.Width - num2) / 2f, rectangleF.Y + (rectangleF.Height - num3) / 2f, num2, num3);
			}
		}
	}
}
