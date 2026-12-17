using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class KProgress : Control, IThemed
	{
		private double _value = -1.0;

		private float _phase;

		private readonly Timer _t = new Timer
		{
			Interval = 30
		};

		public Color? FillColor;

		public double Value
		{
			get
			{
				return _value;
			}
			set
			{
				_value = value;
				_t.Enabled = value < 0.0 && base.Visible;
				Invalidate();
			}
		}

		public KProgress()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			base.Height = 6;
			_t.Tick += delegate
			{
				_phase = (_phase + 0.018f) % 1.4f;
				Invalidate();
			};
			_t.Start();
		}

		protected override void OnVisibleChanged(EventArgs e)
		{
			_t.Enabled = _value < 0.0 && base.Visible;
			base.OnVisibleChanged(e);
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
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			float rad = (float)base.Height / 2f;
			Ui.Fill(graphics, UiStyle.Raised, new RectangleF(0f, 0f, base.Width, base.Height), rad);
			Color? fillColor = FillColor;
			Color c = ((!fillColor.HasValue) ? UiStyle.Accent : fillColor.Value);
			if (_value >= 0.0)
			{
				float num = (float)((double)base.Width * Math.Max(0.0, Math.Min(1.0, _value)));
				if (num > 1f)
				{
					Ui.Fill(graphics, c, new RectangleF((!Lang.Rtl) ? 0f : ((float)base.Width - num), 0f, num, base.Height), rad);
				}
				return;
			}
			float width = (float)base.Width * 0.3f;
			float x = (_phase - 0.3f) * (float)base.Width;
			RectangleF r = RectangleF.Intersect(new RectangleF(x, 0f, width, base.Height), new RectangleF(0f, 0f, base.Width, base.Height));
			if (r.Width > 1f)
			{
				Ui.Fill(graphics, c, r, rad);
			}
		}
	}
}
