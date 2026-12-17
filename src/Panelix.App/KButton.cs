using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class KButton : Control, IThemed
	{
		public string Style = "secondary";

		public string IconKind;

		private bool _hover;

		private bool _down;

		public int PreferredWidth => Ui.Measure(Text, Font).Width + 34;

		public KButton(string text, string style = "secondary")
		{
			Text = text;
			Style = style;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
			base.TabStop = true;
			Font = UiStyle.F(15f, (style == "primary") ? 3 : 0);
			base.Height = 40;
		}

		public void Restyle()
		{
			Invalidate();
		}

		public void PerformClick()
		{
			if (base.Enabled && base.Visible)
			{
				OnClick(EventArgs.Empty);
			}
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
			_down = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			_down = true;
			Focus();
			Invalidate();
			base.OnMouseDown(e);
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			_down = false;
			Invalidate();
			base.OnMouseUp(e);
		}

		protected override void OnEnabledChanged(EventArgs e)
		{
			Invalidate();
			base.OnEnabledChanged(e);
		}

		protected override void OnTextChanged(EventArgs e)
		{
			Invalidate();
			base.OnTextChanged(e);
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

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Enter || k == Keys.Space || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
			{
				OnClick(EventArgs.Empty);
				e.Handled = true;
			}
			base.OnKeyDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			RectangleF r = new RectangleF(0f, 0f, base.Width, base.Height);
			float rad = UiStyle.Radius;
			Color color;
			if (Style == "primary")
			{
				Color c = ((!base.Enabled) ? Color.FromArgb(120, UiStyle.Accent) : (_down ? ControlPaint.Dark(UiStyle.Accent, 0.05f) : ((!_hover) ? UiStyle.Accent : ControlPaint.Light(UiStyle.Accent, 0.25f))));
				Ui.Fill(graphics, c, r, rad);
				color = UiStyle.AccentFore;
			}
			else if (Style == "ghost")
			{
				if (_hover)
				{
					Ui.Fill(graphics, UiStyle.Hover, r, rad);
				}
				color = UiStyle.Link;
			}
			else if (Style == "icon")
			{
				if (_hover || _down)
				{
					Ui.Fill(graphics, UiStyle.Hover, r, (float)base.Height / 2f);
				}
				color = ((!_hover) ? UiStyle.Sub : UiStyle.Fore);
			}
			else if (Style == "destructive")
			{
				Color c2 = ((!base.Enabled) ? Color.FromArgb(110, UiStyle.Bad) : (_down ? ControlPaint.Dark(UiStyle.Bad, 0.05f) : ((!_hover) ? UiStyle.Bad : ControlPaint.Light(UiStyle.Bad, 0.15f))));
				Ui.Fill(graphics, c2, r, rad);
				color = Color.White;
			}
			else
			{
				Color color2 = UiStyle.Raised;
				if (_down)
				{
					color2 = ((!UiStyle.Dark) ? ControlPaint.Dark(color2, 0.06f) : ControlPaint.Light(color2, 0.25f));
				}
				else if (_hover)
				{
					color2 = ((!UiStyle.Dark) ? ControlPaint.Dark(color2, 0.03f) : ControlPaint.Light(color2, 0.12f));
				}
				Ui.Fill(graphics, color2, r, rad);
				color = ((!(Style == "danger")) ? UiStyle.Fore : UiStyle.Bad);
			}
			if (!base.Enabled)
			{
				color = Color.FromArgb(130, color);
			}
			if (IconKind != null)
			{
				float num = (float)Math.Min(base.Width, base.Height) * 0.56f;
				Icons.Draw(graphics, IconKind, new RectangleF(((float)base.Width - num) / 2f, ((float)base.Height - num) / 2f, num, num), color);
			}
			else if (Style == "ghost")
			{
				Ui.Text(graphics, Text, Font, color, new Rectangle(8, 0, base.Width - 16, base.Height));
			}
			else if (Style == "icon")
			{
				Ui.Text(graphics, Text, Font, color, new Rectangle(0, 0, base.Width, base.Height), center: true);
			}
			else
			{
				Ui.Text(graphics, Text, Font, color, new Rectangle(8, 0, base.Width - 16, base.Height), center: true);
			}
			if (Focused && ShowFocusCues)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, new RectangleF(1f, 1f, base.Width - 2, base.Height - 2), rad, 2f);
			}
		}
	}
}
