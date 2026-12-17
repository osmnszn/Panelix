using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Panelix.Theming;

namespace Panelix.App
{
	public sealed class LayerList : Control, IThemed
	{
		private readonly ThemeEditorForm _f;

		private readonly VScrollBar _sb = new VScrollBar
		{
			Visible = false
		};

		private const int RowH = 40;

		private int _hover = -1;

		private List<Widget> _items = new List<Widget>();

		private int Offset => _sb.Visible ? _sb.Value : 0;

		public LayerList(ThemeEditorForm f)
		{
			_f = f;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.Controls.Add(_sb);
			_sb.Scroll += delegate
			{
				Invalidate();
			};
			base.Resize += delegate
			{
				UpdateScroll();
			};
		}

		public void Restyle()
		{
			Invalidate();
		}

		public void Reload()
		{
			_items = ((_f.Theme != null) ? Enumerable.Reverse(_f.Theme.Widgets).ToList() : new List<Widget>());
			UpdateScroll();
			Invalidate();
		}

		private void UpdateScroll()
		{
			int num = _items.Count * 40;
			_sb.SetBounds(base.Width - 12, 0, 12, base.Height);
			_sb.Visible = num > base.Height;
			_sb.Maximum = Math.Max(0, num - 1);
			_sb.LargeChange = Math.Max(1, base.Height);
			_sb.SmallChange = 40;
			if (!_sb.Visible)
			{
				_sb.Value = 0;
			}
		}

		public void EnsureVisible(Widget w)
		{
			int num = _items.IndexOf(w);
			if (num >= 0 && _sb.Visible)
			{
				int num2 = num * 40;
				if (num2 < _sb.Value)
				{
					_sb.Value = num2;
				}
				else if (num2 + 40 > _sb.Value + base.Height)
				{
					_sb.Value = Math.Min(_sb.Maximum - _sb.LargeChange + 1, num2 + 40 - base.Height);
				}
				Invalidate();
			}
		}

		private int At(Point p)
		{
			int num = (p.Y + Offset) / 40;
			return (num < 0 || num >= _items.Count) ? (-1) : num;
		}

		private Rectangle EyeRect(int i)
		{
			int num = i * 40 - Offset;
			return new Rectangle((!Lang.Rtl) ? (base.Width - (_sb.Visible ? 14 : 0) - 34) : 6, num + 6, 28, 28);
		}

		protected override void OnMouseWheel(MouseEventArgs e)
		{
			if (_sb.Visible)
			{
				_sb.Value = Math.Max(0, Math.Min(_sb.Maximum - _sb.LargeChange + 1, _sb.Value - Math.Sign(e.Delta) * 40));
				Invalidate();
			}
			base.OnMouseWheel(e);
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			int num = At(e.Location);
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

		protected override void OnMouseDown(MouseEventArgs e)
		{
			Focus();
			int num = At(e.Location);
			if (num < 0)
			{
				return;
			}
			Widget w = _items[num];
			if (e.Button == MouseButtons.Left && EyeRect(num).Contains(e.Location))
			{
				_f.ToggleHidden(w);
				return;
			}
			_f.SelectWidget(w);
			if (e.Button == MouseButtons.Right)
			{
				_f.ShowLayerMenu(w, this, e.Location);
			}
			base.OnMouseDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			int num = base.Width - (_sb.Visible ? 14 : 0);
			if (_items.Count == 0)
			{
				Ui.Text(graphics, Lang.T("Henüz öğe yok. Ekle'ye basın."), UiStyle.F(13f), UiStyle.Sub, new Rectangle(8, 4, num - 16, 40));
				return;
			}
			for (int i = 0; i < _items.Count; i++)
			{
				int num2 = i * 40 - Offset;
				if (num2 + 40 < 0 || num2 > base.Height)
				{
					continue;
				}
				Widget widget = _items[i];
				bool flag = widget == _f.SelectedWidget;
				RectangleF r = new RectangleF(0f, num2 + 1, num, 38f);
				if (flag)
				{
					Ui.Fill(graphics, Color.FromArgb((!UiStyle.Dark) ? 36 : 46, UiStyle.Accent), r, 8f);
				}
				else if (i == _hover)
				{
					Ui.Fill(graphics, UiStyle.Hover, r, 8f);
				}
				Color c = ((!widget.Hidden) ? UiStyle.Fore : UiStyle.Sub);
				Ui.Text(graphics, ThemeEditorForm.Glyph(widget), UiStyle.F(14f, 2), (!flag) ? UiStyle.Sub : UiStyle.AccentLine, new Rectangle((!Lang.Rtl) ? 6 : (num - 34), num2, 26, 40), center: true);
				Ui.Text(graphics, _f.Describe(widget), UiStyle.F(14f, flag ? 2 : 0), c, new Rectangle((!Lang.Rtl) ? 38 : 40, num2, num - 82, 40));
				Rectangle rectangle = EyeRect(i);
				if (i != _hover && !widget.Hidden && !flag)
				{
					continue;
				}
				Color color = (widget.Hidden ? UiStyle.Sub : ((i != _hover) ? UiStyle.Sub : UiStyle.Fore));
				using (Pen pen = new Pen(color, 1.4f))
				{
					float num3 = (float)rectangle.X + (float)rectangle.Width / 2f;
					float num4 = (float)rectangle.Y + (float)rectangle.Height / 2f;
					using (GraphicsPath graphicsPath = new GraphicsPath())
					{
						graphicsPath.AddBezier(num3 - 8f, num4, num3 - 4f, num4 - 6f, num3 + 4f, num4 - 6f, num3 + 8f, num4);
						graphicsPath.AddBezier(num3 + 8f, num4, num3 + 4f, num4 + 6f, num3 - 4f, num4 + 6f, num3 - 8f, num4);
						graphics.DrawPath(pen, graphicsPath);
					}
					graphics.DrawEllipse(pen, num3 - 2.5f, num4 - 2.5f, 5f, 5f);
					if (widget.Hidden)
					{
						graphics.DrawLine(pen, num3 - 8f, num4 + 6f, num3 + 8f, num4 - 6f);
					}
				}
			}
		}
	}
}
