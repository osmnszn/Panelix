using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Panelix.App;
using Panelix.Sensors;

namespace Panelix.Theming
{
	public sealed class Renderer : IDisposable
	{
		private sealed class AnimState
		{
			public double Angle;

			public double T0;

			public double TipVal = double.NaN;

			public DateTime TipAt = DateTime.MinValue;

			public string Text;

			public string Prev;

			public DateTime ChangedAt;

			public DateTime Last;

			public double Shown;

			public bool HasShown;

			public DateTime First = DateTime.MinValue;

			public DateTime LowAt = DateTime.MinValue;

			public DateTime RecordAt = DateTime.MinValue;

			public bool WasLow;

			public double Max = double.NaN;
		}

		private readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();

		private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>();

		private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

		private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

		private static string _fallbackFamily;

		private static readonly object FontLock = new object();

		private static PrivateFontCollection _private;

		private static Dictionary<string, FontFamily> _privateByName;

		private CultureInfo _culture = Tr;

		private readonly Dictionary<string, AnimState> _anim = new Dictionary<string, AnimState>();

		public bool Intro;

		private const double RollMs = 650.0;

		private const double EaseTau = 0.28;

		private string _coverKey;

		private Bitmap _coverBmp;

		private Bitmap _ambBmp;

		private string _ambKey;

		private readonly Dictionary<string, float[]> _peaks = new Dictionary<string, float[]>();

		private DateTime _peakAt = DateTime.UtcNow;

		public static Func<string> SpectrumStyleOf;

		private Color? _covTop;

		private Color? _covBot;

		private float[] _eqShown;

		internal static double EqRise = 0.045;

		internal static double EqFall = 0.2;

		internal static double EqStep = 3.0;

		private readonly Stopwatch _eqClock = Stopwatch.StartNew();

		private double _eqLast = -1.0;

		private static readonly Dictionary<string, bool> _opaque = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

		public static volatile string Accent = "#FFD600";

		private static double Secs => (double)(DateTime.UtcNow.Ticks % 864000000000L) / 10000000.0;

		public Bitmap Render(Theme t, Snapshot s)
		{
			return Render(t, s, null);
		}

		private static int _page = 1;
		private static int _pageCount;
		private static DateTime _pageAt = DateTime.UtcNow;
		private static string _pageTheme;
		private static int _pageStep;
		private static readonly object PageLock = new object();

		/// <summary>Klavye kisayolu: sonraki (+1) / onceki (-1) sayfa. Bir sonraki cizimde uygulanir.</summary>
		public static void StepPage(int d)
		{
			lock (PageLock)
			{
				_pageStep += d;
			}
		}

		/// <summary>Ekrandaki sayfali temanin sayfa sayisi (0 = sayfasiz).</summary>
		public static int PageCount => _pageCount;

		private static int SyncPage(Theme t)
		{
			int num = 0;
			foreach (Widget widget in t.Widgets)
			{
				if (widget != null && widget.Page > num)
				{
					num = widget.Page;
				}
			}
			lock (PageLock)
			{
				if (num == 0)
				{
					_pageStep = 0;
					return 0;
				}
				DateTime utcNow = DateTime.UtcNow;
				string text = t.Name + "|" + num;
				if (text != _pageTheme)
				{
					_pageTheme = text;
					_page = 1;
					_pageAt = utcNow;
				}
				_pageCount = num;
				if (_pageStep != 0)
				{
					_page = ((_page - 1 + _pageStep) % num + num) % num + 1;
					_pageStep = 0;
					_pageAt = utcNow;
				}
				else if (t.PageSeconds > 0 && (utcNow - _pageAt).TotalSeconds >= (double)t.PageSeconds)
				{
					_page = _page % num + 1;
					_pageAt = utcNow;
				}
				if (_page > num)
				{
					_page = 1;
				}
				return _page;
			}
		}

		public Bitmap Render(Theme t, Snapshot s, Bitmap videoFrame)
		{
			Bitmap bitmap = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppArgb);
			int page = SyncPage(t);
			_culture = ((!(t.Source == "ithal")) ? Tr : Inv);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.SmoothingMode = SmoothingMode.AntiAlias;
				graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
				graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
				graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
				graphics.Clear(ParseColor(t.Background, Color.Black));
				if (videoFrame != null)
				{
					DrawCover(graphics, videoFrame, t.Width, t.Height);
					if (!string.IsNullOrEmpty(t.BackgroundImage) && !IsMostlyOpaque(t.BackgroundImage))
					{
						Image image = LoadImage(t.BackgroundImage);
						if (image != null)
						{
							graphics.DrawImage(image, 0, 0, t.Width, t.Height);
						}
					}
				}
				else
				{
					Image image2 = LoadImage(t.BackgroundImage);
					if (image2 != null)
					{
						graphics.DrawImage(image2, 0, 0, t.Width, t.Height);
					}
				}
				foreach (Widget widget in t.Widgets)
				{
					if (widget != null && !widget.Hidden && ShowIfOk(widget, s) && (page == 0 || widget.Page <= 0 || widget.Page == page))
					{
						try
						{
							if (widget.Type == "pages")
							{
								DrawPageDots(graphics, widget, page, _pageCount);
								continue;
							}
							DrawAnimated(graphics, t, widget, s);
						}
						catch (Exception ex)
						{
							Log.Write("Oge cizilemedi (" + widget.Type + " " + widget.Key + "): " + ex.Message);
						}
					}
				}
				return bitmap;
			}
		}

		public static void DrawCover(Graphics g, Image img, int w, int h)
		{
			float num = Math.Max((float)w / (float)img.Width, (float)h / (float)img.Height);
			float num2 = (float)img.Width * num;
			float num3 = (float)img.Height * num;
			InterpolationMode interpolationMode = g.InterpolationMode;
			g.InterpolationMode = InterpolationMode.Bilinear;
			g.DrawImage(img, ((float)w - num2) / 2f, ((float)h - num3) / 2f, num2, num3);
			g.InterpolationMode = interpolationMode;
		}

		private static bool Has(Widget w, string a)
		{
			return w.Anim != null && w.Anim.IndexOf(a, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public static bool IsAnimated(Theme t)
		{
			if (t == null || t.Widgets == null)
			{
				return false;
			}
			foreach (Widget widget in t.Widgets)
			{
				if (widget != null && !widget.Hidden && !string.IsNullOrEmpty(widget.Anim))
				{
					return true;
				}
			}
			return false;
		}

		private AnimState St(Widget w)
		{
			string key = w.Type + "|" + w.Key + "|" + w.Text + "|" + w.X + "," + w.Y + "," + w.W + "," + w.H;
			if (!_anim.TryGetValue(key, out var value))
			{
				if (_anim.Count > 400)
				{
					_anim.Clear();
				}
				value = new AnimState();
				_anim[key] = value;
			}
			return value;
		}

		private static bool ShowIfOk(Widget w, Snapshot s)
		{
			if (string.IsNullOrEmpty(w.ShowIf))
			{
				return true;
			}
			bool flag = w.ShowIf[0] == '!';
			string key = ((!flag) ? w.ShowIf : w.ShowIf.Substring(1));
			Reading reading = s?.Get(key);
			bool flag2 = reading != null && (reading.Value.HasValue || !string.IsNullOrEmpty(reading.Text));
			return (!flag) ? flag2 : (!flag2);
		}

		private void DrawAnimated(Graphics g, Theme t, Widget w, Snapshot s)
		{
			if (string.IsNullOrEmpty(w.Anim))
			{
				Draw(g, t, w, s);
				return;
			}
			if ((Has(w, "ease") || Has(w, "intro")) && w.Key != null)
			{
				Reading reading = s.Get(w.Key);
				if (reading != null && reading.Value.HasValue && reading.Text == null)
				{
					AnimState animState = St(w);
					DateTime utcNow = DateTime.UtcNow;
					if (animState.First == DateTime.MinValue)
					{
						animState.First = utcNow;
					}
					double value = reading.Value.Value;
					if (!animState.HasShown || double.IsNaN(animState.Shown))
					{
						animState.Shown = ((!Has(w, "intro") || !Intro) ? value : w.Min);
						animState.HasShown = true;
						animState.Last = utcNow;
					}
					else
					{
						double num = Math.Min(1.0, Math.Max(0.0, (utcNow - animState.Last).TotalSeconds));
						double num2 = ((!Has(w, "intro") || !((utcNow - animState.First).TotalSeconds < 2.0)) ? 0.28 : 0.45);
						animState.Shown += (value - animState.Shown) * (1.0 - Math.Exp((0.0 - num) / num2));
						if (Math.Abs(value - animState.Shown) < Math.Max(0.001, Math.Abs(value) * 0.0001))
						{
							animState.Shown = value;
						}
					}
					animState.Last = utcNow;
					Reading reading2 = reading.Copy();
					reading2.Value = animState.Shown;
					Snapshot snapshot = new Snapshot();
					snapshot.History = s.History;
					Snapshot snapshot2 = snapshot;
					snapshot2.Readings[w.Key] = reading2;
					if (!string.IsNullOrEmpty(w.Key2))
					{
						Reading reading3 = s.Get(w.Key2);
						if (reading3 != null)
						{
							snapshot2.Readings[w.Key2] = reading3;
						}
					}
					s = snapshot2;
				}
			}
			if (Has(w, "float"))
			{
				GraphicsState gstate = g.Save();
				g.TranslateTransform(0f, (float)(3.0 * Math.Sin(Secs * 2.0 * Math.PI / 4.0)));
				try
				{
					Draw(g, t, w, s);
					return;
				}
				finally
				{
					g.Restore(gstate);
				}
			}
			Draw(g, t, w, s);
		}

		private static Color AnimColor(Widget w, Color c)
		{
			if (!Has(w, "breathe"))
			{
				return c;
			}
			double num = 0.35 + 0.65 * (Math.Sin(Secs * Math.PI) + 1.0) / 2.0;
			return Color.FromArgb((int)((double)(int)c.A * num), c.R, c.G, c.B);
		}

		private bool DrawRoll(Graphics g, Theme t, Widget w, string txt, Color c)
		{
			AnimState animState = St(w);
			DateTime utcNow = DateTime.UtcNow;
			if (animState.Text == null)
			{
				animState.Text = txt;
			}
			if (txt != animState.Text)
			{
				animState.Prev = animState.Text;
				animState.Text = txt;
				animState.ChangedAt = utcNow;
			}
			double totalMilliseconds = (utcNow - animState.ChangedAt).TotalMilliseconds;
			if (animState.Prev == null || totalMilliseconds >= 650.0)
			{
				return false;
			}
			double num = totalMilliseconds / 650.0;
			double num2 = 1.0 - Math.Pow(1.0 - num, 3.0);
			string prev = animState.Prev;
			int i;
			for (i = 0; i < prev.Length && i < txt.Length && prev[i] == txt[i]; i++)
			{
			}
			float num3 = 0f;
			if (!(w.Align != "center") || !(w.Align != "right") || w.W <= 0)
			{
				i = 0;
			}
			Font font = GetFont(w.Font ?? t.Font, w.Size, w.Bold);
			if (i > 0)
			{
				DrawString(g, t, w, txt.Substring(0, i), c);
				using (StringFormat stringFormat = new StringFormat(StringFormat.GenericTypographic))
				{
					stringFormat.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
					num3 = g.MeasureString(txt.Substring(0, i), font, PointF.Empty, stringFormat).Width;
				}
			}
			float val = font.GetHeight(g) * 1.15f;
			float num4 = Math.Max(w.H, val);
			float num5 = num4 * 0.6f;
			GraphicsState gstate = g.Save();
			g.SetClip(new RectangleF((float)w.X + num3, (w.H <= 0) ? ((float)w.Y - (num4 - (float)w.H) / 2f) : ((float)(w.Y - 2)), Math.Max(1f, (float)((w.W <= 0) ? 2000 : w.W) - num3), (w.H <= 0) ? num4 : ((float)(w.H + 4))));
			Widget widget = w.Copy();
			widget.X = (int)Math.Round((float)w.X + num3);
			widget.W = ((w.W <= 0) ? w.W : Math.Max(1, w.W - (int)num3));
			Widget widget2 = widget.Copy();
			widget2.Y = w.Y + (int)(num2 * (double)num5);
			DrawString(g, t, widget2, prev.Substring(i), Color.FromArgb((int)((double)(int)c.A * (1.0 - num2)), c.R, c.G, c.B));
			Widget widget3 = widget.Copy();
			widget3.Y = w.Y - (int)((1.0 - num2) * (double)num5);
			DrawString(g, t, widget3, txt.Substring(i), Color.FromArgb((int)((double)(int)c.A * num2), c.R, c.G, c.B));
			g.Restore(gstate);
			return true;
		}

		private GraphicsState ValueEffects(Graphics g, Widget w, double v)
		{
			AnimState animState = St(w);
			DateTime utcNow = DateTime.UtcNow;
			if (animState.First == DateTime.MinValue)
			{
				animState.First = utcNow;
			}
			bool flag = w.Low.HasValue && v < w.Low.Value;
			if (flag && !animState.WasLow && (utcNow - animState.First).TotalSeconds > 2.0)
			{
				animState.LowAt = utcNow;
			}
			animState.WasLow = flag;
			float num = (float)w.X + (float)w.W / 2f;
			float num2 = (float)w.Y + (float)w.H / 2f;
			if (Has(w, "record"))
			{
				if ((utcNow - animState.First).TotalSeconds < 3.0)
				{
					animState.Max = ((!double.IsNaN(animState.Max)) ? Math.Max(animState.Max, v) : v);
				}
				else if (!double.IsNaN(animState.Max) && v > animState.Max + 0.5)
				{
					animState.Max = v;
					animState.RecordAt = utcNow;
				}
				else if (double.IsNaN(animState.Max))
				{
					animState.Max = v;
				}
				double num3 = (utcNow - animState.RecordAt).TotalSeconds / 1.6;
				if (num3 >= 0.0 && num3 < 1.0)
				{
					float num4 = (float)((double)Math.Min(w.W, w.H) * 0.3 + num3 * (double)Math.Max(w.W, w.H) * 0.6);
					Color baseColor = ParseColor(w.Color, Color.Gold);
					using (Pen pen = new Pen(Color.FromArgb((int)(150.0 * (1.0 - num3)), baseColor), 3f))
					{
						g.DrawEllipse(pen, num - num4, num2 - num4, num4 * 2f, num4 * 2f);
					}
				}
			}
			double totalSeconds = (utcNow - animState.LowAt).TotalSeconds;
			if (Has(w, "flash") && totalSeconds >= 0.0 && totalSeconds < 0.8)
			{
				float num5 = (float)Math.Max(w.W, w.H) * 0.75f;
				using (GraphicsPath graphicsPath = new GraphicsPath())
				{
					graphicsPath.AddEllipse(num - num5, num2 - num5, num5 * 2f, num5 * 2f);
					PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
					pathGradientBrush.CenterColor = Color.FromArgb((int)(95.0 * (1.0 - totalSeconds / 0.8)), 255, 69, 58);
					pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, 255, 69, 58) };
					using (PathGradientBrush brush = pathGradientBrush)
					{
						g.FillPath(brush, graphicsPath);
					}
				}
			}
			if (Has(w, "shake") && totalSeconds >= 0.0 && totalSeconds < 0.5)
			{
				GraphicsState result = g.Save();
				g.TranslateTransform((float)(4.0 * (1.0 - totalSeconds / 0.5) * Math.Sin(totalSeconds * 90.0)), 0f);
				return result;
			}
			return null;
		}

		private bool DrawSlot(Graphics g, Theme t, Widget w, string txt, Color c)
		{
			AnimState animState = St(w);
			DateTime utcNow = DateTime.UtcNow;
			if (animState.Text == null)
			{
				animState.Text = txt;
			}
			if (txt != animState.Text)
			{
				animState.Prev = animState.Text;
				animState.Text = txt;
				animState.ChangedAt = utcNow;
			}
			double totalMilliseconds = (utcNow - animState.ChangedAt).TotalMilliseconds;
			if (animState.Prev == null || totalMilliseconds >= 380.0 + 110.0 * (double)txt.Length)
			{
				return false;
			}
			Font font = GetFont(w.Font ?? t.Font, w.Size, w.Bold);
			string text = ((animState.Prev.Length < txt.Length) ? animState.Prev.PadLeft(txt.Length) : ((animState.Prev.Length <= txt.Length) ? animState.Prev : animState.Prev.Substring(animState.Prev.Length - txt.Length)));
			using (StringFormat stringFormat = new StringFormat(StringFormat.GenericTypographic))
			{
				stringFormat.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
				float width = g.MeasureString(txt, font, PointF.Empty, stringFormat).Width;
				float num = ((w.W <= 0) ? width : ((float)w.W));
				float num2 = ((w.Align == "center") ? ((float)w.X + (num - width) / 2f) : ((!(w.Align == "right")) ? ((float)w.X) : ((float)w.X + num - width)));
				float val = font.GetHeight(g) * 1.15f;
				float num3 = Math.Max(w.H, val);
				float num4 = (float)w.Y - (num3 - (float)w.H) / 2f;
				float num5 = num4 + (num3 - font.GetHeight(g)) / 2f;
				float num6 = num3 * 0.62f;
				GraphicsState gstate = g.Save();
				g.SetClip(new RectangleF(num2 - 4f, (w.H <= 0) ? num4 : ((float)(w.Y - 2)), width + 8f, (w.H <= 0) ? num3 : ((float)(w.H + 4))));
				for (int i = 0; i < txt.Length; i++)
				{
					float x = num2 + ((i != 0) ? g.MeasureString(txt.Substring(0, i), font, PointF.Empty, stringFormat).Width : 0f);
					double num7 = (totalMilliseconds - (double)i * 110.0) / 380.0;
					double num8 = ((num7 <= 0.0) ? 0.0 : ((!(num7 >= 1.0)) ? (1.0 - Math.Pow(1.0 - num7, 3.0)) : 1.0));
					if (text[i] == txt[i] || num8 >= 1.0)
					{
						using (SolidBrush brush = new SolidBrush(c))
						{
							g.DrawString(txt[i].ToString(), font, brush, x, num5, stringFormat);
						}
						continue;
					}
					using (SolidBrush brush2 = new SolidBrush(Color.FromArgb((int)((double)(int)c.A * (1.0 - num8)), c)))
					{
						g.DrawString(text[i].ToString(), font, brush2, x, num5 + (float)(num8 * (double)num6), stringFormat);
					}
					using (SolidBrush brush3 = new SolidBrush(Color.FromArgb((int)((double)(int)c.A * num8), c)))
					{
						g.DrawString(txt[i].ToString(), font, brush3, x, num5 - (float)((1.0 - num8) * (double)num6), stringFormat);
					}
				}
				g.Restore(gstate);
			}
			return true;
		}

		private void DrawCover(Graphics g, Theme t, Widget w)
		{
			Rectangle r = new Rectangle(w.X, w.Y, Math.Max(8, w.W), Math.Max(8, w.H));
			string currentPath = CoverArt.CurrentPath;
			if (currentPath == null)
			{
				_covTop = (_covBot = null);
				_coverKey = null;
			}
			if (currentPath != null)
			{
				string text = currentPath + "|" + r.Width + "x" + r.Height + "|" + w.Radius + "|" + Has(w, "fade") + "|" + Has(w, "vinyl");
				if (_coverKey != text)
				{
					if (_coverBmp != null)
					{
						_coverBmp.Dispose();
						_coverBmp = null;
					}
					_coverKey = text;
					Image image = LoadImage(currentPath);
					if (image != null)
					{
						_coverBmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
						using (Graphics graphics = Graphics.FromImage(_coverBmp))
						{
							using (GraphicsPath clip = Rounded(new Rectangle(0, 0, r.Width, r.Height), w.Radius))
							{
								graphics.SmoothingMode = SmoothingMode.AntiAlias;
								graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
								graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
								graphics.SetClip(clip);
								Rectangle r2 = new Rectangle(0, 0, r.Width, r.Height);
								if ((double)Math.Min(image.Width, image.Height) < (double)Math.Min(r2.Width, r2.Height) * 0.6)
								{
									DrawSmallCover(graphics, image, r2);
								}
								else
								{
									DrawCoverImage(graphics, image, r2);
								}
							}
						}
						CoverColors(image);
						if (Has(w, "vinyl"))
						{
							BakeVinyl(_coverBmp);
						}
						if (Has(w, "fade"))
						{
							FadeEdges(_coverBmp);
						}
						Bitmap coverBmp = _coverBmp.Clone(new Rectangle(0, 0, _coverBmp.Width, _coverBmp.Height), PixelFormat.Format32bppPArgb);
						_coverBmp.Dispose();
						_coverBmp = coverBmp;
						_images.Remove(currentPath);
						image.Dispose();
					}
				}
				if (_coverBmp != null)
				{
					if (Has(w, "ambient"))
					{
						Ambient(g, t);
					}
					g.DrawImageUnscaled(_coverBmp, r.X, r.Y);
					if (Has(w, "vinyl"))
					{
						VinylSpin(g, w, r);
					}
					return;
				}
			}
			if (Has(w, "vinyl"))
			{
				// Kapak yokken bos plak: koyu disk, oluklar, etiket
				using (Bitmap bitmap = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb))
				{
					using (Graphics graphics2 = Graphics.FromImage(bitmap))
					{
						graphics2.SmoothingMode = SmoothingMode.AntiAlias;
						using (SolidBrush brush3 = new SolidBrush(ParseColor(w.Back, Color.FromArgb(22, 22, 25))))
						{
							graphics2.FillEllipse(brush3, 0, 0, r.Width - 1, r.Height - 1);
						}
					}
					BakeVinyl(bitmap);
					g.DrawImageUnscaled(bitmap, r.X, r.Y);
				}
				VinylSpin(g, w, r);
				return;
			}
			if (!Has(w, "fade"))
			{
				using (GraphicsPath path = Rounded(r, w.Radius))
				{
					using (SolidBrush brush = new SolidBrush(ParseColor(w.Back, Color.FromArgb(28, 28, 30))))
					{
						g.FillPath(brush, path);
					}
				}
			}
			Color color = ParseColor(w.Color, Color.FromArgb(142, 142, 147));
			float num = (float)Math.Min(r.Width, r.Height) * 0.36f;
			float num2 = (float)r.X + (float)r.Width / 2f;
			float num3 = (float)r.Y + (float)r.Height / 2f;
			using (SolidBrush brush2 = new SolidBrush(color))
			{
				using (Pen pen = new Pen(color, Math.Max(2f, num * 0.09f)))
				{
					g.FillEllipse(brush2, num2 - num * 0.55f, num3 + num * 0.18f, num * 0.42f, num * 0.32f);
					g.FillEllipse(brush2, num2 + num * 0.13f, num3 + num * 0.04f, num * 0.42f, num * 0.32f);
					g.DrawLine(pen, num2 - num * 0.15f, num3 + num * 0.32f, num2 - num * 0.15f, num3 - num * 0.5f);
					g.DrawLine(pen, num2 + num * 0.53f, num3 + num * 0.18f, num2 + num * 0.53f, num3 - num * 0.64f);
					g.DrawLine(pen, num2 - num * 0.15f, num3 - num * 0.5f, num2 + num * 0.53f, num3 - num * 0.64f);
				}
			}
		}

		private void Ambient(Graphics g, Theme t)
		{
			if (!_covBot.HasValue)
			{
				return;
			}
			Color value = _covBot.Value;
			Color color = Color.FromArgb(255, value.R * 38 / 100, value.G * 38 / 100, value.B * 38 / 100);
			Color color2 = ParseColor(t.Background, Color.Black);
			Rectangle rect = new Rectangle(0, 0, t.Width, t.Height);
			if (color2.A < byte.MaxValue)
			{
				using (LinearGradientBrush brush = new LinearGradientBrush(rect, color, color2, 35f))
				{
					g.FillRectangle(brush, rect);
					return;
				}
			}
			string text = color.ToArgb() + "|" + color2.ToArgb() + "|" + t.Width + "x" + t.Height;
			if (_ambKey != text || _ambBmp == null)
			{
				if (_ambBmp != null)
				{
					_ambBmp.Dispose();
				}
				_ambBmp = new Bitmap(t.Width, t.Height, PixelFormat.Format32bppPArgb);
				using (Graphics graphics = Graphics.FromImage(_ambBmp))
				{
					using (LinearGradientBrush brush2 = new LinearGradientBrush(rect, color, color2, 35f))
					{
						graphics.FillRectangle(brush2, rect);
					}
				}
				_ambKey = text;
			}
			CompositingMode compositingMode = g.CompositingMode;
			g.CompositingMode = CompositingMode.SourceCopy;
			g.DrawImageUnscaled(_ambBmp, 0, 0);
			g.CompositingMode = compositingMode;
		}

		private static void FadeEdges(Bitmap b)
		{
			Rectangle rect = new Rectangle(0, 0, b.Width, b.Height);
			BitmapData bitmapData = b.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
			try
			{
				byte[] array = new byte[bitmapData.Stride * b.Height];
				Marshal.Copy(bitmapData.Scan0, array, 0, array.Length);
				for (int i = 0; i < b.Height; i++)
				{
					double num = Smooth(1.0 - ((double)i / (double)b.Height - 0.58) / 0.42);
					for (int j = 0; j < b.Width; j++)
					{
						double num2 = Smooth(1.0 - ((double)j / (double)b.Width - 0.45) / 0.55);
						int num3 = i * bitmapData.Stride + j * 4 + 3;
						array[num3] = (byte)((double)(int)array[num3] * num2 * num);
					}
				}
				Marshal.Copy(array, 0, bitmapData.Scan0, array.Length);
			}
			finally
			{
				b.UnlockBits(bitmapData);
			}
		}

		private static double Smooth(double t)
		{
			t = Math.Max(0.0, Math.Min(1.0, t));
			return t * t * (3.0 - 2.0 * t);
		}

		private static void DrawSmallCover(Graphics g, Image img, Rectangle r)
		{
			int num = Math.Max(8, r.Width / 4);
			int height = Math.Max(8, r.Height / 4);
			using (Bitmap bitmap = new Bitmap(num, height, PixelFormat.Format32bppArgb))
			{
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					DrawCoverImage(graphics, img, new Rectangle(0, 0, num, height));
				}
				BoxBlur(bitmap, Math.Max(2, num / 14), 3);
				InterpolationMode interpolationMode = g.InterpolationMode;
				PixelOffsetMode pixelOffsetMode = g.PixelOffsetMode;
				g.InterpolationMode = InterpolationMode.HighQualityBicubic;
				g.PixelOffsetMode = PixelOffsetMode.Half;
				g.DrawImage(bitmap, new Rectangle(r.X - 4, r.Y - 4, r.Width + 8, r.Height + 8));
				g.InterpolationMode = interpolationMode;
				g.PixelOffsetMode = pixelOffsetMode;
			}
			using (SolidBrush brush = new SolidBrush(Color.FromArgb(100, 0, 0, 0)))
			{
				g.FillRectangle(brush, r);
			}
			float num2 = Math.Min(2f, Math.Min((float)r.Width * 0.78f / (float)img.Width, (float)r.Height * 0.48f / (float)img.Height));
			float num3 = (float)img.Width * num2;
			float height2 = (float)img.Height * num2;
			float num4 = (float)r.X + (float)r.Width * 0.44f;
			float y = (float)r.Y + Math.Max(16f, (float)r.Height * 0.06f);
			RectangleF rectangleF = new RectangleF(Math.Max(r.X + 16, num4 - num3 / 2f), y, num3, height2);
			using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
			{
				using (GraphicsPath path = Rounded(Rectangle.Round(new RectangleF(rectangleF.X + 3f, rectangleF.Y + 6f, num3, height2)), 12))
				{
					g.FillPath(brush2, path);
				}
			}
			Region clip = g.Clip;
			InterpolationMode interpolationMode2 = g.InterpolationMode;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			using (GraphicsPath path2 = Rounded(Rectangle.Round(rectangleF), 12))
			{
				g.SetClip(path2, CombineMode.Intersect);
				g.DrawImage(img, rectangleF);
			}
			g.InterpolationMode = interpolationMode2;
			g.Clip = clip;
		}

		private static void BoxBlur(Bitmap b, int radius, int passes)
		{
			Rectangle rect = new Rectangle(0, 0, b.Width, b.Height);
			BitmapData bitmapData = b.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
			try
			{
				int width = b.Width;
				int height = b.Height;
				int stride = bitmapData.Stride;
				byte[] array = new byte[stride * height];
				byte[] array2 = new byte[array.Length];
				Marshal.Copy(bitmapData.Scan0, array, 0, array.Length);
				for (int i = 0; i < passes; i++)
				{
					for (int j = 0; j < height; j++)
					{
						for (int k = 0; k < width; k++)
						{
							for (int l = 0; l < 4; l++)
							{
								int num = 0;
								int num2 = 0;
								for (int m = -radius; m <= radius; m++)
								{
									int num3 = Math.Max(0, Math.Min(width - 1, k + m));
									num += array[j * stride + num3 * 4 + l];
									num2++;
								}
								array2[j * stride + k * 4 + l] = (byte)(num / num2);
							}
						}
					}
					for (int n = 0; n < height; n++)
					{
						for (int num4 = 0; num4 < width; num4++)
						{
							for (int num5 = 0; num5 < 4; num5++)
							{
								int num6 = 0;
								int num7 = 0;
								for (int num8 = -radius; num8 <= radius; num8++)
								{
									int num9 = Math.Max(0, Math.Min(height - 1, n + num8));
									num6 += array2[num9 * stride + num4 * 4 + num5];
									num7++;
								}
								array[n * stride + num4 * 4 + num5] = (byte)(num6 / num7);
							}
						}
					}
				}
				Marshal.Copy(array, 0, bitmapData.Scan0, array.Length);
			}
			finally
			{
				b.UnlockBits(bitmapData);
			}
		}

		private static void DrawCoverImage(Graphics g, Image img, Rectangle r)
		{
			float num = Math.Max((float)r.Width / (float)img.Width, (float)r.Height / (float)img.Height);
			float num2 = (float)img.Width * num;
			float num3 = (float)img.Height * num;
			g.DrawImage(img, (float)r.X + ((float)r.Width - num2) / 2f, (float)r.Y + ((float)r.Height - num3) / 2f, num2, num3);
		}

		/// <summary>Plak: kapagi daireye keser, ince oluklar, kenar ve ortada etiket ile delik ekler (bir kez).</summary>
		private static void BakeVinyl(Bitmap b)
		{
			int num = b.Width, num2 = b.Height;
			float num3 = (float)Math.Min(num, num2) / 2f;
			float num4 = (float)num / 2f, num5 = (float)num2 / 2f;
			using (Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppArgb))
			{
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.SmoothingMode = SmoothingMode.AntiAlias;
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
					float num6 = num3 * 0.045f + 2f;
					using (SolidBrush brush = new SolidBrush(Color.FromArgb(11, 11, 13)))
					{
						graphics.FillEllipse(brush, num4 - num3, num5 - num3, num3 * 2f, num3 * 2f);
					}
					float num7 = num3 - num6;
					using (GraphicsPath graphicsPath = new GraphicsPath())
					{
						graphicsPath.AddEllipse(num4 - num7, num5 - num7, num7 * 2f, num7 * 2f);
						graphics.SetClip(graphicsPath);
						graphics.DrawImage(b, 0, 0, num, num2);
						using (Pen pen = new Pen(Color.FromArgb(40, 0, 0, 0), 1f))
						{
							for (float num8 = num7 * 0.36f; num8 < num7; num8 += Math.Max(3f, num7 / 22f))
							{
								graphics.DrawEllipse(pen, num4 - num8, num5 - num8, num8 * 2f, num8 * 2f);
							}
						}
						graphics.ResetClip();
					}
					using (Pen pen2 = new Pen(Color.FromArgb(42, 42, 47), 2f))
					{
						graphics.DrawEllipse(pen2, num4 - num3 + 1f, num5 - num3 + 1f, num3 * 2f - 2f, num3 * 2f - 2f);
					}
					float num9 = num3 * 0.16f;
					using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(17, 17, 20)))
					{
						graphics.FillEllipse(brush2, num4 - num9, num5 - num9, num9 * 2f, num9 * 2f);
					}
					using (Pen pen3 = new Pen(Color.FromArgb(61, 61, 68), 1.5f))
					{
						graphics.DrawEllipse(pen3, num4 - num9, num5 - num9, num9 * 2f, num9 * 2f);
					}
					float num10 = Math.Max(2.5f, num3 * 0.045f);
					graphics.FillEllipse(Brushes.Black, num4 - num10, num5 - num10, num10 * 2f, num10 * 2f);
				}
				using (Graphics graphics2 = Graphics.FromImage(b))
				{
					graphics2.CompositingMode = CompositingMode.SourceCopy;
					graphics2.DrawImageUnscaled(bitmap, 0, 0);
				}
			}
		}

		/// <summary>Anim "vinyl still": tamamen sabit plak (isik sabit, isaret yok).
		/// Plak donuyor gibi: kapak sabit kalir, uzerinde dar bir isik yansimasi ve kenarda bir isaret doner.
		/// Ekrana her karede az piksel gitsin diye yalnizca bunlar degisir; muzik durunca durur.</summary>
		private void VinylSpin(Graphics g, Widget w, Rectangle r)
		{
			float num = (float)Math.Min(r.Width, r.Height) / 2f;
			float num2 = (float)r.X + (float)r.Width / 2f;
			float num3 = (float)r.Y + (float)r.Height / 2f;
			bool flag = Has(w, "still");
			AnimState animState = St(w);
			double secs = Secs;
			if (animState.T0 <= 0.0 || secs < animState.T0 || secs - animState.T0 > 1.0)
			{
				animState.T0 = secs;
			}
			if (MusicSource.Playing && !flag)
			{
				animState.Angle = (animState.Angle + (secs - animState.T0) * 50.0) % 360.0;
			}
			animState.T0 = secs;
			float num4 = (flag ? (-35f) : ((float)(Math.Round(animState.Angle / 3.0) * 3.0)));
			float num5 = num - (num * 0.045f + 2f);
			float num6 = num * 0.16f;
			SmoothingMode smoothingMode = g.SmoothingMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			GraphicsState gstate = g.Save();
			using (GraphicsPath graphicsPath = new GraphicsPath())
			{
				graphicsPath.AddEllipse(num2 - num5, num3 - num5, num5 * 2f, num5 * 2f);
				graphicsPath.AddEllipse(num2 - num6, num3 - num6, num6 * 2f, num6 * 2f);
				g.SetClip(graphicsPath);
				RectangleF rect = new RectangleF(num2 - num5, num3 - num5, num5 * 2f, num5 * 2f);
				using (SolidBrush brush = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
				{
					for (int i = 0; i < 2; i++)
					{
						float num7 = num4 + (float)(i * 180);
						g.FillPie(brush, rect.X, rect.Y, rect.Width, rect.Height, num7 - 7f, 14f);
						g.FillPie(brush, rect.X, rect.Y, rect.Width, rect.Height, num7 - 4f, 8f);
						g.FillPie(brush, rect.X, rect.Y, rect.Width, rect.Height, num7 - 1.5f, 3f);
					}
				}
			}
			g.Restore(gstate);
			if (flag)
			{
				// Sabit plak: isik yerinde durur, kenarda isaret yok
				g.SmoothingMode = smoothingMode;
				return;
			}
			double num8 = (double)num4 * Math.PI / 180.0;
			float num9 = num - (num * 0.045f + 2f) / 2f;
			float num10 = Math.Max(2.5f, num * 0.032f);
			using (SolidBrush brush2 = new SolidBrush(ParseColor(w.Color2, Color.FromArgb(255, 214, 10))))
			{
				g.FillEllipse(brush2, num2 + (float)Math.Cos(num8) * num9 - num10, num3 + (float)Math.Sin(num8) * num9 - num10, num10 * 2f, num10 * 2f);
			}
			g.SmoothingMode = smoothingMode;
		}

		/// <summary>Dairesel ekolayzir: kutunun ortasindan disari isinlar. Ic yaricap = Radius (0 ise kutunun %66'si).
		/// Baslar ustte, tizler altta; sol ve sag ayna gibi.</summary>
		private void DrawRadialSpectrum(Graphics g, Widget w, float[] bands, bool led)
		{
			float num = (float)Math.Min(w.W, w.H) / 2f;
			float num2 = (float)w.X + (float)w.W / 2f;
			float num3 = (float)w.Y + (float)w.H / 2f;
			float num4 = ((w.Radius > 0) ? Math.Min((float)w.Radius, num - 8f) : (num * 0.66f));
			float num5 = num - num4;
			int num6 = Math.Max(8, Math.Min((w.Points > 0) ? w.Points : 64, 128));
			Color color = ParseColor(w.Color, Color.FromArgb(255, 214, 10));
			Color color2 = ParseColor(w.Color2 ?? w.Color, color);
			Color color3 = Color.FromArgb((color.R + color2.R) / 2, (color.G + color2.G) / 2, (color.B + color2.B) / 2);
			float num7 = Math.Max(2f, (float)(Math.PI * 2.0 * (double)num4 / (double)num6) * ((w.Gap > 0.0) ? (float)(1.0 - Math.Min(0.8, w.Gap)) : 0.4f));
			int num8 = ((w.Segments > 0) ? w.Segments : 7);
			SmoothingMode smoothingMode = g.SmoothingMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (Pen pen = new Pen(color2, num7))
			{
				using (Pen pen2 = new Pen(color3, num7))
				{
					using (Pen pen3 = new Pen(color, num7))
					{
						pen.StartCap = (pen.EndCap = (led ? LineCap.Flat : LineCap.Round));
						pen2.StartCap = (pen2.EndCap = (led ? LineCap.Flat : LineCap.Round));
						pen3.StartCap = (pen3.EndCap = (led ? LineCap.Flat : LineCap.Round));
						for (int i = 0; i < num6; i++)
						{
							float num9 = ((i <= num6 / 2) ? ((float)i / ((float)num6 / 2f)) : ((float)(num6 - i) / ((float)num6 / 2f)));
							float num10 = 0f;
							if (bands.Length != 0)
							{
								float num11 = num9 * 0.85f * (float)(bands.Length - 1);
								int num12 = (int)num11;
								int num13 = Math.Min(bands.Length - 1, num12 + 1);
								num10 = Math.Max(0f, Math.Min(1f, bands[num12] + (bands[num13] - bands[num12]) * (num11 - (float)num12)));
							}
							double num14 = -Math.PI / 2.0 + (double)i * Math.PI * 2.0 / (double)num6;
							float num15 = (float)Math.Cos(num14);
							float num16 = (float)Math.Sin(num14);
							if (led)
							{
								float num17 = num5 / (float)num8;
								int num18 = Math.Max(1, (int)Math.Round(num10 * (float)num8));
								for (int j = 0; j < num18; j++)
								{
									float num19 = num4 + (float)j * num17 + 1f;
									float num20 = num19 + num17 * 0.55f;
									Pen pen4 = ((j >= num8 - 2) ? pen3 : ((j >= num8 - 4) ? pen2 : pen));
									g.DrawLine(pen4, num2 + num15 * num19, num3 + num16 * num19, num2 + num15 * num20, num3 + num16 * num20);
								}
							}
							else
							{
								float num21 = (float)(Math.Round(Math.Max(3.0, num10 * num5) / EqStep) * EqStep);
								float num22 = num4 + num7 / 2f;
								float num23 = num22 + num21;
								using (LinearGradientBrush brush = new LinearGradientBrush(new PointF(num2 + num15 * (num22 - 1f), num3 + num16 * (num22 - 1f)), new PointF(num2 + num15 * (num4 + num5 + 1f), num3 + num16 * (num4 + num5 + 1f)), color2, color))
								{
									using (Pen pen5 = new Pen(brush, num7))
									{
										pen5.StartCap = (pen5.EndCap = LineCap.Round);
										g.DrawLine(pen5, num2 + num15 * num22, num3 + num16 * num22, num2 + num15 * num23, num3 + num16 * num23);
									}
								}
							}
						}
					}
				}
			}
			g.SmoothingMode = smoothingMode;
		}

		private void DrawFan(Graphics g, Widget w, Snapshot s)
		{
			double? num = s.Value(w.Key);
			double num2 = ((!num.HasValue) ? 0.0 : num.Value);
			double? v = ((!string.IsNullOrEmpty(w.Key2)) ? s.Value(w.Key2) : null);
			Color color = ValueColor(w, v, ParseColor(w.Color, Color.Gray));
			float num3 = (float)w.X + (float)w.W / 2f;
			float num4 = (float)w.Y + (float)w.H / 2f;
			float num5 = (float)Math.Min(w.W, w.H) / 2f;
			GraphicsState gstate = g.Save();
			g.TranslateTransform(num3, num4);
			g.RotateTransform((float)(Secs * num2 / 60.0 * 0.35 * 360.0 % 360.0));
			using (SolidBrush brush = new SolidBrush(color))
			{
				for (int i = 0; i < 4; i++)
				{
					g.RotateTransform(90f);
					g.FillEllipse(brush, (0f - num5) * 0.27f, (0f - num5) * 0.98f, num5 * 0.54f, num5);
				}
			}
			g.Restore(gstate);
			using (SolidBrush brush2 = new SolidBrush(ParseColor(w.Back, Color.Black)))
			{
				g.FillEllipse(brush2, num3 - num5 * 0.2f, num4 - num5 * 0.2f, num5 * 0.4f, num5 * 0.4f);
			}
		}

		private void RunBorder(Graphics g, Widget w, Snapshot s)
		{
			double? v = s.Value(w.Key);
			if (!v.HasValue || !w.Warn.HasValue || v.Value < w.Warn.Value)
			{
				return;
			}
			Color baseColor = ValueColor(w, v, ParseColor(w.WarnColor, Color.Orange));
			Rectangle r = new Rectangle(w.X + 1, w.Y + 1, w.W - 2, w.H - 2);
			float num = 2f * (float)(r.Width + r.Height);
			float num2 = 150f;
			float num3 = (float)(Secs * 260.0 % (double)num);
			using (GraphicsPath path = Rounded(r, w.Radius))
			{
				using (Pen pen = new Pen(Color.FromArgb(70, baseColor), 2f))
				{
					g.DrawPath(pen, path);
				}
				float[] array = new float[2] { 7f, 3f };
				foreach (float num4 in array)
				{
					using (Pen pen2 = new Pen(Color.FromArgb((!(num4 > 5f)) ? 255 : 70, baseColor), num4))
					{
						pen2.DashPattern = new float[2]
						{
							num2 / num4,
							(num - num2) / num4
						};
						pen2.DashOffset = (0f - num3) / num4;
						g.DrawPath(pen2, path);
					}
				}
			}
		}

		private void Draw(Graphics g, Theme t, Widget w, Snapshot s)
		{
			switch ((w.Type ?? string.Empty).ToLowerInvariant())
			{
			case "rect":
				DrawRect(g, w);
				if (Has(w, "runborder"))
				{
					RunBorder(g, w, s);
				}
				break;
			case "fan":
				DrawFan(g, w, s);
				break;
			case "cover":
				DrawCover(g, t, w);
				break;
			case "line":
			{
				using (Pen pen = new Pen(ParseColor(w.Color, Color.Gray), Math.Max(1, w.Thickness)))
				{
					g.DrawLine(pen, w.X, w.Y, w.X + w.W, w.Y + w.H);
					break;
				}
			}
			case "text":
			{
				string text = w.Text ?? string.Empty;
				if (text.Length > 0 && text.IndexOf('{') < 0)
				{
					text = Lang.T(text);
				}
				DrawString(g, t, w, text, AnimColor(w, ParseColor(w.Color, Color.White)));
				break;
			}
			case "value":
				DrawValue(g, t, w, s);
				break;
			case "bar":
				DrawBar(g, w, s);
				break;
			case "ring":
				DrawRing(g, t, w, s);
				break;
			case "chart":
				DrawChart(g, w, s);
				break;
			case "spectrum":
				DrawSpectrum(g, w);
				break;
			case "weather":
				DrawWeather(g, w, s);
				break;
			case "clock":
				DrawClockHands(g, w);
				break;
			case "glow":
				DrawGlow(g, w, s);
				break;
			case "scan":
				DrawScan(g, w);
				break;
			case "image":
			{
				Image image = LoadImage(w.Image);
				if (image != null)
				{
					g.DrawImage(image, w.X, w.Y, (w.W <= 0) ? image.Width : w.W, (w.H <= 0) ? image.Height : w.H);
				}
				break;
			}
			}
		}

		// ---- Retro temasi icin ekrani yormayan animasyonlar: yalnizca cizginin kendi pikselleri degisir ----

		private double Norm(Widget w, Snapshot s)
		{
			Reading reading = (s == null || string.IsNullOrEmpty(w.Key)) ? null : s.Get(w.Key);
			double? v = reading?.Value;
			if (!v.HasValue || double.IsNaN(v.Value) || w.Max <= w.Min)
			{
				return 0.0;
			}
			return Math.Max(0.0, Math.Min(1.0, (v.Value - w.Min) / (w.Max - w.Min)));
		}

		private static ImageAttributes Tint(Color c, float alpha)
		{
			// Kaynagin parlakligi saydamlik olur (siyah zemin cizilmez, acik cizgi renkli cizilir); renk c, en fazla alpha
			ColorMatrix m = new ColorMatrix(new float[5][]
			{
				new float[5] { 0f, 0f, 0f, alpha / 3f, 0f },
				new float[5] { 0f, 0f, 0f, alpha / 3f, 0f },
				new float[5] { 0f, 0f, 0f, alpha / 3f, 0f },
				new float[5] { 0f, 0f, 0f, 0f, 0f },
				new float[5] { c.R / 255f, c.G / 255f, c.B / 255f, 0f, 1f }
			});
			ImageAttributes ia = new ImageAttributes();
			ia.SetColorMatrix(m);
			return ia;
		}

		/// <summary>
		/// "glow": resmin isik parcasinin maskesi (ayni boyut) sensore gore cizilir.
		/// Anim level: saydamlik %30-100 (deger); color: Color'dan Color2'ye; pulse: nabiz, deger arttikca hizlanir;
		/// flow: soldan saga kayan parlak bolge.
		/// </summary>
		private void DrawGlow(Graphics g, Widget w, Snapshot s)
		{
			Image image = LoadImage(w.Image);
			if (image == null)
			{
				return;
			}
			double t = Norm(w, s);
			Color c = ParseColor(w.Color, Color.White);
			Rectangle dest = new Rectangle(w.X, w.Y, (w.W <= 0) ? image.Width : w.W, (w.H <= 0) ? image.Height : w.H);
			string anim = w.Anim ?? string.Empty;
			if (anim == "flow")
			{
				// 3 px'lik dilimler, her dilimin parlakligi kayan dalgaya gore (saniyede ~120 px)
				double pos = Secs * 120.0 % (image.Width + 80) - 40.0;
				int step = 3;
				for (int x = 0; x < image.Width; x += step)
				{
					double d = Math.Abs(x - pos);
					float a = (float)(0.3 + 0.7 * Math.Max(0.0, 1.0 - d / 30.0)) * (float)(0.5 + 0.5 * Math.Max(t, 0.2));
					using (ImageAttributes ia = Tint(c, Math.Min(1f, a)))
					{
						int sw = Math.Min(step, image.Width - x);
						g.DrawImage(image, new Rectangle(dest.X + x * dest.Width / image.Width, dest.Y, Math.Max(1, sw * dest.Width / image.Width), dest.Height), x, 0, sw, image.Height, GraphicsUnit.Pixel, ia);
					}
				}
				return;
			}
			float alpha = 1f;
			if (anim == "color" && !string.IsNullOrEmpty(w.Color2))
			{
				Color c2 = ParseColor(w.Color2, c);
				c = Color.FromArgb((int)(c.R + (c2.R - c.R) * t), (int)(c.G + (c2.G - c.G) * t), (int)(c.B + (c2.B - c.B) * t));
			}
			else if (anim == "pulse")
			{
				double period = 2.4 - 1.6 * t;
				alpha = (float)(0.25 + 0.75 * (0.5 + 0.5 * Math.Sin(Secs * 2.0 * Math.PI / period)));
			}
			else
			{
				alpha = (float)(0.3 + 0.7 * t);
			}
			// Kucuk adimlar: fark etmeyecek kadar kucuk parlaklik degisimleri her karede gonderilmesin
			alpha = (float)Math.Round(alpha * 16f) / 16f;
			using (ImageAttributes ia2 = Tint(c, alpha))
			{
				g.DrawImage(image, dest, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, ia2);
			}
		}

		/// <summary>
		/// "scan": resmin cizgileri ust-alt gecen ince bir bantta renkli parlar (tarama). Arka plan degismez.
		/// Gap = tekrar suresi (sn), Scale = gecis suresi (sn), Thickness = bant yuksekligi (px).
		/// </summary>
		private void DrawScan(Graphics g, Widget w)
		{
			Image image = LoadImage(w.Image);
			if (image == null)
			{
				return;
			}
			double period = (w.Gap > 0.0) ? w.Gap : 8.0;
			double sweep = (w.Scale > 0.0 && w.Scale != 1.0) ? w.Scale : 2.0;
			double ph = Secs % period;
			if (ph > sweep)
			{
				return;
			}
			int band = Math.Max(2, w.Thickness);
			int head = (int)((image.Height + band) * (ph / sweep));
			Color c = ParseColor(w.Color, Color.Orange);
			Rectangle dest = new Rectangle(w.X, w.Y, (w.W <= 0) ? image.Width : w.W, (w.H <= 0) ? image.Height : w.H);
			for (int k = 0; k < band; k += 2)
			{
				int y = head - k;
				if (y < 0 || y >= image.Height)
				{
					continue;
				}
				int hgt = Math.Min(2, image.Height - y);
				float a = (float)Math.Round((1.0 - (double)k / band) * 8.0) / 8f;
				using (ImageAttributes ia = Tint(c, a))
				{
					g.DrawImage(image, new Rectangle(dest.X, dest.Y + y * dest.Height / image.Height, dest.Width, Math.Max(1, hgt * dest.Height / image.Height)), 0, y, image.Width, hgt, GraphicsUnit.Pixel, ia);
				}
			}
		}

		private void DrawRect(Graphics g, Widget w)
		{
			Rectangle rectangle = new Rectangle(w.X, w.Y, w.W, w.H);
			using (GraphicsPath path = Rounded(rectangle, w.Radius))
			{
				if (!string.IsNullOrEmpty(w.Color2))
				{
					using (LinearGradientBrush brush = new LinearGradientBrush(rectangle, ParseColor(w.Back ?? w.Color, Color.Black), ParseColor(w.Color2, Color.Black), LinearGradientMode.Vertical))
					{
						g.FillPath(brush, path);
					}
				}
				else
				{
					using (SolidBrush brush2 = new SolidBrush(ParseColor(w.Back ?? w.Color, Color.Black)))
					{
						g.FillPath(brush2, path);
					}
				}
				if (!string.IsNullOrEmpty(w.Border))
				{
					using (Pen pen = new Pen(ParseColor(w.Border, Color.Gray), Math.Max(1, (w.Thickness > 4) ? 1 : w.Thickness)))
					{
						g.DrawPath(pen, path);
						return;
					}
				}
			}
		}

		private Color ValueColor(Widget w, double? v, Color normal)
		{
			if (v.HasValue)
			{
				if (w.Crit.HasValue && v.Value >= w.Crit.Value)
				{
					return ParseColor(w.CritColor, normal);
				}
				if (w.Warn.HasValue && v.Value >= w.Warn.Value)
				{
					return ParseColor(w.WarnColor, normal);
				}
				if (w.Low.HasValue && v.Value < w.Low.Value)
				{
					return ParseColor(w.LowColor, normal);
				}
			}
			return normal;
		}

		public string ValueText(Widget w, Snapshot s)
		{
			Reading reading = s.Get(w.Key);
			string text;
			if (reading == null)
			{
				text = "-";
			}
			else if (reading.Text != null || !reading.Value.HasValue)
			{
				text = ((reading.Text == null || reading.Key.StartsWith("music.")) ? reading.Display(null) : Lang.T(reading.Display(null)));
			}
			else
			{
				double num = reading.Value.Value * ((w.Scale != 0.0) ? w.Scale : 1.0);
				if (w.Format == "@rate")
				{
					text = Reading.Rate(num).Replace(" ", string.Empty);
				}
				else if (w.Format == "@ratenum")
				{
					text = Reading.Rate(num).Split(' ')[0];
				}
				else if (string.IsNullOrEmpty(w.Format))
				{
					text = ((!w.NoUnit) ? Reading.Auto(num, reading.Unit) : Reading.Auto(num, reading.Unit).Split(' ')[0].TrimEnd('%'));
				}
				else
				{
					try
					{
						text = string.Format(_culture, Lang.T(w.Format), num, reading.Unit);
					}
					catch
					{
						text = Reading.Auto(num, reading.Unit);
					}
				}
			}
			string text2 = w.Text ?? string.Empty;
			if (text2.Length > 0)
			{
				string text3 = text2.TrimEnd(' ', '·', ':', '-');
				if (text3.Length > 0 && text3.IndexOf('{') < 0)
				{
					text2 = Lang.T(text3) + text2.Substring(text3.Length);
				}
				if (string.IsNullOrEmpty(text))
				{
					text2 = text2.TrimEnd(' ', '·', ':', '-');
				}
			}
			return text2 + text + (w.Suffix ?? string.Empty);
		}

		private void DrawValue(Graphics g, Theme t, Widget w, Snapshot s)
		{
			Reading reading = s.Get(w.Key);
			string txt = ValueText(w, s);
			Color c = AnimColor(w, ValueColor(w, reading?.Value, ParseColor(w.Color, Color.White)));
			GraphicsState graphicsState = null;
			if (reading != null && reading.Value.HasValue && (Has(w, "shake") || Has(w, "flash") || Has(w, "record")))
			{
				graphicsState = ValueEffects(g, w, reading.Value.Value);
			}
			try
			{
				if ((!Has(w, "slot") || !DrawSlot(g, t, w, txt, c)) && (!Has(w, "roll") || !DrawRoll(g, t, w, txt, c)))
				{
					DrawString(g, t, w, txt, c);
				}
			}
			finally
			{
				if (graphicsState != null)
				{
					g.Restore(graphicsState);
				}
			}
		}

		private void DrawString(Graphics g, Theme t, Widget w, string txt, Color c)
		{
			Font font = GetFont(w.Font ?? t?.Font, w.Size, w.Bold);
			using (SolidBrush brush = new SolidBrush(c))
			{
				if (w.Anchor == "top")
				{
					using (StringFormat stringFormat = new StringFormat(StringFormat.GenericDefault))
					{
						stringFormat.FormatFlags |= StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
						stringFormat.Alignment = ((w.Align == "center") ? StringAlignment.Center : ((w.Align == "right") ? StringAlignment.Far : StringAlignment.Near));
						stringFormat.LineAlignment = StringAlignment.Near;
						g.DrawString(txt, font, brush, new PointF(w.X, w.Y), stringFormat);
						return;
					}
				}
				using (StringFormat stringFormat2 = new StringFormat(StringFormat.GenericTypographic))
				{
					stringFormat2.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
					stringFormat2.Trimming = StringTrimming.EllipsisCharacter;
					// R28: deger ogelerinde (model adi dahil) sigdirma varsayilan acik; uzun yazi kutudan tasmaz, en fazla %55'e kucultulur
					if ((w.Fit || w.Type == "value") && w.W > 0 && !string.IsNullOrEmpty(txt))
					{
						float width = g.MeasureString(txt, font, PointF.Empty, stringFormat2).Width;
						if (width > (float)w.W)
						{
							float num = Math.Max(0.55f, (float)(w.W - 1) / width);
							font = GetFont(w.Font ?? t?.Font, Math.Max(6f, w.Size * num), w.Bold);
						}
					}
					stringFormat2.Alignment = ((w.Align == "center") ? StringAlignment.Center : ((w.Align == "right") ? StringAlignment.Far : StringAlignment.Near));
					stringFormat2.LineAlignment = StringAlignment.Center;
					float num2 = font.GetHeight(g) * 1.15f;
					float num3 = ((w.H <= 0) ? num2 : ((float)w.H));
					float num4 = w.Y;
					if (num3 < num2)
					{
						num4 -= (num2 - num3) / 2f;
						num3 = num2;
					}
					float num5 = ((w.W <= 0) ? 2000 : w.W);
					float x = w.X;
					if (w.W <= 0 && w.Align == "right")
					{
						x = (float)w.X - num5;
					}
					else if (w.W <= 0 && w.Align == "center")
					{
						x = (float)w.X - num5 / 2f;
					}
					g.DrawString(txt, font, brush, new RectangleF(x, num4, num5, num3), stringFormat2);
				}
			}
		}

		public RectangleF MeasureText(Graphics g, Theme t, Widget w, string txt)
		{
			Font font = GetFont(w.Font ?? t.Font, w.Size, w.Bold);
			if (w.Anchor == "top" || w.W <= 0)
			{
				SizeF sizeF;
				using (StringFormat stringFormat = new StringFormat(StringFormat.GenericDefault))
				{
					stringFormat.FormatFlags |= StringFormatFlags.NoWrap;
					sizeF = g.MeasureString((!string.IsNullOrEmpty(txt)) ? txt : " ", font, PointF.Empty, stringFormat);
				}
				float x = ((w.Align == "right") ? ((float)w.X - sizeF.Width) : ((!(w.Align == "center")) ? ((float)w.X) : ((float)w.X - sizeF.Width / 2f)));
				float y = ((!(w.Anchor == "top")) ? ((float)w.Y + ((float)w.H - sizeF.Height) / 2f) : ((float)w.Y));
				return new RectangleF(x, y, sizeF.Width, sizeF.Height);
			}
			return new RectangleF(w.X, w.Y, w.W, Math.Max(w.H, font.GetHeight(g)));
		}

		private void DrawBar(Graphics g, Widget w, Snapshot s)
		{
			double? v = s.Value(w.Key);
			double num = ((!v.HasValue) ? 0.0 : Clamp((v.Value - w.Min) / (w.Max - w.Min)));
			Rectangle r = new Rectangle(w.X, w.Y, w.W, w.H);
			bool flag = w.Direction == 2 || w.Direction == 3;
			int num2 = (w.Flat ? Math.Max(0, w.Radius) : ((w.Radius <= 0) ? (((!flag) ? w.H : w.W) / 2) : w.Radius));
			string back = w.Back;
			Color color = ParseColor(back, Color.FromArgb(40, 255, 255, 255));
			if (color.A > 0)
			{
				using (GraphicsPath path = Rounded(r, num2))
				{
					using (SolidBrush brush = new SolidBrush(color))
					{
						g.FillPath(brush, path);
					}
				}
			}
			if (!string.IsNullOrEmpty(w.Border) && w.Flat)
			{
				using (GraphicsPath path2 = Rounded(r, num2))
				{
					using (Pen pen = new Pen(ParseColor(w.Border, Color.Gray), Math.Max(1, (w.Thickness > 6) ? 1 : w.Thickness)))
					{
						g.DrawPath(pen, path2);
					}
				}
			}
			int num3 = ((!flag) ? w.W : w.H);
			int num4 = (int)Math.Round((double)num3 * num);
			if (num4 <= 0)
			{
				return;
			}
			if (!w.Flat)
			{
				num4 = Math.Max(num4, Math.Min(num3, num2 * 2));
			}
			Rectangle r2;
			switch (w.Direction)
			{
			case 1:
				r2 = new Rectangle(w.X + w.W - num4, w.Y, num4, w.H);
				break;
			case 2:
				r2 = new Rectangle(w.X, w.Y, w.W, num4);
				break;
			case 3:
				r2 = new Rectangle(w.X, w.Y + w.H - num4, w.W, num4);
				break;
			default:
				r2 = new Rectangle(w.X, w.Y, num4, w.H);
				break;
			}
			Color color2 = ValueColor(w, v, ParseColor(w.Color, Color.DeepSkyBlue));
			Color color3 = ((!string.IsNullOrEmpty(w.Color2) && !(color2 != ParseColor(w.Color, Color.DeepSkyBlue))) ? ParseColor(w.Color2, color2) : color2);
			LinearGradientMode linearGradientMode = (flag ? LinearGradientMode.Vertical : LinearGradientMode.Horizontal);
			using (GraphicsPath graphicsPath = Rounded(r2, Math.Min(num2, Math.Min(r2.Width, r2.Height) / 2)))
			{
				using (LinearGradientBrush brush2 = new LinearGradientBrush(new Rectangle(w.X, w.Y, Math.Max(1, w.W), Math.Max(1, w.H)), color2, color3, linearGradientMode))
				{
					g.FillPath(brush2, graphicsPath);
				}
				if (!Has(w, "flow") || flag)
				{
					return;
				}
				GraphicsState gstate = g.Save();
				g.SetClip(graphicsPath);
				float num5 = Math.Max(10f, (float)w.H * 1.75f);
				float num6 = (float)(Secs * (12.0 + 70.0 * num) % (double)num5);
				using (SolidBrush brush3 = new SolidBrush(Color.FromArgb(72, 0, 0, 0)))
				{
					for (float num7 = (float)r2.X - num5 * 2f + num6; num7 < (float)r2.Right + num5; num7 += num5)
					{
						g.FillPolygon(brush3, new PointF[4]
						{
							new PointF(num7, r2.Bottom),
							new PointF(num7 + num5 * 0.45f, r2.Y),
							new PointF(num7 + num5 * 0.85f, r2.Y),
							new PointF(num7 + num5 * 0.4f, r2.Bottom)
						});
					}
				}
				g.Restore(gstate);
			}
		}

		private void DrawWeather(Graphics g, Widget w, Snapshot s)
		{
			Reading reading = s.Get(w.Key);
			if (reading == null || !reading.Value.HasValue)
			{
				return;
			}
			bool day = true;
			if (!string.IsNullOrEmpty(w.Key2))
			{
				Reading reading2 = s.Get(w.Key2);
				if (reading2 != null && reading2.Value.HasValue)
				{
					day = reading2.Value.Value >= 0.5;
				}
			}
			WeatherIcon.Draw(g, new RectangleF(w.X, w.Y, Math.Max(8, w.W), Math.Max(8, w.H)), (int)reading.Value.Value, day, ParseColor(w.Color, Color.FromArgb(255, 214, 10)));
		}

		private void DrawRing(Graphics g, Theme t, Widget w, Snapshot s)
		{
			Reading reading = s.Get(w.Key);
			double? v = reading?.Value;
			double num = ((!v.HasValue) ? 0.0 : Clamp((v.Value - w.Min) / (w.Max - w.Min)));
			int num2 = Math.Max(1, w.Thickness);
			float start = w.Start;
			float num3 = ((w.Sweep != 0f) ? w.Sweep : 270f);
			RectangleF rectangleF;
			LineCap lineCap;
			if (w.Flat)
			{
				rectangleF = new RectangleF(w.X, w.Y, Math.Max(1, w.W), Math.Max(1, w.H));
				lineCap = LineCap.Flat;
			}
			else
			{
				rectangleF = new RectangleF((float)w.X + (float)num2 / 2f, (float)w.Y + (float)num2 / 2f, Math.Max(1, w.W - num2), Math.Max(1, w.H - num2));
				lineCap = LineCap.Round;
			}
			Color color = ParseColor(w.Back, Color.FromArgb(40, 255, 255, 255));
			if (w.Segments > 0)
			{
				int num4 = Math.Min(120, w.Segments);
				float num5 = num3 / (float)num4;
				float num6 = Math.Min(num5 * 0.35f, 2.4f);
				Color color2 = ValueColor(w, v, ParseColor(w.Color, Color.DeepSkyBlue));
				double num7 = num * (double)num4;
				int num8 = (int)Math.Floor(num7);
				for (int i = 0; i < num4; i++)
				{
					Color color3 = ((i >= num8) ? color : color2);
					if (color3.A > 0)
					{
						using (Pen p = new Pen(color3, num2))
						{
							DrawArcSafe(g, p, rectangleF, start + (float)i * num5 + num6 / 2f, num5 - num6);
						}
					}
					if (i == num8 && num7 - (double)num8 > 0.02)
					{
						using (Pen p2 = new Pen(Color.FromArgb((int)((double)(int)color2.A * (num7 - (double)num8)), color2), num2))
						{
							DrawArcSafe(g, p2, rectangleF, start + (float)i * num5 + num6 / 2f, num5 - num6);
						}
					}
				}
			}
			else if (color.A > 0)
			{
				Pen pen = new Pen(color, num2);
				pen.StartCap = lineCap;
				pen.EndCap = lineCap;
				using (Pen p3 = pen)
				{
					DrawArcSafe(g, p3, rectangleF, start, num3);
				}
			}
			if (num > 0.001 && w.Segments <= 0)
			{
				Color color4 = ValueColor(w, v, ParseColor(w.Color, Color.DeepSkyBlue));
				Color color5 = ((!string.IsNullOrEmpty(w.Color2) && !(color4 != ParseColor(w.Color, Color.DeepSkyBlue))) ? ParseColor(w.Color2, color4) : color4);
				RectangleF rect = RectangleF.Inflate(rectangleF, num2, num2);
				using (LinearGradientBrush brush = new LinearGradientBrush(rect, color4, color5, 45f))
				{
					Pen pen = new Pen(brush, num2);
					pen.StartCap = lineCap;
					pen.EndCap = lineCap;
					using (Pen p4 = pen)
					{
						DrawArcSafe(g, p4, rectangleF, start, (float)((double)num3 * num));
					}
				}
			}
			if (Has(w, "tip") && num > 0.001)
			{
				double num9 = ((double)start + (double)num3 * num) * Math.PI / 180.0;
				float num10 = rectangleF.X + rectangleF.Width / 2f + (float)((double)(rectangleF.Width / 2f) * Math.Cos(num9));
				float num11 = rectangleF.Y + rectangleF.Height / 2f + (float)((double)(rectangleF.Height / 2f) * Math.Sin(num9));
				AnimState animState = St(w);
				DateTime utcNow = DateTime.UtcNow;
				double num12 = ((!v.HasValue) ? 0.0 : v.Value);
				if (double.IsNaN(animState.TipVal) || Math.Abs(num12 - animState.TipVal) >= 8.0)
				{
					if (!double.IsNaN(animState.TipVal))
					{
						animState.TipAt = utcNow;
					}
					animState.TipVal = num12;
				}
				double totalSeconds = (utcNow - animState.TipAt).TotalSeconds;
				double num13 = ((!(totalSeconds >= 0.0) || !(totalSeconds < 1.0)) ? 0.6 : (0.6 + 0.4 * Math.Sin(totalSeconds * 8.0) * (1.0 - totalSeconds)));
				Color baseColor = ValueColor(w, v, ParseColor(w.Color, Color.DeepSkyBlue));
				float num14 = (float)num2 * 1.5f;
				using (GraphicsPath graphicsPath = new GraphicsPath())
				{
					graphicsPath.AddEllipse(num10 - num14, num11 - num14, num14 * 2f, num14 * 2f);
					PathGradientBrush pathGradientBrush = new PathGradientBrush(graphicsPath);
					pathGradientBrush.CenterColor = Color.FromArgb((int)(150.0 * num13), baseColor);
					pathGradientBrush.SurroundColors = new Color[1] { Color.FromArgb(0, baseColor) };
					using (PathGradientBrush brush2 = pathGradientBrush)
					{
						g.FillPath(brush2, graphicsPath);
					}
				}
				using (SolidBrush brush3 = new SolidBrush(Color.White))
				{
					g.FillEllipse(brush3, num10 - 3.2f, num11 - 3.2f, 6.4f, 6.4f);
				}
			}
			if (!w.Flat && reading != null)
			{
				string txt = ((!v.HasValue) ? (reading.Text ?? "-") : (v.Value * ((w.Scale != 0.0) ? w.Scale : 1.0)).ToString("0", _culture));
				Widget widget = new Widget();
				widget.X = w.X;
				widget.Y = w.Y + (int)((double)w.H * 0.12);
				widget.W = w.W;
				widget.H = (int)((double)w.H * 0.62);
				widget.Size = w.Size;
				widget.Bold = true;
				widget.Align = "center";
				widget.Font = w.Font;
				Widget w2 = widget;
				DrawString(g, t, w2, txt, ParseColor("#FFFFFF", Color.White));
				string txt2 = ((!string.IsNullOrEmpty(w.Text)) ? w.Text : reading.Unit);
				widget = new Widget();
				widget.X = w.X;
				widget.Y = w.Y + (int)((double)w.H * 0.62);
				widget.W = w.W;
				widget.H = (int)((double)w.H * 0.22);
				widget.Size = Math.Max(9f, w.Size * 0.38f);
				widget.Align = "center";
				widget.Font = w.Font;
				Widget w3 = widget;
				DrawString(g, t, w3, txt2, ParseColor(w.Color2 ?? w.Color, Color.Gray));
			}
		}

		private static void DrawArcSafe(Graphics g, Pen p, RectangleF r, float start, float sweep)
		{
			if (Math.Abs(sweep) >= 359.9f)
			{
				g.DrawEllipse(p, r);
			}
			else
			{
				g.DrawArc(p, r, start, sweep);
			}
		}

		/// <summary>"clock" ogesi: analog saat kollari (kadran temadaki resimden gelir). Color = akrep/yelkovan, Color2 = saniye.</summary>
		private static void DrawClockHands(Graphics g, Widget w)
		{
			DateTime now = DateTime.Now;
			float num = (float)w.X + (float)w.W / 2f;
			float num2 = (float)w.Y + (float)w.H / 2f;
			float num3 = (float)Math.Min(w.W, w.H) / 2f;
			Color color = ParseColor(w.Color, Color.White);
			Color color2 = ParseColor(w.Color2 ?? w.Color, Color.Orange);
			Func<double, float, float, PointF> func = (double frac, float len, float _) => new PointF(num + (float)Math.Cos(frac * Math.PI * 2.0 - Math.PI / 2.0) * len, num2 + (float)Math.Sin(frac * Math.PI * 2.0 - Math.PI / 2.0) * len);
			SmoothingMode smoothingMode = g.SmoothingMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (Pen pen = new Pen(color, Math.Max(2f, num3 * 0.026f)))
			{
				using (Pen pen2 = new Pen(color, Math.Max(1.5f, num3 * 0.017f)))
				{
					using (Pen pen3 = new Pen(color2, Math.Max(1f, num3 * 0.01f)))
					{
						pen.StartCap = (pen.EndCap = LineCap.Round);
						pen2.StartCap = (pen2.EndCap = LineCap.Round);
						g.DrawLine(pen, new PointF(num, num2), func(((double)(now.Hour % 12) + (double)now.Minute / 60.0) / 12.0, num3 * 0.49f, 0f));
						g.DrawLine(pen2, new PointF(num, num2), func(((double)now.Minute + (double)now.Second / 60.0) / 60.0, num3 * 0.73f, 0f));
						g.DrawLine(pen3, new PointF(num, num2), func((double)now.Second / 60.0, num3 * 0.81f, 0f));
					}
				}
			}
			using (SolidBrush brush = new SolidBrush(color2))
			{
				g.FillEllipse(brush, num - 4f, num2 - 4f, 8f, 8f);
			}
			g.SmoothingMode = smoothingMode;
		}

		/// <summary>"pages" ogesi: sayfa noktalari (gecerli sayfa dolu, digerleri cember).</summary>
		private static void DrawPageDots(Graphics g, Widget w, int page, int count)
		{
			if (count <= 1)
			{
				return;
			}
			float num = Math.Max(2f, (float)w.H / 2f);
			float num2 = num * 5f;
			float num3 = (float)w.X + ((float)w.W - num2 * (float)(count - 1)) / 2f;
			float num4 = (float)w.Y + (float)w.H / 2f;
			Color color = ParseColor(w.Color, Color.White);
			Color color2 = ParseColor(w.Color2 ?? w.Color, Color.Gray);
			SmoothingMode smoothingMode = g.SmoothingMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			using (SolidBrush brush = new SolidBrush(color))
			{
				using (Pen pen = new Pen(color2, 1.2f))
				{
					for (int i = 0; i < count; i++)
					{
						float num5 = num3 + (float)i * num2;
						if (i + 1 == page)
						{
							g.FillEllipse(brush, num5 - num, num4 - num, num * 2f, num * 2f);
						}
						else
						{
							g.DrawEllipse(pen, num5 - num, num4 - num, num * 2f, num * 2f);
						}
					}
				}
			}
			g.SmoothingMode = smoothingMode;
		}

		/// <summary>chart Style "bars": yogun yatay kilavuz (Segments adet, vars. 20, renk Color2), ince cubuklar sagdan dolar;
		/// Labels ise solda Max ve Min yazilir.</summary>
		private void DrawBarChart(Graphics g, Widget w, Snapshot s)
		{
			Rectangle rectangle = new Rectangle(w.X, w.Y, w.W, w.H);
			int num = (w.Labels ? 26 : 0);
			Rectangle rectangle2 = new Rectangle(rectangle.X + num, rectangle.Y, rectangle.Width - num, rectangle.Height);
			double num2 = w.Min;
			double num3 = w.Max;
			double[] array = Series(s, w.Key, w.Points);
			if (w.AutoMax && array != null)
			{
				double num4 = 0.0;
				foreach (double num5 in array)
				{
					if (!double.IsNaN(num5))
					{
						num4 = Math.Max(num4, num5);
					}
				}
				num3 = ((num4 > 0.0) ? (num4 * 1.15) : 1.0);
				num2 = 0.0;
			}
			if (num3 <= num2)
			{
				num3 = num2 + 1.0;
			}
			int num6 = ((w.Segments > 0) ? w.Segments : 20);
			using (Pen pen = new Pen(ParseColor(w.Color2, Color.FromArgb(58, 58, 58)), 1f))
			{
				for (int j = 0; j <= num6; j++)
				{
					int num7 = rectangle2.Y + (int)Math.Round((double)j * (double)rectangle2.Height / (double)num6);
					g.DrawLine(pen, rectangle2.X, num7, rectangle2.Right, num7);
				}
			}
			if (w.Labels)
			{
				Color color = ParseColor(w.Border, Color.FromArgb(180, 180, 180));
				DrawString(g, null, new Widget { X = rectangle.X, Y = rectangle.Y - 7, W = num, H = 14, Size = Math.Max(7f, w.Size > 0f ? w.Size : 8f) }, num3.ToString("0", _culture), color);
				DrawString(g, null, new Widget { X = rectangle.X, Y = rectangle.Bottom - 7, W = num - 6, H = 14, Size = Math.Max(7f, w.Size > 0f ? w.Size : 8f), Align = "right" }, num2.ToString("0", _culture), color);
			}
			if (array == null || array.Length == 0)
			{
				return;
			}
			int num8 = Math.Max(2, w.Points);
			float num9 = (float)rectangle2.Width / (float)num8;
			float num10 = Math.Max(1f, num9 * ((w.Gap > 0.0) ? (float)(1.0 - Math.Min(0.9, w.Gap)) : 0.6f));
			using (SolidBrush brush = new SolidBrush(ParseColor(w.Color, Color.White)))
			{
				for (int k = 0; k < array.Length; k++)
				{
					double num11 = array[array.Length - 1 - k];
					if (!double.IsNaN(num11))
					{
						float num12 = (float)Clamp((num11 - num2) / (num3 - num2)) * (float)(rectangle2.Height - 1);
						if (num12 >= 0.5f)
						{
							float x = (float)rectangle2.Right - (float)(k + 1) * num9 + (num9 - num10) / 2f;
							if (x < (float)rectangle2.X)
							{
								break;
							}
							g.FillRectangle(brush, x, (float)rectangle2.Bottom - num12, num10, num12);
						}
					}
				}
			}
		}

		private void DrawChart(Graphics g, Widget w, Snapshot s)
		{
			if (string.Equals(w.Style, "bars", StringComparison.OrdinalIgnoreCase))
			{
				DrawBarChart(g, w, s);
				return;
			}
			Rectangle rectangle = new Rectangle(w.X, w.Y, w.W, w.H);
			if (!string.IsNullOrEmpty(w.Back))
			{
				using (GraphicsPath path = Rounded(rectangle, w.Radius))
				{
					using (SolidBrush brush = new SolidBrush(ParseColor(w.Back, Color.Transparent)))
					{
						g.FillPath(brush, path);
					}
				}
			}
			double num = w.Max;
			double num2 = w.Min;
			double[] array = Series(s, w.Key, w.Points);
			double[] array2 = Series(s, w.Key2, w.Points);
			if (w.AutoMax)
			{
				double num3 = 0.0;
				double[][] array3 = new double[2][] { array, array2 };
				foreach (double[] array4 in array3)
				{
					if (array4 == null)
					{
						continue;
					}
					double[] array5 = array4;
					foreach (double num4 in array5)
					{
						if (!double.IsNaN(num4))
						{
							num3 = Math.Max(num3, num4);
						}
					}
				}
				num = ((!(num3 <= 0.0)) ? (num3 * 1.15) : 1.0);
				num2 = 0.0;
			}
			if (w.Low.HasValue && w.Low.Value > num2 && w.Low.Value < num)
			{
				float num5 = (float)rectangle.Bottom - (float)Clamp((w.Low.Value - num2) / (num - num2)) * (float)(rectangle.Height - 2) - 1f;
				Pen pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f);
				pen.DashPattern = new float[2] { 4f, 6f };
				using (Pen pen2 = pen)
				{
					g.DrawLine(pen2, rectangle.X, num5, rectangle.Right, num5);
				}
				if (w.Labels)
				{
					DrawString(g, null, new Widget
					{
						X = rectangle.Right - 46,
						Y = (int)num5 - 17,
						W = 40,
						H = 16,
						Size = 11f,
						Align = "right"
					}, w.Low.Value.ToString("0", _culture), Color.FromArgb(150, 255, 255, 255));
				}
			}
			if (w.Labels && (array != null || array2 != null))
			{
				DrawString(g, null, new Widget
				{
					X = rectangle.X + 10,
					Y = rectangle.Y + 6,
					W = 80,
					H = 16,
					Size = 11f
				}, num.ToString("0", _culture), Color.FromArgb(120, 255, 255, 255));
			}
			if (array2 != null)
			{
				Plot(g, rectangle, array2, num2, num, ParseColor(w.Color2, Color.Orange), fill: false);
			}
			if (array != null)
			{
				Plot(g, rectangle, array, num2, num, ParseColor(w.Color, Color.DeepSkyBlue), fill: true);
			}
			if (array != null && array.Length > 1)
			{
				Color baseColor = ParseColor(w.Color, Color.DeepSkyBlue);
				PointF pointF = PointF.Empty;
				bool flag = false;
				for (int k = 0; k < array.Length; k++)
				{
					if (double.IsNaN(array[k]))
					{
						continue;
					}
					float num6 = (float)rectangle.X + (float)k / (float)(array.Length - 1) * (float)rectangle.Width;
					float num7 = (float)rectangle.Bottom - (float)Clamp((array[k] - num2) / (num - num2)) * (float)(rectangle.Height - 2) - 1f;
					if (w.Low.HasValue && array[k] < w.Low.Value)
					{
						using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(255, 69, 58)))
						{
							g.FillEllipse(brush2, num6 - 2.6f, num7 - 2.6f, 5.2f, 5.2f);
						}
					}
					pointF = new PointF(Math.Min(num6, rectangle.Right - 5), num7);
					flag = true;
				}
				if (Has(w, "glow"))
				{
					GraphicsState gstate = g.Save();
					g.SetClip(rectangle);
					float num8 = (float)rectangle.X + (float)(Secs * 0.45 % 1.0) * (float)rectangle.Width;
					using (LinearGradientBrush brush3 = new LinearGradientBrush(new RectangleF(num8 - 31f, rectangle.Y, 31f, rectangle.Height), Color.FromArgb(0, baseColor), Color.FromArgb(48, baseColor), LinearGradientMode.Horizontal))
					{
						g.FillRectangle(brush3, num8 - 30f, rectangle.Y, 30f, rectangle.Height);
					}
					if (flag)
					{
						double num9 = 0.5 + 0.5 * Math.Sin(Secs * 9.0);
						float num10 = (float)(4.0 + num9 * 3.0);
						using (SolidBrush brush4 = new SolidBrush(Color.FromArgb((int)(70.0 + 60.0 * num9), baseColor)))
						{
							g.FillEllipse(brush4, pointF.X - num10, pointF.Y - num10, num10 * 2f, num10 * 2f);
						}
						using (SolidBrush brush5 = new SolidBrush(Color.White))
						{
							g.FillEllipse(brush5, pointF.X - 3f, pointF.Y - 3f, 6f, 6f);
						}
					}
					g.Restore(gstate);
				}
			}
			if (!string.IsNullOrEmpty(w.Border))
			{
				using (Pen pen3 = new Pen(ParseColor(w.Border, Color.Gray), 1f))
				{
					g.DrawRectangle(pen3, rectangle);
				}
			}
		}

		private static Color Hsv(double h, double s, double v)
		{
			h = (h % 360.0 + 360.0) % 360.0;
			double num = v * s;
			double num2 = num * (1.0 - Math.Abs(h / 60.0 % 2.0 - 1.0));
			double num3 = v - num;
			double num4 = 0.0;
			double num5 = 0.0;
			double num6 = 0.0;
			if (h < 60.0)
			{
				num4 = num;
				num5 = num2;
			}
			else if (h < 120.0)
			{
				num4 = num2;
				num5 = num;
			}
			else if (h < 180.0)
			{
				num5 = num;
				num6 = num2;
			}
			else if (h < 240.0)
			{
				num5 = num2;
				num6 = num;
			}
			else if (h < 300.0)
			{
				num4 = num2;
				num6 = num;
			}
			else
			{
				num4 = num;
				num6 = num2;
			}
			return Color.FromArgb((int)((num4 + num3) * 255.0), (int)((num5 + num3) * 255.0), (int)((num6 + num3) * 255.0));
		}

		private void CoverColors(Image img)
		{
			try
			{
				using (Bitmap bitmap = new Bitmap(img, new Size(24, 24)))
				{
					double num = -1.0;
					Color color = Color.Empty;
					double num2 = 0.0;
					double num3 = 0.0;
					double num4 = 0.0;
					double num5 = 0.0;
					for (int i = 0; i < 24; i++)
					{
						for (int j = 0; j < 24; j++)
						{
							Color pixel = bitmap.GetPixel(j, i);
							float saturation = pixel.GetSaturation();
							float brightness = pixel.GetBrightness();
							double num6 = (double)saturation * (1.0 - Math.Abs((double)brightness - 0.5) * 1.4);
							if (!(num6 <= 0.0))
							{
								num2 += (double)(int)pixel.R * num6;
								num3 += (double)(int)pixel.G * num6;
								num4 += (double)(int)pixel.B * num6;
								num5 += num6;
								if (num6 > num)
								{
									num = num6;
									color = pixel;
								}
							}
						}
					}
					if (num5 <= 0.0)
					{
						_covTop = (_covBot = null);
						return;
					}
					Color color2 = Color.FromArgb((int)(num2 / num5), (int)(num3 / num5), (int)(num4 / num5));
					_covTop = Hsv(color.GetHue(), Math.Max(0.55, color.GetSaturation()), 1.0);
					_covBot = Hsv(color2.GetHue(), Math.Max(0.6, color2.GetSaturation()), 0.62);
				}
			}
			catch
			{
				_covTop = (_covBot = null);
			}
		}

		private float[] EaseBands(float[] target)
		{
			double totalSeconds = _eqClock.Elapsed.TotalSeconds;
			double num = ((!(_eqLast < 0.0)) ? Math.Min(0.5, totalSeconds - _eqLast) : 1.0);
			_eqLast = totalSeconds;
			if (_eqShown == null || _eqShown.Length != target.Length)
			{
				_eqShown = (float[])target.Clone();
				return (float[])_eqShown.Clone();
			}
			float num2 = (float)(1.0 - Math.Exp((0.0 - num) / EqRise));
			float num3 = (float)(1.0 - Math.Exp((0.0 - num) / EqFall));
			for (int i = 0; i < target.Length; i++)
			{
				float num4 = target[i] - _eqShown[i];
				_eqShown[i] += num4 * ((!(num4 > 0f)) ? num3 : num2);
			}
			return (float[])_eqShown.Clone();
		}

		private void DrawSpectrum(Graphics g, Widget w)
		{
			Rectangle rectangle = new Rectangle(w.X, w.Y, w.W, w.H);
			if (rectangle.Width < 4 || rectangle.Height < 4)
			{
				return;
			}
			if (!string.IsNullOrEmpty(w.Back))
			{
				using (GraphicsPath path = Rounded(rectangle, w.Radius))
				{
					using (SolidBrush brush = new SolidBrush(ParseColor(w.Back, Color.Transparent)))
					{
						g.FillPath(brush, path);
					}
				}
			}
			float[] bands = EaseBands(MusicSource.Bands);
			string text = w.Style;
			if (string.IsNullOrEmpty(text))
			{
				try
				{
					text = ((SpectrumStyleOf == null) ? null : SpectrumStyleOf());
				}
				catch
				{
					text = null;
				}
			}
			text = (text ?? "led").ToLowerInvariant();
			if (text == "radial" || text == "radial-led")
			{
				DrawRadialSpectrum(g, w, bands, text == "radial-led");
				return;
			}
			int j = Math.Max(4, Math.Min((w.Points > 0) ? w.Points : 24, 64));
			if (text == "lines")
			{
				j = Math.Min(64, j * 2);
			}
			float num = ((text == "lines") ? 0.55f : ((!(text == "dots")) ? 0.25f : 0.2f));
			if (w.Gap > 0.0)
			{
				num = (float)Math.Max(num, Math.Min(0.8, w.Gap));
			}
			float num2 = Math.Max(1f, (float)rectangle.Width / (float)j * num);
			float num3 = ((float)rectangle.Width - num2 * (float)(j - 1)) / (float)j;
			Func<int, float> func = delegate(int i)
			{
				if (bands.Length == 0)
				{
					return 0f;
				}
				float num50 = (float)i / (float)j * (float)bands.Length;
				int num51 = (int)num50;
				int num52 = Math.Min(bands.Length - 1, num51 + 1);
				return Math.Max(0f, Math.Min(1f, bands[num51] + (bands[num52] - bands[num51]) * (num50 - (float)num51)));
			};
			Color color = ParseColor(w.Color, Color.FromArgb(255, 214, 0));
			Color color2 = ParseColor(w.Color2 ?? w.Color, color);
			Color color3 = color2;
			Func<float, float> func2 = (float hh) => (float)(Math.Round((double)hh / EqStep) * EqStep);
			SmoothingMode smoothingMode = g.SmoothingMode;
			g.SmoothingMode = SmoothingMode.AntiAlias;
			Action<Brush, RectangleF, float> action = delegate(Brush br, RectangleF rc, float rad)
			{
				if (!(rc.Height < 0.5f) && !(rc.Width < 0.5f))
				{
					int num49 = (int)Math.Min(rad, Math.Min(rc.Width, rc.Height) / 2f);
					if (num49 > 0)
					{
						using (GraphicsPath path3 = Rounded(Rectangle.Round(rc), num49))
						{
							g.FillPath(br, path3);
							return;
						}
					}
					g.FillRectangle(br, rc);
				}
			};
			switch (text)
			{
			case "cover":
			{
				Color? covTop = _covTop;
				Color color4 = ((!covTop.HasValue) ? color2 : covTop.Value);
				Color? covBot = _covBot;
				Color color5 = ((!covBot.HasValue) ? color : covBot.Value);
				color3 = Color.FromArgb(Math.Min(255, color4.R + 70), Math.Min(255, color4.G + 70), Math.Min(255, color4.B + 70));
				using (LinearGradientBrush arg5 = new LinearGradientBrush(new Rectangle(rectangle.X, rectangle.Y - 1, rectangle.Width, rectangle.Height + 2), color4, color5, LinearGradientMode.Vertical))
				{
					for (int num29 = 0; num29 < j; num29++)
					{
						float num30 = func2(Math.Max(2f, func(num29) * (float)rectangle.Height));
						action(arg5, new RectangleF((float)rectangle.X + (float)num29 * (num3 + num2), (float)rectangle.Bottom - num30, num3, num30), 6f);
					}
				}
				break;
			}
			case "glass":
			{
				color3 = Color.White;
				using (SolidBrush arg4 = new SolidBrush(Color.FromArgb(58, 255, 255, 255)))
				{
					using (SolidBrush brush5 = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
					{
						using (Pen pen4 = new Pen(Color.FromArgb(140, 255, 255, 255), 1f))
						{
							for (int num27 = 0; num27 < j; num27++)
							{
								float num28 = func2(Math.Max(4f, func(num27) * (float)rectangle.Height));
								RectangleF rectangleF = new RectangleF((float)rectangle.X + (float)num27 * (num3 + num2), (float)rectangle.Bottom - num28, num3, num28);
								action(arg4, rectangleF, 8f);
								using (GraphicsPath path2 = Rounded(Rectangle.Round(rectangleF), (int)Math.Min(8f, num3 / 2f)))
								{
									g.DrawPath(pen4, path2);
								}
								g.FillRectangle(brush5, rectangleF.X + 2f, rectangleF.Y, rectangleF.Width - 4f, 3f);
							}
						}
					}
				}
				break;
			}
			case "neon":
			{
				ColorBlend colorBlend = new ColorBlend();
				colorBlend.Colors = new Color[3]
				{
					Color.FromArgb(0, 229, 255),
					Color.FromArgb(177, 77, 255),
					Color.FromArgb(255, 45, 149)
				};
				colorBlend.Positions = new float[3] { 0f, 0.5f, 1f };
				ColorBlend interpolationColors = colorBlend;
				LinearGradientBrush linearGradientBrush = new LinearGradientBrush(rectangle, Color.White, Color.White, LinearGradientMode.Horizontal);
				linearGradientBrush.InterpolationColors = interpolationColors;
				using (LinearGradientBrush arg3 = linearGradientBrush)
				{
					using (LinearGradientBrush linearGradientBrush2 = new LinearGradientBrush(rectangle, Color.White, Color.White, LinearGradientMode.Horizontal))
					{
						linearGradientBrush2.InterpolationColors = new ColorBlend
						{
							Colors = new Color[3]
							{
								Color.FromArgb(70, 0, 229, 255),
								Color.FromArgb(70, 177, 77, 255),
								Color.FromArgb(70, 255, 45, 149)
							},
							Positions = new float[3] { 0f, 0.5f, 1f }
						};
						for (int num15 = 0; num15 < j; num15++)
						{
							float num16 = func2(Math.Max(3f, func(num15) * (float)rectangle.Height));
							float num17 = (float)rectangle.X + (float)num15 * (num3 + num2);
							action(linearGradientBrush2, new RectangleF(num17 + num3 * 0.08f, (float)rectangle.Bottom - num16 - 3f, num3 * 0.84f, num16 + 3f), num3);
							action(arg3, new RectangleF(num17 + num3 * 0.27f, (float)rectangle.Bottom - num16, num3 * 0.46f, num16), num3);
						}
					}
				}
				break;
			}
			case "lines":
			{
				using (SolidBrush arg7 = new SolidBrush(Color.White))
				{
					for (int num37 = 0; num37 < j; num37++)
					{
						float num38 = func2(Math.Max(2f, func(num37) * (float)rectangle.Height));
						action(arg7, new RectangleF((float)rectangle.X + (float)num37 * (num3 + num2), (float)rectangle.Bottom - num38, num3, num38), num3);
					}
				}
				break;
			}
			case "mirror":
			{
				float num31 = (float)rectangle.Y + (float)rectangle.Height * 0.68f;
				float num32 = (float)rectangle.Height * 0.68f;
				float num33 = num32 * 0.45f;
				using (LinearGradientBrush arg6 = new LinearGradientBrush(new RectangleF(rectangle.X, rectangle.Y - 1, rectangle.Width, num32 + 2f), color2, Color.FromArgb(255, 159, 10), LinearGradientMode.Vertical))
				{
					using (LinearGradientBrush brush6 = new LinearGradientBrush(new RectangleF(rectangle.X, num31 + 1f, rectangle.Width, num33 + 2f), Color.FromArgb(90, 255, 159, 10), Color.FromArgb(0, 255, 159, 10), LinearGradientMode.Vertical))
					{
						for (int num34 = 0; num34 < j; num34++)
						{
							float num35 = func2(Math.Max(2f, func(num34) * num32));
							float x3 = (float)rectangle.X + (float)num34 * (num3 + num2);
							action(arg6, new RectangleF(x3, num31 - num35, num3, num35), 4f);
							float num36 = func2(num35 * 0.45f);
							if (num36 > 1f)
							{
								g.FillRectangle(brush6, x3, num31 + 2f, num3, num36);
							}
						}
					}
				}
				break;
			}
			case "center":
			{
				float[] array2 = new float[j];
				for (int num39 = 0; num39 < j; num39++)
				{
					array2[num39] = func(num39);
				}
				Array.Sort(array2);
				Array.Reverse(array2);
				int num40 = j / 2;
				for (int num41 = 0; num41 < num40; num41++)
				{
					float num42 = array2[Math.Min(j - 1, num41 * 2)];
					float num43 = func2(Math.Max(3f, num42 * (float)rectangle.Height));
					using (SolidBrush arg8 = new SolidBrush(Color.FromArgb((int)(255f * (1f - (float)num41 / (float)num40 * 0.6f)), color2)))
					{
						int[] array3 = new int[2]
						{
							num40 - 1 - num41,
							num40 + num41
						};
						foreach (int num45 in array3)
						{
							action(arg8, new RectangleF((float)rectangle.X + (float)num45 * (num3 + num2), (float)rectangle.Bottom - num43, num3, num43), num3);
						}
					}
				}
				break;
			}
			case "wave":
			{
				PointF[] array = new PointF[j];
				for (int num26 = 0; num26 < j; num26++)
				{
					array[num26] = new PointF((float)rectangle.X + (float)num26 / (float)(j - 1) * (float)rectangle.Width, (float)rectangle.Bottom - func2(Math.Max(2f, func(num26) * (float)rectangle.Height * 0.96f)));
				}
				using (GraphicsPath graphicsPath = new GraphicsPath())
				{
					graphicsPath.AddLine(rectangle.X, rectangle.Bottom, array[0].X, array[0].Y);
					graphicsPath.AddCurve(array, 0.5f);
					graphicsPath.AddLine(array[j - 1].X, array[j - 1].Y, rectangle.Right, rectangle.Bottom);
					graphicsPath.CloseFigure();
					using (LinearGradientBrush brush4 = new LinearGradientBrush(new Rectangle(rectangle.X, rectangle.Y - 1, rectangle.Width, rectangle.Height + 2), Color.FromArgb(190, color2), Color.FromArgb(12, color2), LinearGradientMode.Vertical))
					{
						g.FillPath(brush4, graphicsPath);
					}
				}
				Pen pen = new Pen(Color.FromArgb(60, color2), 8f);
				pen.LineJoin = LineJoin.Round;
				using (Pen pen2 = pen)
				{
					g.DrawCurve(pen2, array, 0.5f);
				}
				pen = new Pen(color2, 3f);
				pen.LineJoin = LineJoin.Round;
				using (Pen pen3 = pen)
				{
					g.DrawCurve(pen3, array, 0.5f);
				}
				break;
			}
			case "dots":
			{
				int num18 = 11;
				float num19 = (float)rectangle.Height / (float)num18;
				float num20 = Math.Min(num3, num19) * 0.36f;
				using (SolidBrush solidBrush8 = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
				{
					using (SolidBrush solidBrush5 = new SolidBrush(Color.White))
					{
						using (SolidBrush solidBrush6 = new SolidBrush(color2))
						{
							using (SolidBrush solidBrush7 = new SolidBrush(Color.FromArgb(255, 69, 58)))
							{
								for (int num21 = 0; num21 < j; num21++)
								{
									int num22 = (int)Math.Round(func(num21) * (float)num18);
									float num23 = (float)rectangle.X + (float)num21 * (num3 + num2) + num3 / 2f;
									for (int num24 = 0; num24 < num18; num24++)
									{
										float num25 = (float)rectangle.Bottom - ((float)num24 + 0.5f) * num19;
										Brush brush3 = ((num24 < num22) ? ((num24 < num18 - 2) ? ((num24 < num18 - 5) ? solidBrush5 : solidBrush6) : solidBrush7) : solidBrush8);
										g.FillEllipse(brush3, num23 - num20, num25 - num20, num20 * 2f, num20 * 2f);
									}
								}
							}
						}
					}
				}
				break;
			}
			case "rainbow":
			{
				color3 = Color.White;
				for (int num13 = 0; num13 < j; num13++)
				{
					using (SolidBrush arg2 = new SolidBrush(Hsv((double)num13 / (double)j * 300.0, 0.85, 1.0)))
					{
						float num14 = func2(Math.Max(2f, func(num13) * (float)rectangle.Height));
						action(arg2, new RectangleF((float)rectangle.X + (float)num13 * (num3 + num2), (float)rectangle.Bottom - num14, num3, num14), 5f);
					}
				}
				break;
			}
			case "vu":
			{
				int num9 = 12;
				float num10 = (float)rectangle.Height / (float)num9;
				float num11 = Math.Max(1.5f, num10 * 0.2f);
				using (SolidBrush solidBrush4 = new SolidBrush(Color.FromArgb(13, 255, 255, 255)))
				{
					using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(48, 209, 88)))
					{
						using (SolidBrush solidBrush2 = new SolidBrush(Color.FromArgb(255, 214, 10)))
						{
							using (SolidBrush solidBrush3 = new SolidBrush(Color.FromArgb(255, 69, 58)))
							{
								for (int m = 0; m < j; m++)
								{
									int num12 = (int)Math.Round(func(m) * (float)num9);
									float x2 = (float)rectangle.X + (float)m * (num3 + num2);
									for (int n = 0; n < num9; n++)
									{
										Brush brush2 = ((n < num12) ? ((n < 10) ? ((n < 7) ? solidBrush : solidBrush2) : solidBrush3) : solidBrush4);
										g.FillRectangle(brush2, x2, (float)rectangle.Bottom - (float)(n + 1) * num10 + num11 / 2f, num3, num10 - num11);
									}
								}
							}
						}
					}
				}
				break;
			}
			default:
			{
				using (LinearGradientBrush arg = new LinearGradientBrush(new Rectangle(rectangle.X, rectangle.Y - 1, rectangle.Width, rectangle.Height + 2), color2, color, LinearGradientMode.Vertical))
				{
					for (int k = 0; k < j; k++)
					{
						float num4 = func(k);
						float x = (float)rectangle.X + (float)k * (num3 + num2);
						if (w.Segments > 0)
						{
							int segments = w.Segments;
							float num5 = (float)rectangle.Height / (float)segments;
							float num6 = Math.Max(1f, num5 * 0.22f);
							int num7 = Math.Max(1, (int)Math.Round(num4 * (float)segments));
							for (int l = 0; l < num7; l++)
							{
								float y = (float)rectangle.Bottom - (float)(l + 1) * num5 + num6 / 2f;
								action(arg, new RectangleF(x, y, num3, num5 - num6), w.Radius);
							}
						}
						else
						{
							float num8 = Math.Max(2f, num4 * (float)rectangle.Height);
							action(arg, new RectangleF(x, (float)rectangle.Bottom - num8, num3, num8), w.Radius);
						}
					}
				}
				break;
			}
			}
			int num46;
			switch (text)
			{
			default:
				num46 = ((text == "lines") ? 1 : 0);
				break;
			case "led":
			case "cover":
			case "glass":
			case "rainbow":
				num46 = 1;
				break;
			}
			bool flag = (byte)num46 != 0;
			if (Has(w, "peak") && flag)
			{
				string key = w.X + "," + w.Y + "," + w.W + "," + w.H + "," + j;
				if (!_peaks.TryGetValue(key, out var value) || value.Length != j)
				{
					value = new float[j];
					_peaks[key] = value;
				}
				DateTime utcNow = DateTime.UtcNow;
				float num47 = (float)Math.Min(0.5, (utcNow - _peakAt).TotalSeconds);
				_peakAt = utcNow;
				using (SolidBrush brush7 = new SolidBrush(color3))
				{
					for (int num48 = 0; num48 < j; num48++)
					{
						float val = func(num48);
						value[num48] = Math.Max(val, value[num48] - num47 * 0.45f);
						if (!(value[num48] <= 0.02f))
						{
							float x4 = (float)rectangle.X + (float)num48 * (num3 + num2);
							float val2 = (float)rectangle.Bottom - value[num48] * (float)rectangle.Height - 4f;
							g.FillRectangle(brush7, x4, Math.Max(rectangle.Y, val2), num3, 3f);
						}
					}
				}
			}
			g.SmoothingMode = smoothingMode;
		}

		private static double[] Series(Snapshot s, string key, int points)
		{
			if (string.IsNullOrEmpty(key))
			{
				return null;
			}
			if (!s.History.TryGetValue(key, out var value))
			{
				return null;
			}
			points = Math.Max(2, Math.Min(points, value.Length));
			double[] array = new double[points];
			Array.Copy(value, value.Length - points, array, 0, points);
			return array;
		}

		private void Plot(Graphics g, Rectangle r, double[] d, double min, double max, Color c, bool fill)
		{
			List<PointF> list = new List<PointF>();
			for (int i = 0; i < d.Length; i++)
			{
				if (!double.IsNaN(d[i]))
				{
					float x = (float)r.X + (float)i / (float)(d.Length - 1) * (float)r.Width;
					float y = (float)r.Bottom - (float)Clamp((d[i] - min) / (max - min)) * (float)(r.Height - 2) - 1f;
					list.Add(new PointF(x, y));
				}
			}
			if (list.Count < 2)
			{
				return;
			}
			if (fill)
			{
				List<PointF> list2 = new List<PointF>(list);
				list2.Add(new PointF(list[list.Count - 1].X, r.Bottom));
				list2.Add(new PointF(list[0].X, r.Bottom));
				List<PointF> list3 = list2;
				using (LinearGradientBrush brush = new LinearGradientBrush(r, Color.FromArgb(110, c), Color.FromArgb(0, c), LinearGradientMode.Vertical))
				{
					g.FillPolygon(brush, list3.ToArray());
				}
			}
			Pen pen = new Pen(c, 2f);
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				g.DrawLines(pen2, list.ToArray());
			}
		}

		private static double Clamp(double v)
		{
			return (!double.IsNaN(v)) ? Math.Max(0.0, Math.Min(1.0, v)) : 0.0;
		}

		private static GraphicsPath Rounded(Rectangle r, int radius)
		{
			GraphicsPath graphicsPath = new GraphicsPath();
			if (radius <= 0 || r.Width <= 0 || r.Height <= 0)
			{
				graphicsPath.AddRectangle(r);
				return graphicsPath;
			}
			int num = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
			if (num < 2)
			{
				graphicsPath.AddRectangle(r);
				return graphicsPath;
			}
			graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
			graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}

		private static void EnsurePrivateFonts()
		{
			lock (FontLock)
			{
				if (_privateByName != null)
				{
					return;
				}
				_privateByName = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
				try
				{
					if (!Directory.Exists(AppPaths.Fonts))
					{
						return;
					}
					_private = new PrivateFontCollection();
					string[] files = Directory.GetFiles(AppPaths.Fonts);
					foreach (string text in files)
					{
						string text2 = Path.GetExtension(text).ToLowerInvariant();
						if (!(text2 != ".ttf") || !(text2 != ".otf"))
						{
							try
							{
								_private.AddFontFile(text);
							}
							catch (Exception ex)
							{
								Log.Write("Yazi tipi yuklenemedi: " + text + " - " + ex.Message);
							}
						}
					}
					FontFamily[] families = _private.Families;
					foreach (FontFamily fontFamily in families)
					{
						_privateByName[fontFamily.Name] = fontFamily;
					}
				}
				catch (Exception ex2)
				{
					Log.Write("Yazi tipleri okunamadi: " + ex2.Message);
				}
			}
		}

		public static void ReloadPrivateFonts()
		{
			lock (FontLock)
			{
				_privateByName = null;
			}
		}

		public static IEnumerable<string> PrivateFontNames()
		{
			EnsurePrivateFonts();
			lock (FontLock)
			{
				return new List<string>(_privateByName.Keys);
			}
		}

		private Font GetFont(string family, float size, bool bold)
		{
			if (size <= 0f)
			{
				size = 12f;
			}
			string key = family + "|" + size + "|" + bold;
			if (_fonts.TryGetValue(key, out var value))
			{
				return value;
			}
			FontStyle style = (bold ? FontStyle.Bold : FontStyle.Regular);
			FontFamily value2 = null;
			EnsurePrivateFonts();
			if (!string.IsNullOrEmpty(family))
			{
				lock (FontLock)
				{
					_privateByName.TryGetValue(family, out value2);
				}
				if (value2 == null)
				{
					try
					{
						value2 = new FontFamily(family);
					}
					catch
					{
						value2 = null;
					}
				}
				if (value2 == null && family.StartsWith("Segoe UI", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						value2 = new FontFamily("Segoe UI");
					}
					catch
					{
						value2 = null;
					}
				}
			}
			if (value2 == null)
			{
				if (_fallbackFamily == null)
				{
					_fallbackFamily = FontFamily.GenericSansSerif.Name;
				}
				value2 = new FontFamily(_fallbackFamily);
			}
			if (!value2.IsStyleAvailable(style))
			{
				if (value2.IsStyleAvailable(FontStyle.Regular))
				{
					style = FontStyle.Regular;
				}
				else if (value2.IsStyleAvailable(FontStyle.Bold))
				{
					style = FontStyle.Bold;
				}
				else if (value2.IsStyleAvailable(FontStyle.Italic))
				{
					style = FontStyle.Italic;
				}
			}
			try
			{
				value = new Font(value2, size, style, GraphicsUnit.Pixel);
			}
			catch
			{
				value = new Font(FontFamily.GenericSansSerif, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
			}
			_fonts[key] = value;
			return value;
		}

		public static bool IsMostlyOpaque(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return false;
			}
			lock (_opaque)
			{
				if (_opaque.TryGetValue(path, out var value))
				{
					return value;
				}
				value = true;
				try
				{
					string path2 = ThemeStore.Resolve(path);
					using (MemoryStream stream = new MemoryStream(File.ReadAllBytes(path2)))
					{
						using (Bitmap bitmap = new Bitmap(Image.FromStream(stream)))
						{
							if (!Image.IsAlphaPixelFormat(bitmap.PixelFormat))
							{
								value = true;
							}
							else
							{
								int num = 0;
								int num2 = 0;
								int num3 = Math.Max(1, bitmap.Width / 80);
								int num4 = Math.Max(1, bitmap.Height / 50);
								for (int i = 0; i < bitmap.Height; i += num4)
								{
									for (int j = 0; j < bitmap.Width; j += num3)
									{
										num++;
										if (bitmap.GetPixel(j, i).A < 200)
										{
											num2++;
										}
									}
								}
								value = num == 0 || num2 * 100 / num < 10;
							}
						}
					}
				}
				catch
				{
					value = true;
				}
				_opaque[path] = value;
				return value;
			}
		}

		private Image LoadImage(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return null;
			}
			if (_images.TryGetValue(path, out var value))
			{
				return value;
			}
			try
			{
				string path2 = ThemeStore.Resolve(path);
				using (MemoryStream stream = new MemoryStream(File.ReadAllBytes(path2)))
				{
					value = new Bitmap(Image.FromStream(stream));
				}
			}
			catch (Exception ex)
			{
				Log.Write("Resim yuklenemedi: " + path + " - " + ex.Message);
				value = null;
			}
			_images[path] = value;
			return value;
		}

		public void ClearCache()
		{
			_anim.Clear();
			_peaks.Clear();
			if (_coverBmp != null)
			{
				_coverBmp.Dispose();
				_coverBmp = null;
			}
			_coverKey = null;
			_covTop = (_covBot = null);
			if (_ambBmp != null)
			{
				_ambBmp.Dispose();
				_ambBmp = null;
			}
			_ambKey = null;
			foreach (Image value in _images.Values)
			{
				value?.Dispose();
			}
			_images.Clear();
		}

		private static Color Blend(Color a, Color b, double t)
		{
			return Color.FromArgb(255, (int)((double)(int)a.R + (double)(b.R - a.R) * t), (int)((double)(int)a.G + (double)(b.G - a.G) * t), (int)((double)(int)a.B + (double)(b.B - a.B) * t));
		}

		public static Color ParseColor(string s, Color fallback)
		{
			if (string.IsNullOrEmpty(s))
			{
				return fallback;
			}
			try
			{
				s = s.Trim();
				if (s.StartsWith("accent", StringComparison.OrdinalIgnoreCase))
				{
					Color color = ParseColor(Accent ?? "#FFD600", Color.Gold);
					if (s.EndsWith(".deep", StringComparison.OrdinalIgnoreCase))
					{
						return Blend(color, Color.FromArgb(255, 120, 40, 0), 0.38);
					}
					if (s.EndsWith(".soft", StringComparison.OrdinalIgnoreCase))
					{
						return Blend(color, Color.White, 0.45);
					}
					if (s.EndsWith(".dim", StringComparison.OrdinalIgnoreCase))
					{
						return Color.FromArgb(56, color);
					}
					return color;
				}
				if (s.StartsWith("#"))
				{
					string text = s.Substring(1);
					if (text.Length == 6)
					{
						return Color.FromArgb(255, Convert.ToInt32(text.Substring(0, 2), 16), Convert.ToInt32(text.Substring(2, 2), 16), Convert.ToInt32(text.Substring(4, 2), 16));
					}
					if (text.Length == 8)
					{
						return Color.FromArgb(Convert.ToInt32(text.Substring(0, 2), 16), Convert.ToInt32(text.Substring(2, 2), 16), Convert.ToInt32(text.Substring(4, 2), 16), Convert.ToInt32(text.Substring(6, 2), 16));
					}
				}
				Color color2 = Color.FromName(s);
				return (!color2.IsKnownColor && color2.A <= 0) ? fallback : color2;
			}
			catch
			{
				return fallback;
			}
		}

		public static string ToHex(Color c)
		{
			return (c.A != byte.MaxValue) ? $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.R:X2}{c.G:X2}{c.B:X2}";
		}

		public void Dispose()
		{
			foreach (Font value in _fonts.Values)
			{
				value.Dispose();
			}
			_fonts.Clear();
			ClearCache();
		}
	}
}
