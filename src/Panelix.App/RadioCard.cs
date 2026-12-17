using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class RadioCard : Control, IThemed
	{
		public string Title;

		public string Desc;

		private bool _checked;

		private bool _hover;

		public bool Checked
		{
			get
			{
				return _checked;
			}
			set
			{
				_checked = value;
				Invalidate();
			}
		}

		public event Action Picked;

		public RadioCard(string title, string desc)
		{
			Title = title;
			Desc = desc;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
			base.TabStop = true;
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			_hover = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnClick(EventArgs e)
		{
			Focus();
			if (!_checked)
			{
				this.Picked?.Invoke();
			}
			base.OnClick(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Space || k == Keys.Enter || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
			{
				OnClick(EventArgs.Empty);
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
			RectangleF r = new RectangleF(0f, 0f, base.Width, base.Height);
			Ui.Fill(graphics, (!_hover || _checked) ? UiStyle.Raised : UiStyle.Hover, r, UiStyle.Radius);
			Ui.Stroke(graphics, _checked ? UiStyle.Accent : ((!Focused || !ShowFocusCues) ? UiStyle.Raised : UiStyle.Border), r, UiStyle.Radius, 2f);
			int num = ((!Ui.Rtl) ? 14 : (base.Width - 32));
			RectangleF rect = new RectangleF(num, 14f, 18f, 18f);
			using (Pen pen = new Pen((!_checked) ? UiStyle.Sub : UiStyle.Accent, 2f))
			{
				graphics.DrawEllipse(pen, rect);
			}
			if (_checked)
			{
				using (SolidBrush brush = new SolidBrush(UiStyle.Accent))
				{
					graphics.FillEllipse(brush, rect.X + 5f, rect.Y + 5f, 8f, 8f);
				}
			}
			int x = ((!Ui.Rtl) ? 44 : 12);
			int width = base.Width - 56;
			Ui.Text(graphics, Title, UiStyle.F(15f, 2), UiStyle.Fore, new Rectangle(x, 10, width, 24));
			Ui.Text(graphics, Desc, UiStyle.F(13f), UiStyle.Sub, new Rectangle(x, 34, width, base.Height - 40), center: false, vcenter: false, wrap: true);
		}
	}
}
