using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Panelix.Sensors;

namespace Panelix.App
{
	public class SpectrumView : Control, IThemed
	{
		private readonly Timer _t = new Timer
		{
			Interval = 50
		};

		public SpectrumView()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint, value: true);
			BackColor = Color.Transparent;
			_t.Tick += delegate
			{
				if (base.Visible && FindForm() != null && FindForm().Visible && FindForm().WindowState != FormWindowState.Minimized)
				{
					Invalidate();
				}
			};
			_t.Start();
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_t.Dispose();
			}
			base.Dispose(disposing);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			float[] bands = MusicSource.Bands;
			int num = 12;
			float num2 = 2f;
			float num3 = ((float)base.Width - num2 * (float)(num - 1)) / (float)num;
			Graphics graphics = e.Graphics;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (SolidBrush brush = new SolidBrush(UiStyle.Accent))
			{
				for (int i = 0; i < num; i++)
				{
					float num4 = 0f;
					for (int j = 0; j < 3; j++)
					{
						num4 = Math.Max(num4, bands[Math.Min(bands.Length - 1, i * 8 / 3 + j)]);
					}
					float num5 = Math.Max(3f, num4 * (float)base.Height);
					graphics.FillRectangle(brush, (float)i * (num3 + num2), (float)base.Height - num5, num3, num5);
				}
			}
		}
	}
}
