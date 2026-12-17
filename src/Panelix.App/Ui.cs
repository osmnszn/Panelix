using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Panelix.App
{
	public static class Ui
	{
		private class LogicalX
		{
			public int X;
		}

		private static readonly ConditionalWeakTable<Control, LogicalX> _logicalX = new ConditionalWeakTable<Control, LogicalX>();

		private static readonly ConditionalWeakTable<Control, object> _hooked = new ConditionalWeakTable<Control, object>();

		public static bool Rtl => Lang.Rtl;

		public static GraphicsPath Round(RectangleF r, float rad)
		{
			GraphicsPath graphicsPath = new GraphicsPath();
			rad = Math.Max(0f, Math.Min(rad, Math.Min(r.Width, r.Height) / 2f));
			if (rad < 0.5f)
			{
				graphicsPath.AddRectangle(r);
				return graphicsPath;
			}
			float num = rad * 2f;
			graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
			graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}

		public static void Fill(Graphics g, Color c, RectangleF r, float rad)
		{
			using (GraphicsPath path = Round(r, rad))
			{
				using (SolidBrush brush = new SolidBrush(c))
				{
					g.FillPath(brush, path);
				}
			}
		}

		public static void Stroke(Graphics g, Color c, RectangleF r, float rad, float w)
		{
			using (GraphicsPath path = Round(new RectangleF(r.X + w / 2f, r.Y + w / 2f, r.Width - w, r.Height - w), rad))
			{
				using (Pen pen = new Pen(c, w))
				{
					g.DrawPath(pen, path);
				}
			}
		}

		public static void Smooth(Graphics g)
		{
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
		}

		public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, bool center = false, bool vcenter = true, bool wrap = false, bool alignEnd = false)
		{
			TextFormatFlags textFormatFlags = TextFormatFlags.NoPrefix | (vcenter ? TextFormatFlags.VerticalCenter : TextFormatFlags.Default);
			textFormatFlags |= ((!wrap) ? (TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine) : TextFormatFlags.WordBreak);
			if (center)
			{
				textFormatFlags |= TextFormatFlags.HorizontalCenter;
			}
			else if (Rtl ^ alignEnd)
			{
				textFormatFlags |= TextFormatFlags.Right;
			}
			if (Rtl)
			{
				textFormatFlags |= TextFormatFlags.RightToLeft;
			}
			TextRenderer.DrawText(g, s ?? string.Empty, f, r, c, textFormatFlags);
		}

		public static Size Measure(string s, Font f)
		{
			return TextRenderer.MeasureText(s ?? string.Empty, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
		}

		public static T Put<T>(Control parent, T c, int x, int y, int w, int h) where T : Control
		{
			if (!Rtl)
			{
				c.SetBounds(x, y, w, h);
				if (c.Parent != parent)
				{
					parent.Controls.Add(c);
				}
				return c;
			}
			_logicalX.Remove(c);
			_logicalX.Add(c, new LogicalX
			{
				X = x
			});
			c.SetBounds(ParentWidth(parent) - x - w, y, w, h);
			if (c.Parent != parent)
			{
				parent.Controls.Add(c);
			}
			HookMirror(parent);
			HookMirror(c);
			return c;
		}

		private static int ParentWidth(Control parent)
		{
			int result = ((!(parent is Form)) ? parent.Width : ((Form)parent).ClientSize.Width);
			if (parent is ScrollableControl && ((ScrollableControl)parent).AutoScroll && parent.Tag as string== "scroll")
			{
				result = ((ScrollableControl)parent).DisplayRectangle.Width;
			}
			return result;
		}

		private static void Remirror(Control c)
		{
			if (c.Parent != null && _logicalX.TryGetValue(c, out var value))
			{
				int num = ParentWidth(c.Parent) - value.X - c.Width;
				if (c.Left != num)
				{
					c.Left = num;
				}
			}
		}

		private static void HookMirror(Control c)
		{
			if (_hooked.TryGetValue(c, out var _))
			{
				return;
			}
			_hooked.Add(c, c);
			c.SizeChanged += delegate
			{
				Remirror(c);
				foreach (Control control in c.Controls)
				{
					Remirror(control);
				}
			};
		}

		public static Label Lbl(string text, Font f, string tag = null, ContentAlignment? align = null)
		{
			Label label = new Label();
			label.Text = text;
			label.Font = f;
			label.Tag = tag;
			label.AutoSize = false;
			label.UseMnemonic = false;
			label.AutoEllipsis = true;
			Label label2 = label;
			label2.TextAlign = (align.HasValue ? align.Value : ((!Rtl) ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight));
			label2.RightToLeft = (Rtl ? RightToLeft.Yes : RightToLeft.No);
			return label2;
		}

		public static Bitmap Cover(Image src, int w, int h)
		{
			Bitmap bitmap = new Bitmap(w, h);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				Smooth(graphics);
				graphics.Clear(Color.FromArgb(14, 19, 27));
				if (src != null)
				{
					float num = Math.Max((float)w / (float)src.Width, (float)h / (float)src.Height);
					float num2 = (float)src.Width * num;
					float num3 = (float)src.Height * num;
					graphics.DrawImage(src, ((float)w - num2) / 2f, ((float)h - num3) / 2f, num2, num3);
					return bitmap;
				}
				return bitmap;
			}
		}

		public static Bitmap Contain(Image src, int w, int h, Color bg)
		{
			Bitmap bitmap = new Bitmap(w, h);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				Smooth(graphics);
				graphics.Clear(bg);
				if (src != null)
				{
					float num = Math.Min((float)w / (float)src.Width, (float)h / (float)src.Height);
					float num2 = (float)src.Width * num;
					float num3 = (float)src.Height * num;
					graphics.DrawImage(src, ((float)w - num2) / 2f, ((float)h - num3) / 2f, num2, num3);
					return bitmap;
				}
				return bitmap;
			}
		}
	}
}
