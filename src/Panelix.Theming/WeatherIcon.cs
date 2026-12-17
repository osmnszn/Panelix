using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Panelix.Theming
{
	public static class WeatherIcon
	{
		private static readonly Color CloudFront = Color.FromArgb(235, 235, 240);

		private static readonly Color CloudBack = Color.FromArgb(142, 142, 147);

		private static readonly Color CloudDark = Color.FromArgb(99, 99, 102);

		private static readonly Color Rain = Color.FromArgb(100, 210, 255);

		private static readonly Color Moon = Color.FromArgb(229, 229, 234);

		public static void Draw(Graphics g, RectangleF box, int code, bool day, Color sun)
		{
			float num = Math.Min(box.Width, box.Height);
			GraphicsState gstate = g.Save();
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.TranslateTransform(box.X + (box.Width - num) / 2f, box.Y + (box.Height - num) / 2f);
			g.ScaleTransform(num / 100f, num / 100f);
			try
			{
				DrawUnit(g, code, day, sun);
			}
			finally
			{
				g.Restore(gstate);
			}
		}

		private static void DrawUnit(Graphics g, int c, bool day, Color sun)
		{
			switch (c)
			{
			case 0:
				if (day)
				{
					Sun(g, 50f, 50f, 22f, sun, rays: true);
				}
				else
				{
					MoonShape(g, 50f, 50f, 28f);
				}
				return;
			case 1:
			case 2:
				if (day)
				{
					Sun(g, 64f, 36f, 17f, sun, rays: true);
				}
				else
				{
					MoonShape(g, 64f, 36f, 20f);
				}
				Cloud(g, 6f, 40f, 0.78f, CloudFront);
				return;
			case 3:
				Cloud(g, 26f, 18f, 0.62f, CloudBack);
				Cloud(g, 6f, 34f, 0.82f, CloudFront);
				return;
			case 45:
			case 48:
			{
				Cloud(g, 14f, 12f, 0.66f, CloudBack);
				using (Pen pen = Line(CloudFront, 6f))
				{
					g.DrawLine(pen, 16, 66, 84, 66);
					g.DrawLine(pen, 24, 80, 76, 80);
					g.DrawLine(pen, 16, 92, 70, 92);
					return;
				}
			}
			}
			bool flag = c >= 95;
			Cloud(g, 6f, 14f, 0.82f, (!flag) ? CloudFront : CloudDark);
			if (flag)
			{
				using (SolidBrush brush = new SolidBrush(sun))
				{
					g.FillPolygon(brush, new PointF[7]
					{
						new PointF(52f, 58f),
						new PointF(38f, 80f),
						new PointF(50f, 80f),
						new PointF(42f, 98f),
						new PointF(66f, 72f),
						new PointF(54f, 72f),
						new PointF(62f, 58f)
					});
					return;
				}
			}
			if ((c >= 71 && c <= 77) || c == 85 || c == 86)
			{
				using (SolidBrush brush2 = new SolidBrush(CloudFront))
				{
					PointF[] array = new PointF[5]
					{
						new PointF(30f, 72f),
						new PointF(50f, 80f),
						new PointF(70f, 72f),
						new PointF(40f, 92f),
						new PointF(60f, 92f)
					};
					for (int i = 0; i < array.Length; i++)
					{
						PointF pointF = array[i];
						g.FillEllipse(brush2, pointF.X - 5f, pointF.Y - 5f, 10f, 10f);
					}
					return;
				}
			}
			bool flag2 = c >= 51 && c <= 57;
			using (Pen pen2 = Line(Rain, (!flag2) ? 6 : 5))
			{
				if (flag2)
				{
					g.DrawLine(pen2, 32, 70, 30, 76);
					g.DrawLine(pen2, 52, 70, 50, 76);
					g.DrawLine(pen2, 72, 70, 70, 76);
					g.DrawLine(pen2, 42, 86, 40, 92);
					g.DrawLine(pen2, 62, 86, 60, 92);
				}
				else
				{
					g.DrawLine(pen2, 34, 68, 26, 90);
					g.DrawLine(pen2, 54, 68, 46, 90);
					g.DrawLine(pen2, 74, 68, 66, 90);
				}
			}
		}

		private static Pen Line(Color c, float w)
		{
			Pen pen = new Pen(c, w);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			return pen;
		}

		private static void Sun(Graphics g, float cx, float cy, float r, Color c, bool rays)
		{
			using (SolidBrush brush = new SolidBrush(c))
			{
				g.FillEllipse(brush, cx - r, cy - r, r * 2f, r * 2f);
			}
			if (!rays)
			{
				return;
			}
			using (Pen pen = Line(c, Math.Max(3f, r * 0.26f)))
			{
				for (int i = 0; i < 8; i++)
				{
					double num = (double)i * Math.PI / 4.0;
					float num2 = r * 1.38f;
					float num3 = r * 1.78f;
					g.DrawLine(pen, cx + (float)Math.Cos(num) * num2, cy + (float)Math.Sin(num) * num2, cx + (float)Math.Cos(num) * num3, cy + (float)Math.Sin(num) * num3);
				}
			}
		}

		private static void MoonShape(Graphics g, float cx, float cy, float r)
		{
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				using (GraphicsPath graphicsPath2 = new GraphicsPath())
				{
					graphicsPath.AddEllipse(cx - r, cy - r, r * 2f, r * 2f);
					graphicsPath2.AddEllipse(cx - r * 0.35f, cy - r * 1.25f, r * 2f, r * 2f);
					using (Region region = new Region(graphicsPath))
					{
						region.Exclude(graphicsPath2);
						using (SolidBrush brush = new SolidBrush(Moon))
						{
							g.FillRegion(brush, region);
						}
					}
				}
			}
		}

		private static void Cloud(Graphics g, float x, float y, float k, Color c)
		{
			using (SolidBrush brush = new SolidBrush(c))
			{
				g.FillEllipse(brush, x + 8f * k, y + 22f * k, 36f * k, 36f * k);
				g.FillEllipse(brush, x + 30f * k, y + 2f * k, 46f * k, 46f * k);
				g.FillEllipse(brush, x + 62f * k, y + 20f * k, 38f * k, 38f * k);
				g.FillRectangle(brush, x + 26f * k, y + 36f * k, 56f * k, 22f * k);
			}
		}
	}
}
