using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Panelix.Theming;

namespace Panelix.App
{
	public sealed class SwatchRow : Control, IThemed
	{
		private static readonly string[] Presets = new string[10] { "#FFFFFF", "#FFD600", "#FF9230", "#FF453A", "#30D158", "#3CD3FE", "#6D7CFF", "#BF5AF2", "#8E8E93", "#1C1C1E" };

		public bool AllowEmpty;

		public string Value;

		private int _hover = -1;

		private int Count => (AllowEmpty ? 1 : 0) + Presets.Length + 1;

		private float Cell => Math.Min(base.Height, (float)base.Width / (float)Count);

		public event Action ValueChanged;

		public SwatchRow()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
		}

		public void Restyle()
		{
			Invalidate();
		}

		private RectangleF Rect(int i)
		{
			float cell = Cell;
			float num = ((!Lang.Rtl) ? ((float)i * cell) : ((float)base.Width - (float)(i + 1) * cell));
			return new RectangleF(num + 2f, ((float)base.Height - cell) / 2f + 2f, cell - 4f, cell - 4f);
		}

		private string ItemAt(int i, out bool custom, out bool empty)
		{
			custom = (empty = false);
			if (AllowEmpty)
			{
				if (i == 0)
				{
					empty = true;
					return null;
				}
				i--;
			}
			if (i < Presets.Length)
			{
				return Presets[i];
			}
			custom = true;
			return null;
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			int num = -1;
			for (int i = 0; i < Count; i++)
			{
				if (Rect(i).Contains(e.Location))
				{
					num = i;
				}
			}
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
			for (int i = 0; i < Count; i++)
			{
				if (!Rect(i).Contains(e.Location))
				{
					continue;
				}
				bool custom;
				bool empty;
				string text = ItemAt(i, out custom, out empty);
				if (custom)
				{
					Color baseColor = Renderer.ParseColor(Value, Color.White);
					ColorDialog colorDialog = new ColorDialog();
					colorDialog.FullOpen = true;
					colorDialog.Color = Color.FromArgb(255, baseColor);
					using (ColorDialog colorDialog2 = colorDialog)
					{
						if (colorDialog2.ShowDialog(FindForm()) != DialogResult.OK)
						{
							break;
						}
						text = Renderer.ToHex(Color.FromArgb((baseColor.A != 0) ? baseColor.A : byte.MaxValue, colorDialog2.Color));
					}
				}
				Value = ((!empty) ? text : null);
				Invalidate();
				this.ValueChanged?.Invoke();
				break;
			}
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Color baseColor = Renderer.ParseColor(Value, Color.Empty);
			bool flag = false;
			for (int i = 0; i < Count; i++)
			{
				RectangleF rect = Rect(i);
				bool custom;
				bool empty;
				string s = ItemAt(i, out custom, out empty);
				bool flag2 = (empty ? string.IsNullOrEmpty(Value) : (!custom && !baseColor.IsEmpty && Renderer.ParseColor(s, Color.Empty).ToArgb() == Color.FromArgb(255, baseColor).ToArgb()));
				if (flag2)
				{
					flag = true;
				}
				if (custom && !flag && !baseColor.IsEmpty)
				{
					flag2 = true;
				}
				RectangleF rectangleF = RectangleF.Inflate(rect, -3f, -3f);
				if (empty)
				{
					Ui.Fill(graphics, UiStyle.Raised, rectangleF, rectangleF.Height / 2f);
					using (Pen pen = new Pen(UiStyle.Sub, 1.6f))
					{
						graphics.DrawLine(pen, rectangleF.Left + 4f, rectangleF.Bottom - 4f, rectangleF.Right - 4f, rectangleF.Top + 4f);
					}
				}
				else if (custom)
				{
					using (GraphicsPath graphicsPath = new GraphicsPath())
					{
						graphicsPath.AddEllipse(rectangleF);
						PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
						pathGradientBrush.CenterColor = Color.White;
						pathGradientBrush.SurroundColors = new Color[3]
						{
							Color.FromArgb(255, 60, 60),
							Color.FromArgb(60, 200, 255),
							Color.FromArgb(120, 255, 90)
						};
						using (PathGradientBrush brush = pathGradientBrush)
						{
							graphics.FillEllipse(brush, rectangleF);
						}
					}
					if (!baseColor.IsEmpty && flag2)
					{
						using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(255, baseColor)))
						{
							graphics.FillEllipse(brush2, RectangleF.Inflate(rectangleF, -5f, -5f));
						}
					}
				}
				else
				{
					using (SolidBrush brush3 = new SolidBrush(Renderer.ParseColor(s, Color.White)))
					{
						graphics.FillEllipse(brush3, rectangleF);
					}
					using (Pen pen2 = new Pen(Color.FromArgb(50, 128, 128, 128)))
					{
						graphics.DrawEllipse(pen2, rectangleF);
					}
				}
				if (flag2)
				{
					using (Pen pen3 = new Pen(UiStyle.AccentLine, 2f))
					{
						graphics.DrawEllipse(pen3, rect);
					}
				}
				else if (i == _hover)
				{
					using (Pen pen4 = new Pen(UiStyle.Sub, 1.2f))
					{
						graphics.DrawEllipse(pen4, rect);
					}
				}
			}
		}
	}
}
