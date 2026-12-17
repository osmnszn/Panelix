using System;
using System.Collections.Generic;
using System.IO;

namespace Panelix.Theming
{
	public static class DefaultThemes
	{
		private const string Bg = "#000000";

		private const string Card = "#2A2A2F";

		private const string CardLine = "#3D3D44";

		private const string Track = "#3D3D44";

		private const string Lbl = "#8E8E93";

		private const string Val = "#F5F5F7";

		private const string A = "accent";

		private const string AD = "accent.deep";

		private const string AS = "accent.soft";

		private const string Warn = "#FF9F0A";

		private const string Crit = "#FF453A";

		private const string FontName = "Segoe UI Variable Display";

		private const int Version = 28;

		private static readonly string[] Keys = new string[7] { "full-panel", "big-numbers", "portrait", "music", "clock-weather", "game", "portrait-live" };

		public static int CurrentVersion => Version;

		private static Theme New(string name, string id, int w = 800, int h = 480)
		{
			Theme theme = new Theme();
			theme.Name = name;
			theme.Builtin = id;
			theme.Width = w;
			theme.Height = h;
			theme.Background = "#000000";
			theme.Font = "Segoe UI Variable Display";
			return theme;
		}

		private static Theme Make(string key)
		{
			switch (key)
			{
			case "full-panel":
				return Full();
			case "big-numbers":
				return Big();
			case "portrait":
				return Portrait();
			case "music":
				return Music();
			case "clock-weather":
				return ClockWeather();
			case "game":
				return Game();
			case "portrait-live":
				return PortraitLive();
			default:
				return null;
			}
		}

		private static bool Untouched(string key, string marker)
		{
			try
			{
				string path = ThemeStore.JsonPath(key, "builtin");
				if (!File.Exists(path))
				{
					return true;
				}
				Theme theme = Theme.Load(key);
				if (theme != null && theme.Builtin != null)
				{
					return theme.BuiltinVersion > 0 && File.GetLastWriteTimeUtc(path) <= theme.BuiltinWritten.AddSeconds(5.0);
				}
				string path2 = Path.Combine(AppPaths.Themes, marker);
				if (!File.Exists(path2))
				{
					return false;
				}
				return Math.Abs((File.GetLastWriteTimeUtc(path) - File.GetLastWriteTimeUtc(path2)).TotalSeconds) < 180.0;
			}
			catch
			{
				return false;
			}
		}

		private static void Write(string key)
		{
			Theme theme = Make(key);
			if (theme != null)
			{
				theme.BuiltinVersion = Version;
				theme.BuiltinWritten = DateTime.UtcNow;
				theme.Save(key);
			}
		}

		public static void EnsureWritten()
		{
			AppPaths.EnsureLayout();
			try
			{
				string path = Path.Combine(AppPaths.BuiltinVideos, "Music background.mp4");
				if (!File.Exists(path))
				{
					using (Stream stream = typeof(DefaultThemes).Assembly.GetManifestResourceStream("Panelix.muzik.mp4"))
					{
						if (stream != null)
						{
							using (FileStream destination = File.Create(path))
							{
								stream.CopyTo(destination);
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("Varsayilan video yazilamadi: " + ex.Message);
			}
			List<string> list = Theme.ListNames();
			string path2 = Path.Combine(AppPaths.Themes, ".builtin-v" + Version);
			if (!File.Exists(path2))
			{
				bool flag = !File.Exists(Path.Combine(AppPaths.Themes, ".builtin"));
				string[] keys = Keys;
				foreach (string text in keys)
				{
					switch (text)
					{
					case "music":
					case "clock-weather":
					case "game":
					case "portrait-live":
						continue;
					}
					bool flag2 = list.Contains(text);
					if (flag || (flag2 && Untouched(text, ".builtin")))
					{
						try
						{
							Write(text);
						}
						catch (Exception ex2)
						{
							Log.Write("Yerlesik tema yazilamadi: " + text + " " + ex2.Message);
						}
					}
				}
				if (flag || !list.Contains("music") || Untouched("music", ".music2"))
				{
					try
					{
						string text2 = ThemeStore.AssetDir("music", "builtin");
						Directory.CreateDirectory(text2);
						using (Stream stream2 = typeof(DefaultThemes).Assembly.GetManifestResourceStream("Panelix.tasiyici.mp4"))
						{
							using (FileStream destination2 = File.Create(Path.Combine(text2, "video.mp4")))
							{
								stream2?.CopyTo(destination2);
							}
						}
						Write("music");
					}
					catch (Exception ex3)
					{
						Log.Write("Muzik temasi yazilamadi: " + ex3.Message);
					}
				}
				string[] array = new string[3] { "clock-weather", "game", "portrait-live" };
				foreach (string text3 in array)
				{
					string path3 = Path.Combine(AppPaths.Themes, ".yazildi-" + text3);
					bool flag3 = list.Contains(text3);
					if (!flag && !((!flag3) ? (!File.Exists(path3)) : Untouched(text3, ".builtin")))
					{
						continue;
					}
					try
					{
						string text4 = ThemeStore.AssetDir(text3, "builtin");
						Directory.CreateDirectory(text4);
						using (Stream stream3 = typeof(DefaultThemes).Assembly.GetManifestResourceStream("Panelix.tasiyici.mp4"))
						{
							using (FileStream destination3 = File.Create(Path.Combine(text4, "video.mp4")))
							{
								stream3?.CopyTo(destination3);
							}
						}
						Write(text3);
						try
						{
							File.WriteAllText(path3, text3);
						}
						catch
						{
						}
					}
					catch (Exception ex4)
					{
						Log.Write("Hareketli tema yazilamadi: " + text3 + " " + ex4.Message);
					}
				}
				try
				{
					if (list.Contains("weather") && Untouched("weather", ".builtin"))
					{
						string path4 = ThemeStore.JsonPath("weather", "builtin");
						if (File.Exists(path4))
						{
							File.Delete(path4);
						}
						Log.Write("Hava durumu temasi Saat ve hava ile birlestirildi; eski dosya kaldirildi");
					}
				}
				catch (Exception ex5)
				{
					Log.Write("Eski hava durumu temasi kaldirilamadi: " + ex5.Message);
				}
				string[] array2 = new string[4] { "music", "clock-weather", "game", "portrait-live" };
				foreach (string key in array2)
				{
					try
					{
						string text5 = Path.Combine(ThemeStore.AssetDir(key, "builtin"), "video.mp4");
						if (!File.Exists(text5) || new FileInfo(text5).Length != 11302)
						{
							continue;
						}
						using (Stream stream4 = typeof(DefaultThemes).Assembly.GetManifestResourceStream("Panelix.tasiyici.mp4"))
						{
							using (FileStream destination4 = File.Create(text5))
							{
								stream4?.CopyTo(destination4);
							}
						}
					}
					catch
					{
					}
				}
				WriteEmbedded(list, flag);
				try
				{
					File.WriteAllText(Path.Combine(AppPaths.Themes, ".builtin"), "Yerlesik temalar olusturuldu.");
					File.WriteAllText(path2, "Yerlesik temalar (surum " + Version + ") yazildi; degistirilmeyenler guncellendi.");
				}
				catch
				{
				}
				Log.Write("Yerlesik temalar surum " + Version + " olarak denetlendi");
			}
			else if (list.Count == 0)
			{
				Write("full-panel");
			}
		}

		/// <summary>
		/// Exe'ye gomulu hazir temalar (Plak, Retro Donanim): JSON ve resim/video dosyalari kaynak olarak gelir.
		/// Ilk kurulumda, eksikse ya da kullanici degistirmediyse yazilir; kullanicinin degistirdigine dokunulmaz.
		/// </summary>
		private static readonly string[][] Embedded = new string[3][]
		{
			new string[2] { "vinyl", "video.mp4" },
			new string[11] { "retro", "video.mp4", "cpu.png", "gpu.png", "ram.png", "guc.png", "fan.png", "cpu-glow.png", "gpu-glow.png", "ram-glow.png", "guc-glow.png" },
			new string[11] { "retro-shortcut", "video.mp4", "cpu.png", "gpu.png", "ram.png", "guc.png", "fan.png", "cpu-glow.png", "gpu-glow.png", "ram-glow.png", "guc-glow.png" }
		};

		private static void WriteEmbedded(List<string> list, bool first)
		{
			System.Reflection.Assembly asm = typeof(DefaultThemes).Assembly;
			foreach (string[] item in Embedded)
			{
				string key = item[0];
				if (!first && list.Contains(key) && !Untouched(key, ".builtin"))
				{
					continue;
				}
				try
				{
					string json;
					using (Stream stream = asm.GetManifestResourceStream("Panelix.Themes." + key + ".json"))
					{
						if (stream == null)
						{
							continue;
						}
						using (StreamReader reader = new StreamReader(stream, System.Text.Encoding.UTF8))
						{
							json = reader.ReadToEnd();
						}
					}
					string dir = ThemeStore.AssetDir(key, "builtin");
					Directory.CreateDirectory(dir);
					// Iki Retro temasi ayni resimleri kullanir: kaynakta "retro." onekiyle bir kez durur
					string prefix = key.StartsWith("retro") ? "retro" : key;
					for (int i = 1; i < item.Length; i++)
					{
						// Retro temalari siyah tasiyici videoyu kullanir (hareketli tema yolu: ekranin oynaticisi + ust katman)
						string res = (prefix == "retro" && item[i] == "video.mp4") ? "Panelix.tasiyici.mp4" : ("Panelix.Themes." + prefix + "." + item[i]);
						using (Stream stream2 = asm.GetManifestResourceStream(res))
						{
							if (stream2 == null)
							{
								continue;
							}
							using (FileStream destination = File.Create(Path.Combine(dir, item[i])))
							{
								stream2.CopyTo(destination);
							}
						}
					}
					Theme theme = Theme.FromJson(json);
					theme.Builtin = key;
					theme.BuiltinVersion = Version;
					theme.BuiltinWritten = DateTime.UtcNow;
					theme.Save(key);
				}
				catch (Exception ex)
				{
					Log.Write("Gomulu tema yazilamadi: " + key + " " + ex.Message);
				}
			}
		}

		public static bool IsBuiltin(Theme t)
		{
			return t != null && !string.IsNullOrEmpty(t.Builtin);
		}

		public static bool Fits(Theme t, int screenW, int screenH)
		{
			if (t == null || screenW <= 0 || screenH <= 0)
			{
				return true;
			}
			return Math.Max(t.Width, t.Height) == Math.Max(screenW, screenH) && Math.Min(t.Width, t.Height) == Math.Min(screenW, screenH);
		}

		public static Theme Music()
		{
			Theme theme = New("Müzik", "music");
			theme.BackgroundVideo = "music.files/video.mp4";
			List<Widget> widgets = theme.Widgets;
			widgets.Add(new Widget
			{
				Type = "cover",
				X = 0,
				Y = 0,
				W = 420,
				H = 420,
				Color = "#8E8E93",
				Anim = "fade",
				Name = "Albüm kapağı"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "time",
				X = 560,
				Y = 16,
				W = 212,
				H = 48,
				Size = 38f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "right",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "date.long",
				X = 560,
				Y = 64,
				W = 212,
				H = 22,
				Size = 15f,
				Color = "#8E8E93",
				Align = "right"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "music.player",
				X = 560,
				Y = 86,
				W = 212,
				H = 20,
				Size = 13f,
				Color = "accent",
				Align = "right"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				X = 344,
				Y = 118,
				W = 20,
				H = 20,
				Text = "●",
				Size = 11f,
				Color = "accent",
				Anim = "breathe",
				Name = "Çalıyor"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				X = 362,
				Y = 118,
				W = 300,
				H = 20,
				Text = "Şimdi çalıyor",
				Size = 13f,
				Bold = true,
				Color = "accent"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "music.title",
				X = 344,
				Y = 138,
				W = 428,
				H = 52,
				Size = 34f,
				Bold = true,
				Color = "#F5F5F7",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "music.artist",
				X = 344,
				Y = 190,
				W = 428,
				H = 30,
				Size = 20f,
				Color = "#8E8E93",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "spectrum",
				X = 28,
				Y = 264,
				W = 744,
				H = 120,
				Points = 24,
				Segments = 8,
				Gap = 0.45,
				Radius = 2,
				Color = "accent.deep",
				Color2 = "accent"
			});
			string[][] array = new string[4][]
			{
				new string[2] { "İşlemci", "cpu.temp" },
				new string[2] { "Ekran kartı", "gpu.temp" },
				new string[2] { "İşlemci yükü", "cpu.load" },
				new string[2] { "Bellek", "ram.load" }
			};
			for (int i = 0; i < array.Length; i++)
			{
				int num = 28 + i * 189;
				widgets.Add(new Widget
				{
					Type = "rect",
					X = num,
					Y = 400,
					W = 177,
					H = 60,
					Radius = 16,
					Back = "#2A2A2F",
					Border = "#3D3D44",
					Thickness = 1
				});
				widgets.Add(new Widget
				{
					Type = "text",
					X = num + 14,
					Y = 408,
					W = 150,
					H = 20,
					Text = array[i][0],
					Size = 12f,
					Color = "#8E8E93"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = array[i][1],
					X = num + 14,
					Y = 426,
					W = 150,
					H = 28,
					Size = 20f,
					Bold = true,
					Color = "#F5F5F7",
					Anim = "ease"
				});
			}
			return theme;
		}

		private static Widget Box(int x, int y, int w, int h, int radius = 16)
		{
			Widget widget = new Widget();
			widget.Type = "rect";
			widget.X = x;
			widget.Y = y;
			widget.W = w;
			widget.H = h;
			widget.Radius = radius;
			widget.Back = "#2A2A2F";
			widget.Border = "#3D3D44";
			widget.Thickness = 1;
			return widget;
		}

		private static void CardBox(List<Widget> l, int x, int y, int w, int h, string title, string subKey)
		{
			l.Add(Box(x, y, w, h));
			l.Add(new Widget
			{
				Type = "text",
				X = x + 18,
				Y = y + 12,
				W = w - 36,
				H = 22,
				Text = title,
				Size = 16f,
				Bold = true,
				Color = "#F5F5F7"
			});
			if (subKey != null)
			{
				l.Add(new Widget
				{
					Type = "value",
					Key = subKey,
					X = x + 18,
					Y = y + 34,
					W = w - 36,
					H = 18,
					Size = 12f,
					Color = "#8E8E93"
				});
			}
		}

		private static void Row(List<Widget> l, int x, int y, int w, string label, string key, string format, double? warn, double? crit)
		{
			l.Add(new Widget
			{
				Type = "text",
				X = x,
				Y = y,
				W = w,
				H = 22,
				Text = label,
				Size = 14f,
				Color = "#8E8E93"
			});
			l.Add(new Widget
			{
				Type = "value",
				Key = key,
				X = x,
				Y = y,
				W = w,
				H = 22,
				Size = 15f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "right",
				Format = format,
				Warn = warn,
				Crit = crit,
				WarnColor = "#FF9F0A",
				CritColor = "#FF453A"
			});
		}

		private static Widget Ring(string key, int x, int y, int d, int th, float size, double? warn, double? crit)
		{
			Widget widget = new Widget();
			widget.Type = "ring";
			widget.Key = key;
			widget.X = x;
			widget.Y = y;
			widget.W = d;
			widget.H = d;
			widget.Thickness = th;
			widget.Size = size;
			widget.Color = "accent";
			widget.Color2 = "accent.soft";
			widget.Back = "#3D3D44";
			widget.Warn = warn;
			widget.Crit = crit;
			widget.WarnColor = "#FF9F0A";
			widget.CritColor = "#FF453A";
			return widget;
		}

		private static Widget Bar(string key, int x, int y, int w, double? warn, double? crit)
		{
			Widget widget = new Widget();
			widget.Type = "bar";
			widget.Key = key;
			widget.X = x;
			widget.Y = y;
			widget.W = w;
			widget.H = 8;
			widget.Radius = 4;
			widget.Color = "accent";
			widget.Color2 = "accent.soft";
			widget.Back = "#3D3D44";
			widget.Warn = warn;
			widget.Crit = crit;
			widget.WarnColor = "#FF9F0A";
			widget.CritColor = "#FF453A";
			return widget;
		}

		private static Widget Big(string key, int x, int y, int w, int h, float size, string format, string align = "left")
		{
			Widget widget = new Widget();
			widget.Type = "value";
			widget.Key = key;
			widget.X = x;
			widget.Y = y;
			widget.W = w;
			widget.H = h;
			widget.Size = size;
			widget.Bold = true;
			widget.Color = "#F5F5F7";
			widget.Format = format;
			widget.Align = align;
			widget.WarnColor = "#FF9F0A";
			widget.CritColor = "#FF453A";
			return widget;
		}

		private static Widget Lab(string text, int x, int y, int w, float size = 13f, string align = "left")
		{
			Widget widget = new Widget();
			widget.Type = "text";
			widget.X = x;
			widget.Y = y;
			widget.W = w;
			widget.H = (int)(size * 1.5f);
			widget.Text = text;
			widget.Size = size;
			widget.Color = "#8E8E93";
			widget.Align = align;
			return widget;
		}

		private static Widget Icon(string codeKey, string dayKey, int x, int y, int d)
		{
			Widget widget = new Widget();
			widget.Type = "weather";
			widget.Key = codeKey;
			widget.Key2 = dayKey;
			widget.X = x;
			widget.Y = y;
			widget.W = d;
			widget.H = d;
			widget.Color = "#FFD60A";
			return widget;
		}

		public static Theme Full()
		{
			Theme theme = New("Tam panel", "full-panel");
			List<Widget> widgets = theme.Widgets;
			widgets.Add(Big("time", 22, 10, 150, 54, 46f, null));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "date.long",
				X = 176,
				Y = 16,
				W = 220,
				H = 22,
				Size = 16f,
				Color = "#F5F5F7"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "day",
				X = 176,
				Y = 38,
				W = 220,
				H = 20,
				Size = 14f,
				Color = "#8E8E93"
			});
			widgets.Add(Lab("FPS", 420, 14, 120));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "fps",
				X = 420,
				Y = 32,
				W = 120,
				H = 30,
				Size = 26f,
				Bold = true,
				Color = "accent",
				Format = "{0:0}"
			});
			widgets.Add(Icon("weather.code", "weather.isday", 590, 12, 48));
			widgets.Add(Big("weather.temp", 644, 12, 136, 30, 26f, "{0:0}°", "right"));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.desc",
				X = 600,
				Y = 42,
				W = 180,
				H = 18,
				Size = 13f,
				Color = "#8E8E93",
				Align = "right"
			});
			int num = 76;
			int h = 200;
			int num2 = 376;
			string[][] array = new string[2][]
			{
				new string[9] { "İşlemci", "cpu.load", "cpu.model", "cpu.temp", "cpu.clock", "cpu.power", "cpu.fan", "cpu.voltage", "Voltaj" },
				new string[9] { "Ekran kartı", "gpu.load", "gpu.model", "gpu.temp", "gpu.clock", "gpu.power", "gpu.fan", "gpu.vram.used", "VRAM" }
			};
			for (int i = 0; i < 2; i++)
			{
				string[] array2 = array[i];
				int num3 = 16 + i * (num2 + 16);
				CardBox(widgets, num3, num, num2, h, array2[0], array2[2]);
				widgets.Add(Ring(array2[1], num3 + 18, num + 66, 116, 12, 34f, 90.0, 97.0));
				int x = num3 + 152;
				int w = num2 - 170;
				int num4 = num + 64;
				Row(widgets, x, num4, w, "Sıcaklık", array2[3], null, 80.0, 90.0);
				Row(widgets, x, num4 + 24, w, "Frekans", array2[4], null, null, null);
				Row(widgets, x, num4 + 48, w, "Güç", array2[5], null, null, null);
				Row(widgets, x, num4 + 72, w, "Fan", array2[6], null, null, null);
				Row(widgets, x, num4 + 96, w, array2[8], array2[7], (i != 1) ? null : "{0:0.0} GB", null, null);
			}
			num = 290;
			h = 174;
			num2 = 245;
			int num5 = 16;
			CardBox(widgets, num5, num, num2, h, "Bellek", null);
			widgets.Add(Big("ram.load", num5 + 18, num + 40, 110, 46, 40f, "{0:0}%"));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "ram.used",
				X = num5 + 110,
				Y = num + 56,
				W = num2 - 128,
				H = 22,
				Size = 14f,
				Color = "#8E8E93",
				Align = "right",
				Format = "{0:0.0} GB"
			});
			widgets.Add(Bar("ram.load", num5 + 18, num + 96, num2 - 36, 85.0, 95.0));
			Row(widgets, num5 + 18, num + 114, num2 - 36, "Boş", "ram.free", "{0:0.0} GB", null, null);
			Row(widgets, num5 + 18, num + 138, num2 - 36, "Hız", "ram.speed", "{0:0} MT/s", null, null);
			num5 = 277;
			CardBox(widgets, num5, num, num2, h, "Disk", null);
			widgets.Add(Big("disk.temp", num5 + 18, num + 40, 110, 46, 40f, "{0:0}°"));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "drive.used.pct",
				X = num5 + 110,
				Y = num + 56,
				W = num2 - 128,
				H = 22,
				Size = 14f,
				Color = "#8E8E93",
				Align = "right",
				Format = "C: %{0:0} dolu"
			});
			widgets.Add(Bar("drive.used.pct", num5 + 18, num + 96, num2 - 36, 90.0, 97.0));
			Row(widgets, num5 + 18, num + 114, num2 - 36, "Okuma", "disk.read", null, null, null);
			Row(widgets, num5 + 18, num + 138, num2 - 36, "Yazma", "disk.write", null, null, null);
			num5 = 538;
			CardBox(widgets, num5, num, num2, h, "Ağ", null);
			widgets.Add(new Widget
			{
				Type = "text",
				X = num5 + 18,
				Y = num + 44,
				W = 22,
				H = 32,
				Text = "↓",
				Size = 24f,
				Bold = true,
				Color = "accent"
			});
			widgets.Add(Big("net.down", num5 + 42, num + 44, num2 - 60, 32, 26f, null));
			widgets.Add(new Widget
			{
				Type = "text",
				X = num5 + 18,
				Y = num + 78,
				W = 22,
				H = 22,
				Text = "↑",
				Size = 17f,
				Bold = true,
				Color = "#8E8E93"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "net.up",
				X = num5 + 42,
				Y = num + 78,
				W = num2 - 60,
				H = 22,
				Size = 16f,
				Color = "#F5F5F7"
			});
			widgets.Add(new Widget
			{
				Type = "chart",
				Key = "net.down",
				Key2 = "net.up",
				X = num5 + 18,
				Y = num + 106,
				W = num2 - 36,
				H = 34,
				Points = 90,
				Color = "accent",
				Color2 = "#8E8E93",
				AutoMax = true
			});
			Row(widgets, num5 + 18, num + 144, num2 - 36, "Ping", "net.ping", null, 60.0, 150.0);
			return theme;
		}

		public static Theme Big()
		{
			Theme theme = New("Büyük rakamlar", "big-numbers");
			List<Widget> widgets = theme.Widgets;
			widgets.Add(Big("time", 0, 8, 800, 58, 48f, null, "center"));
			string[][] array = new string[3][]
			{
				new string[5] { "İşlemci", "cpu.load", "cpu.temp", "sıcaklık", null },
				new string[5] { "Ekran kartı", "gpu.load", "gpu.temp", "sıcaklık", null },
				new string[5] { "Bellek", "ram.load", "ram.used", "kullanılan", "{0:0.0} GB" }
			};
			for (int i = 0; i < array.Length; i++)
			{
				int num = 16 + i * 261;
				int num2 = 76;
				int num3 = 245;
				int h = 388;
				widgets.Add(Box(num, num2, num3, h, 20));
				widgets.Add(new Widget
				{
					Type = "text",
					X = num,
					Y = num2 + 16,
					W = num3,
					H = 26,
					Text = array[i][0],
					Size = 18f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "center"
				});
				widgets.Add(Ring(array[i][1], num + 30, num2 + 54, 185, 16, 58f, 90.0, 97.0));
				Widget widget = Big(array[i][2], num, num2 + 252, num3, 48, 40f, array[i][4], "center");
				if (i < 2)
				{
					widget.Warn = 80.0;
					widget.Crit = 90.0;
				}
				widgets.Add(widget);
				widgets.Add(Lab(array[i][3], num, num2 + 298, num3, 14f, "center"));
				widgets.Add(new Widget
				{
					Type = "chart",
					Key = array[i][1],
					X = num + 20,
					Y = num2 + 324,
					W = num3 - 40,
					H = 48,
					Points = 90,
					Color = "accent",
					Min = 0.0,
					Max = 100.0
				});
			}
			return theme;
		}

		public static Theme Portrait()
		{
			Theme theme = New("Dikey panel", "portrait", 480, 800);
			List<Widget> widgets = theme.Widgets;
			widgets.Add(Big("time", 0, 16, 480, 64, 58f, null, "center"));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "date.long",
				X = 0,
				Y = 84,
				W = 480,
				H = 24,
				Size = 17f,
				Color = "#8E8E93",
				Align = "center"
			});
			int num = 124;
			string[][] array = new string[2][]
			{
				new string[6] { "İşlemci", "cpu.load", "cpu.model", "cpu.temp", "cpu.clock", "cpu.power" },
				new string[6] { "Ekran kartı", "gpu.load", "gpu.model", "gpu.temp", "gpu.clock", "gpu.power" }
			};
			string[][] array2 = array;
			foreach (string[] array3 in array2)
			{
				CardBox(widgets, 16, num, 448, 200, array3[0], array3[2]);
				widgets.Add(Ring(array3[1], 34, num + 64, 120, 12, 36f, 90.0, 97.0));
				Row(widgets, 174, num + 70, 272, "Sıcaklık", array3[3], null, 80.0, 90.0);
				Row(widgets, 174, num + 98, 272, "Frekans", array3[4], null, null, null);
				Row(widgets, 174, num + 126, 272, "Güç", array3[5], null, null, null);
				widgets.Add(new Widget
				{
					Type = "chart",
					Key = array3[1],
					X = 174,
					Y = num + 156,
					W = 272,
					H = 28,
					Points = 60,
					Color = "accent",
					Min = 0.0,
					Max = 100.0
				});
				num += 212;
			}
			CardBox(widgets, 16, num, 448, 120, "Bellek ve ağ", null);
			widgets.Add(Bar("ram.load", 34, num + 46, 412, 85.0, 95.0));
			Row(widgets, 34, num + 62, 412, "Bellek", "ram.used", "{0:0.0} GB", null, null);
			Row(widgets, 34, num + 86, 200, "İndirme", "net.down", null, null, null);
			Row(widgets, 246, num + 86, 200, "Yükleme", "net.up", null, null, null);
			num += 132;
			CardBox(widgets, 16, num, 448, 104, "Disk ve hava", null);
			Row(widgets, 34, num + 44, 200, "Disk", "disk.temp", null, 60.0, 70.0);
			Row(widgets, 34, num + 70, 200, "C: dolu", "drive.used.pct", "%{0:0}", 90.0, 97.0);
			widgets.Add(Icon("weather.code", "weather.isday", 262, num + 46, 40));
			widgets.Add(Big("weather.temp", 310, num + 44, 136, 30, 24f, "{0:0}°", "right"));
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.desc",
				X = 250,
				Y = num + 74,
				W = 196,
				H = 18,
				Size = 12f,
				Color = "#8E8E93",
				Align = "right"
			});
			return theme;
		}

		public static Theme ClockWeather()
		{
			Theme theme = New("Saat ve hava", "clock-weather");
			theme.BackgroundVideo = "clock-weather.files/video.mp4";
			List<Widget> widgets = theme.Widgets;
			Func<int, int, int, int, Widget> func = (int x, int y, int w, int h) => new Widget
			{
				Type = "rect",
				X = x,
				Y = y,
				W = w,
				H = h,
				Radius = 14,
				Back = "#2A2A2F",
				Border = "#3D3D44",
				Thickness = 1
			};
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "time.h",
				X = 14,
				Y = 10,
				W = 170,
				H = 124,
				Size = 120f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Align = "right",
				Anim = "roll",
				Name = "Saat"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				Text = ":",
				X = 180,
				Y = 4,
				W = 40,
				H = 124,
				Size = 120f,
				Font = "Segoe UI Light",
				Color = "accent",
				Align = "center",
				Anim = "breathe",
				Name = "İki nokta"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "time.m",
				X = 216,
				Y = 10,
				W = 200,
				H = 124,
				Size = 120f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Align = "left",
				Anim = "roll",
				Name = "Dakika"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "date.dm",
				X = 34,
				Y = 138,
				W = 400,
				H = 28,
				Size = 20f,
				Color = "#8E8E93",
				Anim = "roll",
				Name = "Tarih"
			});
			string[][] array = new string[4][]
			{
				new string[3] { "İşlemci", "cpu.temp", "{0:0}°" },
				new string[3] { "Ekran kartı", "gpu.temp", "{0:0}°" },
				new string[3] { "Bellek", "ram.load", "%{0:0}" },
				new string[3] { "İndirme", "net.down", "@rate" }
			};
			for (int i = 0; i < 4; i++)
			{
				int x2 = 34 + i * 104;
				widgets.Add(Lab(array[i][0], x2, 170, 100));
				widgets.Add(new Widget
				{
					Type = "value",
					Key = array[i][1],
					X = x2,
					Y = 186,
					W = 104,
					H = 24,
					Size = 18f,
					Color = "#F5F5F7",
					Format = array[i][2],
					Anim = "ease",
					Warn = ((i >= 2) ? null : new double?(80.0)),
					Crit = ((i >= 2) ? null : new double?(90.0)),
					WarnColor = "#FF9F0A",
					CritColor = "#FF453A"
				});
			}
			widgets.Add(new Widget
			{
				Type = "weather",
				Key = "weather.code",
				Key2 = "weather.isday",
				X = 664,
				Y = 14,
				W = 96,
				H = 96,
				Color = "#FFD60A",
				Anim = "float"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.temp",
				X = 470,
				Y = 20,
				W = 190,
				H = 84,
				Size = 76f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Align = "right",
				Format = "{0:0}°",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.desc",
				X = 440,
				Y = 116,
				W = 320,
				H = 28,
				Size = 20f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "right"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.city",
				X = 440,
				Y = 144,
				W = 320,
				H = 22,
				Size = 15f,
				Color = "#8E8E93",
				Align = "right"
			});
			string[][] array2 = new string[3][]
			{
				new string[3] { "Hissedilen", "weather.feels", "{0:0}°" },
				new string[3] { "Nem", "weather.humidity", "%{0:0}" },
				new string[3] { "Rüzgar", "weather.wind", "{0:0} km/s" }
			};
			for (int j = 0; j < 4; j++)
			{
				int num = 22 + j * 192;
				int num2 = 224;
				int num3 = 180;
				widgets.Add(func(num, num2, num3, 62));
				if (j < 3)
				{
					widgets.Add(Lab(array2[j][0], num + 16, num2 + 8, num3 - 32));
					widgets.Add(new Widget
					{
						Type = "value",
						Key = array2[j][1],
						X = num + 16,
						Y = num2 + 26,
						W = num3 - 32,
						H = 30,
						Size = 22f,
						Bold = true,
						Color = "#F5F5F7",
						Format = array2[j][2],
						Anim = "ease"
					});
				}
				else
				{
					widgets.Add(Lab("En yüksek / en düşük", num + 16, num2 + 8, num3 - 32));
					widgets.Add(new Widget
					{
						Type = "value",
						Key = "weather.max",
						X = num + 16,
						Y = num2 + 26,
						W = 70,
						H = 30,
						Size = 22f,
						Bold = true,
						Color = "#F5F5F7",
						Format = "{0:0}°",
						Anim = "ease"
					});
					widgets.Add(new Widget
					{
						Type = "value",
						Key = "weather.min",
						X = num + 84,
						Y = num2 + 26,
						W = 80,
						H = 30,
						Size = 22f,
						Color = "#8E8E93",
						Format = "{0:0}°",
						Anim = "ease"
					});
				}
			}
			int num4 = 300;
			int num5 = 166;
			widgets.Add(func(22, num4, 756, num5));
			for (int k = 1; k <= 6; k++)
			{
				int num6 = 34 + (k - 1) * 76;
				int w2 = 76;
				string text = "weather.h" + k + ".";
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text + "time",
					X = num6,
					Y = num4 + 14,
					W = w2,
					H = 20,
					Size = 14f,
					Color = "#8E8E93",
					Align = "center"
				});
				widgets.Add(new Widget
				{
					Type = "weather",
					Key = text + "code",
					Key2 = text + "isday",
					X = num6 + 16,
					Y = num4 + 42,
					W = 44,
					H = 44,
					Color = "#FFD60A",
					Anim = "float"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text + "temp",
					X = num6,
					Y = num4 + 98,
					W = w2,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "center",
					Format = "{0:0}°",
					Anim = "roll"
				});
			}
			widgets.Add(new Widget
			{
				Type = "rect",
				X = 500,
				Y = num4 + 18,
				W = 1,
				H = num5 - 36,
				Back = "#3D3D44"
			});
			for (int l = 1; l <= 4; l++)
			{
				int num7 = 512 + (l - 1) * 64;
				int w3 = 64;
				string text2 = "weather.d" + l + ".";
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text2 + "day",
					X = num7,
					Y = num4 + 14,
					W = w3,
					H = 20,
					Size = 14f,
					Color = "#8E8E93",
					Align = "center"
				});
				widgets.Add(new Widget
				{
					Type = "weather",
					Key = text2 + "code",
					X = num7 + 12,
					Y = num4 + 42,
					W = 40,
					H = 40,
					Color = "#FFD60A",
					Anim = "float"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text2 + "max",
					X = num7,
					Y = num4 + 94,
					W = w3,
					H = 26,
					Size = 19f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "center",
					Format = "{0:0}°"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text2 + "min",
					X = num7,
					Y = num4 + 120,
					W = w3,
					H = 22,
					Size = 16f,
					Color = "#8E8E93",
					Align = "center",
					Format = "{0:0}°"
				});
			}
			return theme;
		}

		public static Theme PortraitLive()
		{
			Theme theme = New("Dikey canlı", "portrait-live", 480, 800);
			theme.BackgroundVideo = "portrait-live.files/video.mp4";
			List<Widget> widgets = theme.Widgets;
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "time.h",
				X = 0,
				Y = 14,
				W = 214,
				H = 112,
				Size = 104f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Align = "right",
				Anim = "roll",
				Name = "Saat"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				Text = ":",
				X = 208,
				Y = 8,
				W = 64,
				H = 112,
				Size = 104f,
				Font = "Segoe UI Light",
				Color = "accent",
				Align = "center",
				Anim = "breathe",
				Name = "İki nokta"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "time.m",
				X = 266,
				Y = 14,
				W = 214,
				H = 112,
				Size = 104f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Align = "left",
				Anim = "roll",
				Name = "Dakika"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "date.long",
				X = 0,
				Y = 130,
				W = 480,
				H = 28,
				Size = 19f,
				Color = "#8E8E93",
				Align = "center",
				Anim = "roll",
				Name = "Tarih"
			});
			for (int i = 0; i < 2; i++)
			{
				bool flag = i == 1;
				string text = ((!flag) ? "cpu." : "gpu.");
				int num = 16 + i * 232;
				int num2 = 178;
				int num3 = 216;
				int h = 222;
				widgets.Add(Box(num, num2, num3, h, 18));
				widgets.Add(new Widget
				{
					Type = "text",
					X = num + 16,
					Y = num2 + 12,
					W = num3 - 32,
					H = 20,
					Text = ((!flag) ? "İşlemci" : "Ekran kartı"),
					Size = 14f,
					Bold = true,
					Color = "#F5F5F7"
				});
				widgets.Add(new Widget
				{
					Type = "ring",
					Key = text + "load",
					X = num + 46,
					Y = num2 + 42,
					W = 124,
					H = 124,
					Thickness = 10,
					Size = 34f,
					Segments = 30,
					Color = ((!flag) ? "#FFFFFF" : "accent"),
					Back = "#3D3D44",
					Anim = "ease intro tip",
					Warn = 85.0,
					Crit = 95.0,
					WarnColor = "#FF9F0A",
					CritColor = "#FF453A"
				});
				widgets.Add(new Widget
				{
					Type = "text",
					X = num + 16,
					Y = num2 + 178,
					W = 90,
					H = 20,
					Text = "Sıcaklık",
					Size = 13f,
					Color = "#8E8E93"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text + "temp",
					X = num + 96,
					Y = num2 + 172,
					W = num3 - 112,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "right",
					Format = "{0:0}°",
					Anim = "ease",
					Warn = 75.0,
					Crit = 88.0,
					WarnColor = "#FF9F0A",
					CritColor = "#FF453A"
				});
			}
			int num4 = 16;
			int num5 = 416;
			int num6 = 448;
			int h2 = 220;
			widgets.Add(Box(num4, num5, num6, h2, 18));
			widgets.Add(new Widget
			{
				Type = "cover",
				X = num4 + 16,
				Y = num5 + 16,
				W = 96,
				H = 96,
				Radius = 12,
				Color = "#8E8E93",
				Anim = "fade",
				Name = "Albüm kapağı"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				X = num4 + 128,
				Y = num5 + 20,
				W = 20,
				H = 20,
				Text = "●",
				Size = 10f,
				Color = "accent",
				Anim = "breathe",
				Name = "Çalıyor"
			});
			widgets.Add(new Widget
			{
				Type = "text",
				X = num4 + 144,
				Y = num5 + 20,
				W = 280,
				H = 20,
				Text = "Şimdi çalıyor",
				Size = 13f,
				Bold = true,
				Color = "accent"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "music.title",
				X = num4 + 128,
				Y = num5 + 42,
				W = num6 - 144,
				H = 36,
				Size = 24f,
				Bold = true,
				Color = "#F5F5F7",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "music.artist",
				X = num4 + 128,
				Y = num5 + 80,
				W = num6 - 144,
				H = 26,
				Size = 17f,
				Color = "#8E8E93",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "spectrum",
				X = num4 + 16,
				Y = num5 + 128,
				W = num6 - 32,
				H = 76,
				Points = 16,
				Segments = 6,
				Gap = 0.45,
				Radius = 2,
				Color = "accent.deep",
				Color2 = "accent"
			});
			int num7 = 16;
			int num8 = 652;
			int w = 448;
			int num9 = 132;
			widgets.Add(Box(num7, num8, w, num9, 18));
			widgets.Add(new Widget
			{
				Type = "weather",
				Key = "weather.code",
				Key2 = "weather.isday",
				X = num7 + 14,
				Y = num8 + 22,
				W = 72,
				H = 72,
				Color = "#FFD60A",
				Anim = "float"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.temp",
				X = num7 + 92,
				Y = num8 + 14,
				W = 110,
				H = 60,
				Size = 48f,
				Font = "Segoe UI Light",
				Color = "#F5F5F7",
				Format = "{0:0}°",
				Anim = "roll"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.desc",
				X = num7 + 94,
				Y = num8 + 74,
				W = 150,
				H = 22,
				Size = 14f,
				Bold = true,
				Color = "#F5F5F7"
			});
			widgets.Add(new Widget
			{
				Type = "value",
				Key = "weather.city",
				X = num7 + 94,
				Y = num8 + 96,
				W = 150,
				H = 20,
				Size = 12f,
				Color = "#8E8E93"
			});
			widgets.Add(new Widget
			{
				Type = "rect",
				X = num7 + 252,
				Y = num8 + 18,
				W = 1,
				H = num9 - 36,
				Back = "#3D3D44"
			});
			for (int j = 1; j <= 3; j++)
			{
				int num10 = num7 + 258 + (j - 1) * 62;
				int w2 = 62;
				string text2 = "weather.h" + j + ".";
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text2 + "time",
					X = num10,
					Y = num8 + 14,
					W = w2,
					H = 18,
					Size = 12f,
					Color = "#8E8E93",
					Align = "center"
				});
				widgets.Add(new Widget
				{
					Type = "weather",
					Key = text2 + "code",
					Key2 = text2 + "isday",
					X = num10 + 13,
					Y = num8 + 38,
					W = 36,
					H = 36,
					Color = "#FFD60A",
					Anim = "float"
				});
				widgets.Add(new Widget
				{
					Type = "value",
					Key = text2 + "temp",
					X = num10,
					Y = num8 + 84,
					W = w2,
					H = 26,
					Size = 18f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "center",
					Format = "{0:0}°",
					Anim = "roll"
				});
			}
			return theme;
		}

		public static Theme Game()
		{
			Theme theme = New("Oyun", "game");
			theme.Background = "#000000";
			theme.BackgroundVideo = "game.files/video.mp4";
			List<Widget> i = theme.Widgets;
			Action<int, bool> action = delegate(int x, bool gpu)
			{
				string text = ((!gpu) ? "cpu." : "gpu.");
				string color = ((!gpu) ? "#FFFFFF" : "accent");
				i.Add(new Widget
				{
					Type = "rect",
					X = x,
					Y = 18,
					W = 236,
					H = 444,
					Radius = 18,
					Back = "#2A2A2F",
					Key = text + "temp",
					Warn = 70.0,
					WarnColor = "#FF9F0A",
					CritColor = "#FF453A",
					Crit = 85.0,
					Anim = "runborder"
				});
				i.Add(new Widget
				{
					Type = "value",
					Key = text + "brand",
					Text = ((!gpu) ? "İŞLEMCİ · " : "EKRAN KARTI · "),
					X = x + 20,
					Y = 28,
					W = 196,
					H = 20,
					Size = 13f,
					Color = "#8E8E93",
					Fit = true,
					Name = "Marka"
				});
				i.Add(new Widget
				{
					Type = "value",
					Key = text + "model.short",
					X = x + 20,
					Y = 48,
					W = 196,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Fit = true,
					Name = "Model"
				});
				i.Add(new Widget
				{
					Type = "ring",
					Key = text + "load",
					X = x + 52,
					Y = 92,
					W = 132,
					H = 132,
					Thickness = 11,
					Size = 44f,
					Segments = 34,
					Color = color,
					Back = "#3D3D44",
					Anim = "ease intro tip"
				});
				int num2 = 240;
				i.Add(new Widget
				{
					Type = "rect",
					X = x + 20,
					Y = num2 - 6,
					W = 196,
					H = 1,
					Back = "#3D3D44"
				});
				i.Add(Lab("Sıcaklık", x + 20, num2 + 4, 90, 16f));
				if (gpu)
				{
					i.Add(new Widget
					{
						Type = "fan",
						Key = "gpu.fan",
						Key2 = "gpu.temp",
						X = x + 92,
						Y = num2 + 6,
						W = 18,
						H = 18,
						Color = "#8E8E93",
						Back = "#2A2A2F",
						Warn = 70.0,
						Crit = 85.0,
						WarnColor = "#FF9F0A",
						CritColor = "#FF453A",
						Name = "Fan"
					});
				}
				i.Add(new Widget
				{
					Type = "value",
					Key = text + "temp",
					X = x + 96,
					Y = num2,
					W = 120,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "right",
					Format = "{0:0} °C",
					Warn = 70.0,
					Crit = 85.0,
					WarnColor = "#FF9F0A",
					CritColor = "#FF453A"
				});
				num2 += 42;
				i.Add(new Widget
				{
					Type = "rect",
					X = x + 20,
					Y = num2 - 6,
					W = 196,
					H = 1,
					Back = "#3D3D44"
				});
				i.Add(Lab("Frekans", x + 20, num2 + 4, 90, 16f));
				i.Add(new Widget
				{
					Type = "value",
					Key = text + "clock",
					X = x + 96,
					Y = num2,
					W = 120,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "right",
					Format = "{0:0} MHz"
				});
				num2 += 42;
				i.Add(new Widget
				{
					Type = "rect",
					X = x + 20,
					Y = num2 - 6,
					W = 196,
					H = 1,
					Back = "#3D3D44"
				});
				i.Add(Lab("Güç", x + 20, num2 + 4, 90, 16f));
				i.Add(new Widget
				{
					Type = "value",
					Key = text + "power",
					X = x + 96,
					Y = num2,
					W = 120,
					H = 30,
					Size = 22f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "right",
					Format = "{0:0} W"
				});
				i.Add(new Widget
				{
					Type = "bar",
					Key = text + "power",
					X = x + 20,
					Y = num2 + 38,
					W = 196,
					H = 8,
					Radius = 4,
					Max = ((!gpu) ? 150 : 300),
					Color = color,
					Back = "#3D3D44",
					Anim = "ease intro"
				});
				num2 += 70;
				i.Add(new Widget
				{
					Type = "rect",
					X = x + 20,
					Y = num2 - 6,
					W = 196,
					H = 1,
					Back = "#3D3D44"
				});
				string text2 = ((!gpu) ? "ram." : "gpu.vram.");
				i.Add(Lab((!gpu) ? "RAM" : "VRAM", x + 20, num2 + 4, 70, 16f));
				i.Add(new Widget
				{
					Type = "value",
					Key = text2 + "used",
					X = x + 70,
					Y = num2,
					W = 92,
					H = 30,
					Size = 20f,
					Bold = true,
					Color = "#F5F5F7",
					Align = "right",
					Format = "{0:0.0}",
					Name = "Kullanılan"
				});
				i.Add(new Widget
				{
					Type = "value",
					Key = text2 + "total",
					X = x + 164,
					Y = num2 + 4,
					W = 52,
					H = 26,
					Size = 13f,
					Color = "#8E8E93",
					Align = "left",
					Format = "/ {0:0} GB",
					Fit = true,
					Name = "Toplam"
				});
				i.Add(new Widget
				{
					Type = "bar",
					Key = text2 + "load",
					X = x + 20,
					Y = num2 + 38,
					W = 196,
					H = 8,
					Radius = 4,
					Max = 100.0,
					Color = color,
					Back = "#3D3D44",
					Anim = "ease intro"
				});
			};
			action(18, arg2: true);
			action(546, arg2: false);
			i.Add(new Widget
			{
				Type = "value",
				Key = "fps.app",
				X = 272,
				Y = 24,
				W = 256,
				H = 30,
				Size = 18f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "center",
				Fit = true,
				ShowIf = "fps",
				Name = "Oyun"
			});
			i.Add(new Widget
			{
				Type = "value",
				Key = "fps",
				X = 272,
				Y = 56,
				W = 256,
				H = 170,
				Size = 160f,
				Bold = true,
				Color = "accent",
				Align = "center",
				Format = "{0:0}",
				Low = 70.0,
				LowColor = "#FF9F0A",
				Anim = "record",
				ShowIf = "fps",
				Name = "FPS"
			});
			i.Add(new Widget
			{
				Type = "text",
				Text = "FPS",
				X = 272,
				Y = 220,
				W = 256,
				H = 26,
				Size = 20f,
				Color = "#8E8E93",
				Align = "center",
				ShowIf = "fps"
			});
			string[][] array = new string[3][]
			{
				new string[3] { "fps.frametime", "{0:0.0}", "ms kare" },
				new string[3] { "fps.min", "{0:0}", "en düşük" },
				new string[3] { "fps.avg", "{0:0}", "ortalama" }
			};
			for (int j = 0; j < 3; j++)
			{
				int num = 318 + j * 82;
				i.Add(new Widget
				{
					Type = "value",
					Key = array[j][0],
					X = num - 41,
					Y = 252,
					W = 82,
					H = 30,
					Size = 24f,
					Bold = true,
					Color = ((j != 1) ? "#F5F5F7" : "accent"),
					Align = "center",
					Format = array[j][1],
					ShowIf = "fps"
				});
				i.Add(new Widget
				{
					Type = "text",
					Text = array[j][2],
					X = num - 41,
					Y = 282,
					W = 82,
					H = 18,
					Size = 13f,
					Color = "#8E8E93",
					Align = "center",
					ShowIf = "fps"
				});
			}
			i.Add(new Widget
			{
				Type = "chart",
				Key = "fps",
				X = 272,
				Y = 320,
				W = 256,
				H = 138,
				Points = 48,
				Min = 0.0,
				Max = 200.0,
				AutoMax = true,
				Color = "accent",
				Back = "#000000",
				Radius = 12,
				Low = 60.0,
				Labels = true,
				ShowIf = "fps",
				Name = "FPS grafiği"
			});
			i.Add(new Widget
			{
				Type = "value",
				Key = "time.h",
				X = 272,
				Y = 120,
				W = 118,
				H = 110,
				Size = 96f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "right",
				ShowIf = "!fps",
				Name = "Saat"
			});
			i.Add(new Widget
			{
				Type = "text",
				Text = ":",
				X = 386,
				Y = 112,
				W = 28,
				H = 110,
				Size = 96f,
				Bold = true,
				Color = "accent",
				Align = "center",
				ShowIf = "!fps",
				Name = "İki nokta"
			});
			i.Add(new Widget
			{
				Type = "value",
				Key = "time.m",
				X = 410,
				Y = 120,
				W = 118,
				H = 110,
				Size = 96f,
				Bold = true,
				Color = "#F5F5F7",
				Align = "left",
				ShowIf = "!fps",
				Name = "Dakika"
			});
			i.Add(new Widget
			{
				Type = "value",
				Key = "date.long",
				X = 272,
				Y = 236,
				W = 256,
				H = 28,
				Size = 18f,
				Color = "#8E8E93",
				Align = "center",
				Fit = true,
				ShowIf = "!fps",
				Name = "Tarih"
			});
			i.Add(new Widget
			{
				Type = "text",
				Text = "Oyun açılınca FPS burada görünür",
				X = 272,
				Y = 400,
				W = 256,
				H = 22,
				Size = 13f,
				Color = "#8E8E93",
				Align = "center",
				Fit = true,
				ShowIf = "!fps"
			});
			return theme;
		}
	}
}
