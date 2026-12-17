using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class KListBox : Control
	{
		public readonly List<string> Items = new List<string>();

		public int RowHeight = 34;

		public int Selected = -1;

		public Func<int, Color[]> Swatch;

		private int _hover = -1;

		private int _scroll;

		private bool _dragBar;

		private int _dragStartY;

		private int _dragStartScroll;

		private int Inner => base.Height - 8;

		private int MaxScroll => Math.Max(0, Items.Count * RowHeight - Inner);

		private bool HasBar => MaxScroll > 0;

		public event Action<int> Picked;

		public event Action Cancelled;

		public KListBox()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.TabStop = true;
		}

		public int PreferredItemWidth()
		{
			int num = 0;
			foreach (string item in Items)
			{
				num = Math.Max(num, Ui.Measure(item, Font).Width);
			}
			return num;
		}

		private void ScrollTo(int v)
		{
			_scroll = Math.Max(0, Math.Min(MaxScroll, v));
			Invalidate();
		}

		public void ScrollToSelected()
		{
			if (Selected >= 0)
			{
				int num = Selected * RowHeight;
				if (num < _scroll || num + RowHeight > _scroll + Inner)
				{
					ScrollTo(num - Inner / 2 + RowHeight / 2);
				}
			}
		}

		private int At(Point p)
		{
			if (p.Y < 4 || p.Y > base.Height - 4)
			{
				return -1;
			}
			int num = (p.Y - 4 + _scroll) / RowHeight;
			return (num < 0 || num >= Items.Count) ? (-1) : num;
		}

		private RectangleF BarRect()
		{
			float num = Items.Count * RowHeight;
			float num2 = Math.Max(28f, (float)(Inner * Inner) / num);
			float y = 4f + ((float)Inner - num2) * ((float)_scroll / (float)Math.Max(1, MaxScroll));
			return new RectangleF((!Lang.Rtl) ? (base.Width - 9) : 3, y, 5f, num2);
		}

		protected override void OnMouseWheel(MouseEventArgs e)
		{
			ScrollTo(_scroll - Math.Sign(e.Delta) * RowHeight * 3);
			_hover = At(e.Location);
			base.OnMouseWheel(e);
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			if (_dragBar)
			{
				float num = Items.Count * RowHeight;
				ScrollTo(_dragStartScroll + (int)((float)(e.Y - _dragStartY) * num / (float)Inner));
				return;
			}
			int num2 = At(e.Location);
			if (num2 != _hover)
			{
				_hover = num2;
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

		protected override void OnMouseDown(MouseEventArgs e)
		{
			if (HasBar && RectangleF.Inflate(BarRect(), 6f, 0f).Contains(e.Location))
			{
				_dragBar = true;
				_dragStartY = e.Y;
				_dragStartScroll = _scroll;
				base.Capture = true;
			}
			else
			{
				base.OnMouseDown(e);
			}
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			if (_dragBar)
			{
				_dragBar = false;
				base.Capture = false;
				return;
			}
			int num = At(e.Location);
			if (num >= 0 && e.Button == MouseButtons.Left)
			{
				this.Picked?.Invoke(num);
			}
			base.OnMouseUp(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Up || k == Keys.Down || k == Keys.Enter || k == Keys.Escape || k == Keys.PageUp || k == Keys.Next || k == Keys.Home || k == Keys.End || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			int num = ((_hover < 0) ? Selected : _hover);
			int num2 = Math.Max(1, Inner / RowHeight);
			int num3 = num;
			if (e.KeyCode == Keys.Down)
			{
				num3 = Math.Min(Items.Count - 1, num + 1);
			}
			else if (e.KeyCode == Keys.Up)
			{
				num3 = Math.Max(0, num - 1);
			}
			else if (e.KeyCode == Keys.Next)
			{
				num3 = Math.Min(Items.Count - 1, num + num2);
			}
			else if (e.KeyCode == Keys.PageUp)
			{
				num3 = Math.Max(0, num - num2);
			}
			else if (e.KeyCode == Keys.Home)
			{
				num3 = 0;
			}
			else if (e.KeyCode == Keys.End)
			{
				num3 = Items.Count - 1;
			}
			else
			{
				if (e.KeyCode == Keys.Enter && num >= 0)
				{
					this.Picked?.Invoke(num);
					return;
				}
				if (e.KeyCode == Keys.Escape)
				{
					this.Cancelled?.Invoke();
					return;
				}
			}
			if (num3 != num && num3 >= 0)
			{
				_hover = num3;
				int num4 = num3 * RowHeight;
				if (num4 < _scroll)
				{
					ScrollTo(num4);
				}
				else if (num4 + RowHeight > _scroll + Inner)
				{
					ScrollTo(num4 + RowHeight - Inner);
				}
				Invalidate();
			}
			base.OnKeyDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.Raised);
			Ui.Smooth(graphics);
			Rectangle clip = new Rectangle(0, 4, base.Width, Inner);
			graphics.SetClip(clip);
			int num = (HasBar ? 12 : 0);
			for (int i = _scroll / RowHeight; i < Items.Count; i++)
			{
				int num2 = 4 + i * RowHeight - _scroll;
				if (num2 > base.Height)
				{
					break;
				}
				RectangleF r = new RectangleF(4f, num2 + 1, base.Width - 8 - num, RowHeight - 2);
				if (i == _hover)
				{
					Ui.Fill(graphics, UiStyle.Hover, r, 6f);
				}
				bool flag = i == Selected;
				int num3 = ((!Lang.Rtl) ? 34 : 12);
				int num4 = 0;
				if (Swatch != null)
				{
					float num5 = ((RowHeight < 60) ? 38 : 100);
					float num6 = ((RowHeight < 60) ? 20 : (RowHeight - 14));
					KSelect.DrawSwatch(graphics, new RectangleF((!Lang.Rtl) ? 34f : ((float)(base.Width - num - 34) - num5), (float)num2 + ((float)RowHeight - num6) / 2f, num5, num6), Swatch(i));
					num4 = (int)num5 + 14;
				}
				Ui.Text(graphics, Items[i], UiStyle.F(14f, flag ? 2 : 0), UiStyle.Fore, new Rectangle((!Lang.Rtl) ? (num3 + num4) : num3, num2, base.Width - 46 - num - num4, RowHeight));
				if (flag)
				{
					float num7 = ((!Lang.Rtl) ? 18 : (base.Width - num - 20));
					float num8 = (float)num2 + (float)RowHeight / 2f;
					Pen pen = new Pen(UiStyle.AccentLine, 2f);
					pen.StartCap = LineCap.Round;
					pen.EndCap = LineCap.Round;
					pen.LineJoin = LineJoin.Round;
					using (Pen pen2 = pen)
					{
						graphics.DrawLines(pen2, new PointF[3]
						{
							new PointF(num7 - 5f, num8),
							new PointF(num7 - 1.5f, num8 + 3.5f),
							new PointF(num7 + 5f, num8 - 4f)
						});
					}
				}
			}
			graphics.ResetClip();
			if (HasBar)
			{
				Ui.Fill(graphics, Color.FromArgb((!_dragBar) ? 110 : 170, UiStyle.Sub), BarRect(), 2.5f);
			}
		}
	}
}
