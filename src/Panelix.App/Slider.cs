using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class Slider : Control, IThemed
	{
		private int _v;

		private bool _drag;

		public int Value
		{
			get
			{
				return _v;
			}
			set
			{
				_v = Math.Max(0, Math.Min(100, value));
				Invalidate();
			}
		}

		public event Action Changed;

		public event Action Committed;

		public Slider()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.Height = 28;
			Cursor = Cursors.Hand;
			base.TabStop = true;
		}

		public void Restyle()
		{
			Invalidate();
		}

		private void SetFrom(int x)
		{
			double num = ((double)x - 10.0) / (double)Math.Max(1, base.Width - 20);
			if (Ui.Rtl)
			{
				num = 1.0 - num;
			}
			int num2 = (int)Math.Round(Math.Max(0.0, Math.Min(1.0, num)) * 100.0);
			if (num2 != _v)
			{
				_v = num2;
				Invalidate();
				this.Changed?.Invoke();
			}
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			_drag = true;
			Focus();
			SetFrom(e.X);
			base.OnMouseDown(e);
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			if (_drag)
			{
				SetFrom(e.X);
			}
			base.OnMouseMove(e);
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			if (_drag)
			{
				_drag = false;
				this.Committed?.Invoke();
			}
			base.OnMouseUp(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Left || k == Keys.Right || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			int num = ((e.KeyCode == Keys.Left) ? (-5) : ((e.KeyCode == Keys.Right) ? 5 : 0));
			if (Ui.Rtl)
			{
				num = -num;
			}
			if (num != 0)
			{
				Value = _v + num;
				this.Changed?.Invoke();
				this.Committed?.Invoke();
			}
			base.OnKeyDown(e);
		}

		protected override void OnGotFocus(EventArgs e)
		{
			Invalidate();
			base.OnGotFocus(e);
		}

		protected override void OnLostFocus(EventArgs e)
		{
			Invalidate();
			base.OnLostFocus(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			float num = (float)base.Height / 2f;
			float num2 = 10f;
			float num3 = base.Width - 10;
			float num4 = num2 + (num3 - num2) * (float)_v / 100f;
			if (Ui.Rtl)
			{
				num4 = num3 - (num3 - num2) * (float)_v / 100f;
			}
			Ui.Fill(graphics, UiStyle.Raised, new RectangleF(num2, num - 3f, num3 - num2, 6f), 3f);
			if (Ui.Rtl)
			{
				Ui.Fill(graphics, UiStyle.Accent, new RectangleF(num4, num - 3f, num3 - num4, 6f), 3f);
			}
			else
			{
				Ui.Fill(graphics, UiStyle.Accent, new RectangleF(num2, num - 3f, num4 - num2, 6f), 3f);
			}
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
			{
				graphics.FillEllipse(brush, num4 - 10f, num - 9f, 20f, 20f);
			}
			using (SolidBrush brush2 = new SolidBrush(Color.White))
			{
				graphics.FillEllipse(brush2, num4 - 10f, num - 10f, 20f, 20f);
			}
			if (Focused && ShowFocusCues)
			{
				using (Pen pen = new Pen(UiStyle.Fore, 2f))
				{
					graphics.DrawEllipse(pen, num4 - 11f, num - 11f, 22f, 22f);
				}
			}
		}
	}
}
