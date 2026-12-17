using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public class ThemeSwatch : Control, IThemed
	{
		public string Mode;

		public string Title;

		public string Desc;

		private bool _checked;

		private bool _hover;

		public static Image Shot;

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

		public ThemeSwatch(string mode, string title, string desc)
		{
			Mode = mode;
			Title = title;
			Desc = desc;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
			base.TabStop = true;
			base.AccessibleName = title;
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
			this.Picked?.Invoke();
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
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Color[] array = UiStyle.PreviewColors(Mode);
			RectangleF rectangleF = new RectangleF(3f, 3f, base.Width - 6, base.Height - 30);
			using (GraphicsPath clip = Ui.Round(rectangleF, 8f))
			{
				GraphicsState gstate = graphics.Save();
				graphics.SetClip(clip);
				using (SolidBrush brush = new SolidBrush(array[0]))
				{
					graphics.FillRectangle(brush, rectangleF);
				}
				float num = rectangleF.Width * 0.28f;
				using (SolidBrush brush2 = new SolidBrush(array[1]))
				{
					graphics.FillRectangle(brush2, rectangleF.X, rectangleF.Y, num, rectangleF.Height);
				}
				Ui.Fill(graphics, Color.FromArgb(70, array[5]), new RectangleF(rectangleF.X + 5f, rectangleF.Y + 8f, num - 10f, 8f), 3f);
				Ui.Fill(graphics, Color.FromArgb(90, array[6]), new RectangleF(rectangleF.X + 5f, rectangleF.Y + 21f, num - 14f, 5f), 2f);
				Ui.Fill(graphics, Color.FromArgb(90, array[6]), new RectangleF(rectangleF.X + 5f, rectangleF.Y + 31f, num - 18f, 5f), 2f);
				float num2 = rectangleF.X + num + 7f;
				float num3 = rectangleF.Right - num2 - 7f;
				Ui.Fill(graphics, array[2], new RectangleF(num2, rectangleF.Y + 8f, num3 * 0.58f, rectangleF.Height - 16f), 4f);
				Ui.Fill(graphics, array[2], new RectangleF(num2 + num3 * 0.62f, rectangleF.Y + 8f, num3 * 0.38f, (rectangleF.Height - 20f) / 2f), 4f);
				Ui.Fill(graphics, array[5], new RectangleF(num2 + num3 * 0.62f, rectangleF.Bottom - 8f - 10f, num3 * 0.38f, 10f), 3f);
				graphics.Restore(gstate);
			}
			Ui.Stroke(graphics, _checked ? UiStyle.AccentLine : ((!_hover) ? Color.FromArgb(40, UiStyle.Fore) : UiStyle.Border), rectangleF, 8f, (!_checked) ? 1f : 2.5f);
			Ui.Text(graphics, Title, UiStyle.F(13f, _checked ? 2 : 0), (!_checked) ? UiStyle.Sub : UiStyle.Fore, new Rectangle(2, base.Height - 24, base.Width - 4, 22), center: true);
			if (Focused && ShowFocusCues)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, new RectangleF(1f, 1f, base.Width - 2, base.Height - 2), 9f, 2f);
			}
		}
	}
}
