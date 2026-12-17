using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class NavButton : Control, IThemed
	{
		public string Icon;

		private bool _sel;

		private bool _hover;

		public bool Selected
		{
			get
			{
				return _sel;
			}
			set
			{
				_sel = value;
				Invalidate();
			}
		}

		public NavButton(string icon, string text)
		{
			Icon = icon;
			Text = text;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.Height = 44;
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

		protected override void OnTextChanged(EventArgs e)
		{
			Invalidate();
			base.OnTextChanged(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Enter || k == Keys.Space || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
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
			graphics.Clear(UiStyle.Nav);
			Ui.Smooth(graphics);
			RectangleF r = new RectangleF(0f, 0f, base.Width, base.Height);
			if (_sel)
			{
				Ui.Fill(graphics, UiStyle.NavActive, r, UiStyle.Radius);
			}
			else if (_hover)
			{
				Ui.Fill(graphics, Color.FromArgb(110, UiStyle.NavActive), r, UiStyle.Radius);
			}
			float x = ((!Ui.Rtl) ? 14 : (base.Width - 14 - 20));
			Icons.Draw(graphics, Icon, new RectangleF(x, (float)(base.Height - 20) / 2f, 20f, 20f), (!_sel) ? UiStyle.NavText : UiStyle.NavIcon);
			int x2 = ((!Ui.Rtl) ? 46 : 8);
			Ui.Text(graphics, Text, UiStyle.F(15f, _sel ? 2 : 0), (!_sel) ? UiStyle.NavText : UiStyle.NavFore, new Rectangle(x2, 0, base.Width - 54, base.Height));
			if (Focused && ShowFocusCues)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, new RectangleF(1f, 1f, base.Width - 2, base.Height - 2), UiStyle.Radius, 2f);
			}
		}
	}
}
