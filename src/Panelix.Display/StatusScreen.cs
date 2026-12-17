using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Panelix.App;

namespace Panelix.Display
{
	public static class StatusScreen
	{
		public const int LoopW = 208;

		public const int LoopH = 120;

		public const int LoopFrames = 16;

		public const int LoopStepMs = 150;

		public static Bitmap RenderLogo(bool portrait)
		{
			int num = ((!portrait) ? 800 : 480);
			int num2 = ((!portrait) ? 480 : 800);
			Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				Ui.Smooth(graphics);
				graphics.Clear(Color.Black);
				int num3 = 132;
				int num4 = 22;
				int num5 = 56;
				int num6 = (num2 - num3 - num4 - num5) / 2;
				try
				{
					using (Stream stream = typeof(StatusScreen).Assembly.GetManifestResourceStream("Panelix.icon.ico"))
					{
						using (Icon icon = new Icon(stream, 256, 256))
						{
							using (Bitmap image = icon.ToBitmap())
							{
								graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
								graphics.DrawImage(image, new Rectangle((num - num3) / 2, num6, num3, num3));
							}
						}
					}
				}
				catch (Exception __e1)
				{
					Log.Debug("StatusScreen:48", __e1);
				}
				Ui.Text(graphics, "Panelix", UiStyle.D(40f), Color.FromArgb(235, 235, 240), new Rectangle(0, num6 + num3 + num4, num, num5), center: true);
				return bitmap;
			}
		}

		public static Bitmap RenderTest(bool portrait, int secondsLeft)
		{
			int num = ((!portrait) ? 800 : 480);
			int num2 = ((!portrait) ? 480 : 800);
			Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.Clear(Color.Black);
				int num3 = num2 * 45 / 100;
				int num4 = num2 * 20 / 100;
				int num5 = num2 - num3 - num4;
				for (int i = 0; i < 16; i++)
				{
					int num6 = i * 255 / 15;
					int num7 = i * num / 16;
					int num8 = (i + 1) * num / 16;
					using (SolidBrush brush = new SolidBrush(Color.FromArgb(num6, num6, num6)))
					{
						graphics.FillRectangle(brush, num7, 0, num8 - num7, num3);
					}
					Color c = ((num6 <= 128) ? Color.FromArgb(200, 200, 200) : Color.Black);
					Ui.Text(graphics, (num6 * 100 / 255).ToString(), UiStyle.F((!portrait) ? 11 : 9), c, new Rectangle(num7, num3 - 26, num8 - num7, 20), center: true);
				}
				using (LinearGradientBrush brush2 = new LinearGradientBrush(new Rectangle(0, num3, num, num4), Color.Black, Color.White, 0f))
				{
					graphics.FillRectangle(brush2, 0, num3, num, num4);
				}
				Color[] array = new Color[8]
				{
					Color.Red,
					Color.Lime,
					Color.Blue,
					Color.Cyan,
					Color.Magenta,
					Color.Yellow,
					Color.White,
					Color.Black
				};
				for (int j = 0; j < array.Length; j++)
				{
					int num9 = j * num / array.Length;
					int num10 = (j + 1) * num / array.Length;
					using (SolidBrush brush3 = new SolidBrush(array[j]))
					{
						graphics.FillRectangle(brush3, num9, num3 + num4, num10 - num9, num5);
					}
				}
				string s = Lang.F("Ekran testi · {0} sn", secondsLeft);
				Font f = UiStyle.F(14f, 2);
				Size size = Ui.Measure(s, f);
				Rectangle rectangle = new Rectangle((num - size.Width) / 2 - 14, num3 + num4 + num5 / 2 - 16, size.Width + 28, 32);
				using (SolidBrush brush4 = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
				{
					graphics.FillRectangle(brush4, rectangle);
				}
				Ui.Text(graphics, s, f, Color.White, rectangle, center: true);
				return bitmap;
			}
		}

		public static Bitmap Render(bool portrait, StatusKind kind, string tag, string title, string sub, double progress, string progressLabel, string note, Image thumb)
		{
			int num = ((!portrait) ? 800 : 480);
			int num2 = ((!portrait) ? 480 : 800);
			Color back = UiStyle.Back;
			Color surface = UiStyle.Surface;
			Color fore = UiStyle.Fore;
			Color sub2 = UiStyle.Sub;
			Color raised = UiStyle.Raised;
			Color accent = UiStyle.Accent;
			Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				Ui.Smooth(graphics);
				graphics.Clear(back);
				Color color;
				switch (kind)
				{
				case StatusKind.Done:
					color = UiStyle.Ok;
					break;
				case StatusKind.Error:
					color = UiStyle.Bad;
					break;
				default:
					color = accent;
					break;
				}
				Color color2 = color;
				int num3 = 40;
				int num4 = 34;
				Ui.Text(graphics, "Panelix", UiStyle.D(19f), sub2, new Rectangle(num3, num4, num - 2 * num3, 28));
				bool flag = progress >= 0.0 || !string.IsNullOrEmpty(note);
				int num5 = ((progress >= 0.0) ? 92 : ((!string.IsNullOrEmpty(note)) ? ((!portrait) ? 92 : 132) : 0));
				int num6 = num2 - num4 - num5;
				int num7 = num4 + 44;
				int num8 = ((!flag) ? (num2 - num4) : (num6 - 16));
				int num9 = num3;
				int num10 = num - 2 * num3;
				int num12;
				if (portrait)
				{
					int num11 = num7 + 10;
					if (thumb != null)
					{
						Rectangle r = new Rectangle(num3, num11, num - 2 * num3, (num - 2 * num3) * 3 / 5);
						DrawThumb(graphics, thumb, r);
						num11 = r.Bottom + 26;
					}
					num12 = num11;
				}
				else
				{
					if (thumb != null)
					{
						Rectangle r2 = new Rectangle((!Ui.Rtl) ? (num - num3 - 270) : num3, num7 + (num8 - num7 - 162) / 2, 270, 162);
						DrawThumb(graphics, thumb, r2);
						num10 = num - 2 * num3 - 270 - 32;
						if (Ui.Rtl)
						{
							num9 = num3 + 270 + 32;
						}
					}
					num12 = num7 + (num8 - num7 - 160) / 2;
				}
				Font f = UiStyle.F(17f, 2);
				string s = tag ?? string.Empty;
				int num13 = Ui.Measure(s, f).Width + 40;
				RectangleF r3 = new RectangleF((!Ui.Rtl) ? num9 : (num9 + num10 - num13), num12, num13, 32f);
				Ui.Fill(graphics, surface, r3, 16f);
				using (SolidBrush brush = new SolidBrush(color2))
				{
					graphics.FillEllipse(brush, (!Ui.Rtl) ? (r3.X + 12f) : (r3.Right - 22f), r3.Y + 11f, 10f, 10f);
				}
				Ui.Text(graphics, s, f, fore, new Rectangle((int)r3.X + ((!Ui.Rtl) ? 28 : 10), (int)r3.Y, num13 - 38, 32));
				int num14 = ((!portrait) ? 50 : 44);
				int num15 = ((!portrait) ? 34 : 30);
				Font f2 = UiStyle.D(num14);
				while (num14 > num15 && Ui.Measure(title ?? string.Empty, f2).Width > num10)
				{
					num14 -= 4;
					f2 = UiStyle.D(num14);
				}
				bool flag2 = Ui.Measure(title ?? string.Empty, f2).Width > num10;
				int num16 = (int)((double)num14 * ((!flag2) ? 1.2 : 2.2));
				Ui.Text(graphics, title ?? string.Empty, f2, fore, new Rectangle(num9, num12 + 44, num10, num16), center: false, vcenter: false, flag2);
				Ui.Text(graphics, sub ?? string.Empty, UiStyle.F(24f), sub2, new Rectangle(num9, num12 + 44 + num16 + 4, num10, 34));
				if (flag)
				{
					RectangleF r4 = new RectangleF(num3, num6, num - 2 * num3, num5);
					Ui.Fill(graphics, surface, r4, 16f);
					if (progress >= 0.0)
					{
						double num17 = Math.Max(0.0, Math.Min(1.0, progress));
						Ui.Text(graphics, progressLabel ?? string.Empty, UiStyle.F((!portrait) ? 19 : 17), sub2, new Rectangle((int)r4.X + 18, (int)r4.Y + 10, (int)r4.Width - 140, 40));
						Ui.Text(graphics, "%" + Math.Round(num17 * 100.0), UiStyle.D(32f), fore, new Rectangle((int)r4.X + 18, (int)r4.Y + 6, (int)r4.Width - 36, 46), center: false, vcenter: true, wrap: false, alignEnd: true);
						RectangleF r5 = new RectangleF(r4.X + 18f, r4.Bottom - 30f, r4.Width - 36f, 12f);
						Ui.Fill(graphics, raised, r5, 6f);
						float num18 = (float)((double)r5.Width * num17);
						if (num18 > 1f)
						{
							Ui.Fill(graphics, accent, new RectangleF((!Ui.Rtl) ? r5.X : (r5.Right - num18), r5.Y, num18, r5.Height), 6f);
							return bitmap;
						}
						return bitmap;
					}
					Ui.Text(graphics, note, UiStyle.F((!portrait) ? 20 : 19), fore, new Rectangle((int)r4.X + 18, (int)r4.Y + 14, (int)r4.Width - 36, num5 - 28), center: false, vcenter: true, wrap: true);
					return bitmap;
				}
				return bitmap;
			}
		}

		private static void DrawThumb(Graphics g, Image img, Rectangle r)
		{
			using (GraphicsPath clip = Ui.Round(r, 14f))
			{
				GraphicsState gstate = g.Save();
				g.SetClip(clip);
				using (SolidBrush brush = new SolidBrush(UiStyle.Raised))
				{
					g.FillRectangle(brush, r);
				}
				float num = Math.Max((float)r.Width / (float)img.Width, (float)r.Height / (float)img.Height);
				float num2 = (float)img.Width * num;
				float num3 = (float)img.Height * num;
				g.DrawImage(img, (float)r.X + ((float)r.Width - num2) / 2f, (float)r.Y + ((float)r.Height - num3) / 2f, num2, num3);
				g.Restore(gstate);
			}
		}

		public static string ThemePreviewPath(string themeName)
		{
			if (string.IsNullOrEmpty(themeName))
			{
				return null;
			}
			return AppPaths.PreviewIn(ThemeStore.AssetDir(themeName));
		}

		public static string VideoThumbCachePath(string path)
		{
			try
			{
				FileInfo fileInfo = new FileInfo(path);
				string text = (path + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks).GetHashCode().ToString("x8");
				return Path.Combine(AppPaths.Thumbnails, text + ".jpg");
			}
			catch
			{
				return null;
			}
		}

		public static Bitmap VideoThumb(string path)
		{
			try
			{
				string text = VideoThumbCachePath(path);
				if (text != null && File.Exists(text))
				{
					return LoadCopy(text);
				}
				using (IVideoSource videoSource = VideoSources.OpenOnce(path, 320, 192))
				{
					Bitmap bitmap = null;
					for (int i = 0; i < 12; i++)
					{
						if (bitmap != null)
						{
							break;
						}
						bitmap = videoSource.NextFrame(out var _);
					}
					if (bitmap == null)
					{
						return null;
					}
					Bitmap bitmap2;
					using (bitmap)
					{
						bitmap2 = Ui.Cover(bitmap, 320, 192);
					}
					if (text != null)
					{
						Directory.CreateDirectory(Path.GetDirectoryName(text));
						bitmap2.Save(text, ImageFormat.Jpeg);
					}
					return bitmap2;
				}
			}
			catch (Exception ex)
			{
				Log.Write("Video kucuk resmi olusturulamadi: " + ex.Message);
				return null;
			}
		}

		public static List<Bitmap> VideoLoop(string path)
		{
			string text = null;
			try
			{
				string text2 = VideoThumbCachePath(path);
				if (text2 != null)
				{
					text = Path.ChangeExtension(text2, ".loop.jpg");
				}
				if (text != null && File.Exists(text))
				{
					using (Bitmap bitmap = LoadCopy(text))
					{
						if (bitmap != null && bitmap.Height == 120 && bitmap.Width % 208 == 0)
						{
							return Split(bitmap);
						}
					}
				}
				List<Bitmap> list = new List<Bitmap>();
				using (IVideoSource videoSource = VideoSources.OpenOnce(path, 208, 120))
				{
					int num = 0;
					int num2 = 0;
					int num3 = 0;
					while (list.Count < 16 && num3++ < 2000)
					{
						int durationMs;
						Bitmap bitmap2 = videoSource.NextFrame(out durationMs);
						if (bitmap2 == null)
						{
							if (list.Count > 0)
							{
								break;
							}
							continue;
						}
						using (bitmap2)
						{
							if (num >= num2)
							{
								list.Add(Ui.Cover(bitmap2, 208, 120));
								num2 += 150;
							}
						}
						num += Math.Max(1, durationMs);
					}
				}
				if (list.Count == 0)
				{
					return null;
				}
				if (text != null)
				{
					Directory.CreateDirectory(Path.GetDirectoryName(text));
					using (Bitmap bitmap4 = new Bitmap(208 * list.Count, 120))
					{
						using (Graphics graphics = Graphics.FromImage(bitmap4))
						{
							for (int i = 0; i < list.Count; i++)
							{
								graphics.DrawImage(list[i], i * 208, 0, 208, 120);
							}
						}
						bitmap4.Save(text, ImageFormat.Jpeg);
					}
				}
				return list;
			}
			catch (Exception ex)
			{
				Log.Write("Video hareketli onizlemesi olusturulamadi: " + ex.Message);
				return null;
			}
		}

		private static List<Bitmap> Split(Bitmap strip)
		{
			List<Bitmap> list = new List<Bitmap>();
			for (int i = 0; i + 208 <= strip.Width; i += 208)
			{
				list.Add(strip.Clone(new Rectangle(i, 0, 208, 120), PixelFormat.Format24bppRgb));
			}
			return list;
		}

		public static Bitmap LoadCopy(string file)
		{
			try
			{
				if (string.IsNullOrEmpty(file) || !File.Exists(file))
				{
					return null;
				}
				using (MemoryStream stream = new MemoryStream(File.ReadAllBytes(file)))
				{
					using (Image original = Image.FromStream(stream))
					{
						return new Bitmap(original);
					}
				}
			}
			catch
			{
				return null;
			}
		}
	}
}
