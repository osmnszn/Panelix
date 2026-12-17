using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class AccentDot : Control, IThemed
	{
		public string Hex = "#FFD600";

		private bool _checked;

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

		public AccentDot()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
			base.TabStop = true;
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnEnabledChanged(EventArgs e)
		{
			Cursor = ((!base.Enabled) ? Cursors.Default : Cursors.Hand);
			Invalidate();
			base.OnEnabledChanged(e);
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

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Color color = ColorTranslator.FromHtml(Hex);
			if (!base.Enabled)
			{
				color = Color.FromArgb(70, color);
			}
			float num = 5f;
			using (SolidBrush brush = new SolidBrush(color))
			{
				graphics.FillEllipse(brush, num, num, (float)base.Width - 2f * num, (float)base.Height - 2f * num);
			}
			if (_checked)
			{
				using (Pen pen = new Pen(color, 2.2f))
				{
					graphics.DrawEllipse(pen, 1.5f, 1.5f, base.Width - 3, base.Height - 3);
				}
			}
			if (Focused && ShowFocusCues)
			{
				using (Pen pen2 = new Pen(UiStyle.Fore, 1.5f))
				{
					graphics.DrawEllipse(pen2, 0.5f, 0.5f, (float)base.Width - 1.5f, (float)base.Height - 1.5f);
				}
			}
		}
	}
}
