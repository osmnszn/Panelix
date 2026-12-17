using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class ProgressLine : Control, IThemed
	{
		private double _v = -1.0;

		private int _phase;

		private readonly Timer _t = new Timer
		{
			Interval = 40
		};

		public double Value
		{
			get
			{
				return _v;
			}
			set
			{
				_v = value;
				if (_v < 0.0 && base.Visible)
				{
					_t.Start();
				}
				else
				{
					_t.Stop();
				}
				Invalidate();
			}
		}

		public ProgressLine()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			base.Height = 10;
			_t.Tick += delegate
			{
				_phase = (_phase + 3) % 200;
				Invalidate();
			};
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			if (base.Visible && _v < 0.0)
			{
				_t.Start();
			}
			else
			{
				_t.Stop();
			}
			base.OnVisibleChanged(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Ui.Fill(r: new RectangleF(0f, 0f, base.Width, base.Height), g: graphics, c: (!UiStyle.Dark) ? UiStyle.Border : UiStyle.Back, rad: (float)base.Height / 2f);
			if (_v >= 0.0)
			{
				float num = (float)((double)base.Width * Math.Max(0.0, Math.Min(1.0, _v)));
				if (num > 1f)
				{
					Ui.Fill(graphics, UiStyle.Accent, new RectangleF((!Ui.Rtl) ? 0f : ((float)base.Width - num), 0f, num, base.Height), (float)base.Height / 2f);
				}
			}
			else
			{
				float num2 = (float)base.Width * 0.3f;
				float x = ((float)base.Width + num2) * (float)_phase / 200f - num2;
				graphics.SetClip(new RectangleF(0f, 0f, base.Width, base.Height));
				Ui.Fill(graphics, UiStyle.Accent, new RectangleF(x, 0f, num2, base.Height), (float)base.Height / 2f);
			}
		}

		protected override void Dispose(bool d)
		{
			if (d)
			{
				_t.Dispose();
			}
			base.Dispose(d);
		}
	}
}
