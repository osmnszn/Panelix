using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class Segmented : Control, IThemed
	{
		private string[] _items = new string[0];

		private int _sel;

		private int _hover = -1;

		public string[] Items
		{
			get
			{
				return _items;
			}
			set
			{
				_items = value ?? new string[0];
				Invalidate();
			}
		}

		public int SelectedIndex
		{
			get
			{
				return _sel;
			}
			set
			{
				if (_sel != value)
				{
					_sel = value;
					Invalidate();
				}
			}
		}

		public event Action Changed;

		public Segmented()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
			base.Height = 44;
			Font = UiStyle.F(15f, 2);
			base.TabStop = true;
		}

		public void Restyle()
		{
			Invalidate();
		}

		private int At(int x)
		{
			if (_items.Length == 0)
			{
				return -1;
			}
			int num = (x - 4) * _items.Length / Math.Max(1, base.Width - 8);
			if (Ui.Rtl)
			{
				num = _items.Length - 1 - num;
			}
			return Math.Max(0, Math.Min(_items.Length - 1, num));
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			int num = At(e.X);
			if (num != _hover)
			{
				_hover = num;
				Invalidate();
			}
			base.OnMouseMove(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = -1;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseClick(MouseEventArgs e)
		{
			Select(At(e.X));
			Focus();
			base.OnMouseClick(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Left || k == Keys.Right || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			int num = ((e.KeyCode == Keys.Left) ? (-1) : ((e.KeyCode == Keys.Right) ? 1 : 0));
			if (Ui.Rtl)
			{
				num = -num;
			}
			if (num != 0)
			{
				Select(Math.Max(0, Math.Min(_items.Length - 1, _sel + num)));
			}
			base.OnKeyDown(e);
		}

		private void Select(int i)
		{
			if (i >= 0 && i != _sel)
			{
				_sel = i;
				Invalidate();
				this.Changed?.Invoke();
			}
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
			Ui.Fill(r: new RectangleF(0f, 0f, base.Width, base.Height), g: graphics, c: UiStyle.Raised, rad: UiStyle.Radius + 2);
			if (_items.Length == 0)
			{
				return;
			}
			float num = ((float)base.Width - 8f) / (float)_items.Length;
			for (int i = 0; i < _items.Length; i++)
			{
				int num2 = ((!Ui.Rtl) ? i : (_items.Length - 1 - i));
				RectangleF rectangleF = new RectangleF(4f + (float)num2 * num, 4f, num, base.Height - 8);
				bool flag = i == _sel;
				if (flag)
				{
					Ui.Fill(graphics, UiStyle.Accent, rectangleF, UiStyle.Radius);
				}
				else if (i == _hover)
				{
					Ui.Fill(graphics, Color.FromArgb(28, UiStyle.Fore), rectangleF, UiStyle.Radius);
				}
				Ui.Text(graphics, _items[i], Font, (!flag) ? UiStyle.Fore : UiStyle.AccentFore, Rectangle.Round(rectangleF), center: true);
			}
			if (Focused && ShowFocusCues)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, new RectangleF(1f, 1f, base.Width - 2, base.Height - 2), UiStyle.Radius + 2, 2f);
			}
		}
	}
}
