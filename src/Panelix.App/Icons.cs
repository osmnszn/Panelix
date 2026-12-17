using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Panelix.App
{
	public static class Icons
	{
		public static void Draw(Graphics g, string kind, RectangleF r, Color c, float w = 1.8f)
		{
			float s = r.Width / 24f;
			Pen pen = new Pen(c, w);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				Func<float, float, PointF> func = (float x, float y) => new PointF(r.X + x * s, r.Y + y * s);
				Func<float, float, float, float, RectangleF> func2 = (float x, float y, float ww, float hh) => new RectangleF(r.X + x * s, r.Y + y * s, ww * s, hh * s);
				switch (kind)
				{
				case "screen":
				{
					using (GraphicsPath path2 = Ui.Round(func2(3f, 5f, 18f, 12f), 2f * s))
					{
						g.DrawPath(pen2, path2);
					}
					g.DrawLine(pen2, func(8f, 21f), func(16f, 21f));
					g.DrawLine(pen2, func(12f, 17f), func(12f, 21f));
					break;
				}
				case "themes":
				{
					RectangleF[] array3 = new RectangleF[4]
					{
						func2(3f, 3f, 7f, 7f),
						func2(14f, 3f, 7f, 7f),
						func2(3f, 14f, 7f, 7f),
						func2(14f, 14f, 7f, 7f)
					};
					foreach (RectangleF r2 in array3)
					{
						using (GraphicsPath path4 = Ui.Round(r2, 1.5f * s))
						{
							g.DrawPath(pen2, path4);
						}
					}
					break;
				}
				case "video":
				{
					using (GraphicsPath path = Ui.Round(func2(3f, 5f, 13f, 14f), 2f * s))
					{
						g.DrawPath(pen2, path);
					}
					g.DrawPolygon(pen2, new PointF[4]
					{
						func(16f, 10f),
						func(21f, 7f),
						func(21f, 17f),
						func(16f, 14f)
					});
					break;
				}
				case "storage":
				{
					using (GraphicsPath path3 = Ui.Round(func2(4f, 7f, 16f, 10f), 1.5f * s))
					{
						g.DrawPath(pen2, path3);
					}
					g.DrawLine(pen2, func(8f, 12f), func(8.2f, 12f));
					g.DrawLine(pen2, func(12f, 12f), func(12.2f, 12f));
					break;
				}
				case "sensors":
				{
					g.DrawArc(pen2, func2(3f, 4f, 18f, 18f), 150f, 240f);
					g.DrawLine(pen2, func(12f, 13f), func(16.5f, 8.5f));
					using (SolidBrush brush = new SolidBrush(c))
					{
						g.FillEllipse(brush, func2(10.6f, 11.6f, 2.8f, 2.8f));
						break;
					}
				}
				case "settings":
				{
					List<PointF> list = new List<PointF>();
					for (int i = 0; i < 8; i++)
					{
						double num = (double)i * Math.PI / 4.0;
						double[][] array = new double[5][]
						{
							new double[2] { -0.36, 7.5999999046325684 },
							new double[2] { -0.2, 10.199999809265137 },
							new double[2] { 0.2, 10.199999809265137 },
							new double[2] { 0.36, 7.5999999046325684 },
							new double[2] { 0.5926, 7.5999999046325684 }
						};
						foreach (double[] array2 in array)
						{
							double num2 = num + array2[0];
							list.Add(func(12f + (float)(array2[1] * Math.Cos(num2)), 12f + (float)(array2[1] * Math.Sin(num2))));
						}
					}
					g.DrawPolygon(pen2, list.ToArray());
					g.DrawEllipse(pen2, func2(8.7f, 8.7f, 6.6f, 6.6f));
					break;
				}
				case "upload":
					g.DrawLine(pen2, func(12f, 15f), func(12f, 3f));
					g.DrawLines(pen2, new PointF[3]
					{
						func(7f, 8f),
						func(12f, 3f),
						func(17f, 8f)
					});
					g.DrawLines(pen2, new PointF[6]
					{
						func(4f, 15f),
						func(4f, 19f),
						func(6f, 21f),
						func(18f, 21f),
						func(20f, 19f),
						func(20f, 15f)
					});
					break;
				case "chevron":
					g.DrawLines(pen2, new PointF[3]
					{
						func(6f, 9f),
						func(12f, 15f),
						func(18f, 9f)
					});
					break;
				case "search":
					g.DrawEllipse(pen2, func2(4f, 4f, 12f, 12f));
					g.DrawLine(pen2, func(14.5f, 14.5f), func(20f, 20f));
					break;
				case "sort":
					g.DrawLine(pen2, func(3f, 6f), func(13f, 6f));
					g.DrawLine(pen2, func(3f, 12f), func(10f, 12f));
					g.DrawLine(pen2, func(3f, 18f), func(7f, 18f));
					g.DrawLine(pen2, func(18f, 4f), func(18f, 20f));
					g.DrawLines(pen2, new PointF[3]
					{
						func(14.5f, 16.5f),
						func(18f, 20f),
						func(21.5f, 16.5f)
					});
					break;
				}
			}
		}
	}
}
