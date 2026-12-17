using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Panelix.Theming
{
	public static class TurthemeImporter
	{
		public sealed class Result
		{
			public string Name;

			public Theme Theme;

			public List<string> Notes = new List<string>();
		}

		private sealed class DataMap
		{
			public string Key;

			public double Scale = 1.0;

			public string Unit = string.Empty;

			public string Num = "0";

			public bool Text;

			public double Max = 100.0;

			public bool Rate;

			public string Format(bool showUnit)
			{
				if (Rate)
				{
					return (!showUnit) ? "@ratenum" : "@rate";
				}
				return "{0:" + Num + "}" + ((!showUnit) ? string.Empty : Unit.Replace("{", "{{").Replace("}", "}}"));
			}
		}

		private static readonly Dictionary<string, string> FontNames = new Dictionary<string, string>
		{
			{ "微软雅黑", "Microsoft YaHei" },
			{ "等线", "DengXian" },
			{ "宋体", "SimSun" },
			{ "黑体", "SimHei" },
			{ "思源黑体 CN Bold", "Source Han Sans CN Bold" },
			{ "思源黑体", "Source Han Sans CN" }
		};

		/// <summary>Dosyadaki tema adi (yoksa dosya adi); ice aktarmadan once ad cakismasini sormak icin.</summary>
		public static string PeekName(string turthemePath)
		{
			NObj nObj;
			using (FileStream s = File.OpenRead(turthemePath))
			{
				nObj = Nrbf.Read(s) as NObj;
			}
			string text = (nObj == null) ? null : nObj.Str("name");
			return string.IsNullOrWhiteSpace(text) ? Path.GetFileNameWithoutExtension(turthemePath) : text;
		}

		public static Result Import(string turthemePath, string targetName = null)
		{
			NObj nObj;
			using (FileStream s = File.OpenRead(turthemePath))
			{
				nObj = Nrbf.Read(s) as NObj;
			}
			if (nObj == null || nObj.Class == null || !nObj.Class.EndsWith(".Theme"))
			{
				throw new InvalidDataException("Bu dosya geçerli bir .turtheme teması değil.");
			}
			Result result = new Result();
			string text = targetName ?? nObj.Str("name");
			if (string.IsNullOrWhiteSpace(text))
			{
				text = Path.GetFileNameWithoutExtension(turthemePath);
			}
			result.Name = Theme.SafeName(text);
			string text2 = ThemeStore.AssetDir(result.Name, "ithal");
			string assetRel = result.Name + ".files";
			if (Directory.Exists(text2))
			{
				try
				{
					Directory.Delete(text2, recursive: true);
				}
				catch
				{
				}
			}
			Directory.CreateDirectory(text2);
			Theme theme = new Theme();
			theme.Name = text;
			theme.Width = nObj.Int("width", 800);
			theme.Height = nObj.Int("height", 480);
			theme.Background = "#000000";
			theme.Font = "Microsoft YaHei";
			theme.Source = "ithal";
			theme.Widgets = new List<Widget>();
			Theme theme2 = theme;
			if (theme2.Width <= 0 || theme2.Height <= 0)
			{
				theme2.Width = 800;
				theme2.Height = 480;
			}
			result.Theme = theme2;
			string sourceDir = FindSourceAppDir(turthemePath);
			CopyFonts(sourceDir);
			int no = 0;
			List<object> list = Nrbf.Items(nObj.Get("GraphList"));
			foreach (object item in list)
			{
				if (!(item is NObj nObj2))
				{
					continue;
				}
				try
				{
					string text3 = nObj2.Class.Substring(nObj2.Class.LastIndexOf('.') + 1);
					string text4 = nObj2.Str("TypeName") ?? string.Empty;
					Widget widget = null;
					switch (text3)
					{
					case "GraphImage":
						widget = ImageWidget(nObj2, text2, assetRel, ref no);
						break;
					case "GraphStatuBar":
						widget = BarWidget(nObj2);
						break;
					case "GraphArchBar":
						widget = RingWidget(nObj2);
						break;
					case "GraphLine":
						widget = ChartWidget(nObj2);
						break;
					case "GraphAnimation":
						if (theme2.BackgroundVideo == null)
						{
							theme2.BackgroundVideo = FindVideo(nObj2.Str("FilePath"), nObj2.Str("videoName"), nObj, turthemePath, sourceDir, text2, assetRel, result);
						}
						break;
					default:
						if (text4 == "Data" || text4 == "Text")
						{
							widget = TextWidget(nObj2, result);
						}
						break;
					}
					if (widget != null)
					{
						widget.Hidden = nObj2.Bool("hide");
						widget.Name = nObj2.Str("DisplayName") ?? nObj2.Str("_DisplayName");
						theme2.Widgets.Add(widget);
					}
				}
				catch (Exception ex)
				{
					result.Notes.Add("Bir öğe atlandı: " + ex.Message);
				}
			}
			byte[] array = BitmapBytes(nObj.Get("themePic"));
			if (array != null)
			{
				string text5 = Path.Combine(text2, "preview.png");
				File.WriteAllBytes(text5, array);
				try
				{
					ThemeHousekeeping.MakeJpg(text5, Path.Combine(text2, "preview.jpg"));
					File.Delete(text5);
				}
				catch
				{
				}
			}
			string[] array2 = ThemeHousekeeping.Known(result.Name);
			if (array2 != null)
			{
				if (theme2.Name == result.Name)
				{
					theme2.Name = array2[0];
				}
				theme2.Category = array2[1];
			}
			theme2.Save(result.Name);
			Log.Write("Tema aktarıldı: " + turthemePath + " -> " + result.Name + " (" + theme2.Widgets.Count + " öğe" + ((theme2.BackgroundVideo == null) ? string.Empty : ", video") + ")");
			return result;
		}

		private static Widget ImageWidget(NObj it, string assetDir, string assetRel, ref int no)
		{
			byte[] array = BitmapBytes(it.Get("bitmap")) ?? BitmapBytes(it.Get("O_bitmap"));
			if (array == null)
			{
				return null;
			}
			string text = "resim" + ++no + ".png";
			int width;
			int height;
			using (MemoryStream stream = new MemoryStream(array))
			{
				using (Image image = Image.FromStream(stream))
				{
					width = image.Width;
					height = image.Height;
					image.Save(Path.Combine(assetDir, text), ImageFormat.Png);
				}
			}
			Widget widget = new Widget();
			widget.Type = "image";
			widget.X = it.Int("posX");
			widget.Y = it.Int("posY");
			widget.W = width;
			widget.H = height;
			widget.Image = assetRel + "/" + text;
			return widget;
		}

		private static Widget TextWidget(NObj it, Result res)
		{
			NObj nObj = it.Obj("m_data");
			NObj nObj2 = it.Obj("fontConfig");
			if (nObj == null)
			{
				return null;
			}
			string text = nObj.Str("DataName") ?? string.Empty;
			string text2 = nObj.Str("SubName");
			bool flag = nObj.Bool("ShowUnit");
			Widget widget = new Widget();
			widget.Anchor = "top";
			widget.X = it.Int("posX");
			widget.Y = it.Int("posY");
			Widget widget2 = widget;
			if (nObj2 != null)
			{
				widget2.Font = MapFont(nObj2.Str("name"));
				widget2.Size = (float)Math.Round(nObj2.Dbl("size", 12.0) * 96.0 / 72.0, 1);
				widget2.Bold = nObj2.Bool("isBold");
				widget2.Color = ColorHex(nObj2.Obj("color"), "#FFFFFF");
				object align;
				switch (nObj2.Obj("alignment")?.Int("index") ?? 0)
				{
				case 2:
					align = "right";
					break;
				case 1:
					align = "center";
					break;
				default:
					align = "left";
					break;
				}
				widget2.Align = (string)align;
			}
			if (text == "StaticText" || it.Str("TypeName") == "Text")
			{
				widget2.Type = "text";
				widget2.Text = nObj.Str("_Value") ?? nObj.Str("ValueWithUnit") ?? string.Empty;
				return widget2;
			}
			DataMap dataMap = Map(text, text2);
			if (dataMap == null)
			{
				res.Notes.Add("Tanınmayan veri türü: " + text + ((text2 == null) ? string.Empty : (" (" + text2 + ")")));
				widget2.Type = "text";
				widget2.Text = nObj.Str("ValueWithUnit") ?? string.Empty;
				return widget2;
			}
			widget2.Type = "value";
			widget2.Key = dataMap.Key;
			widget2.Scale = dataMap.Scale;
			widget2.Format = ((!dataMap.Text) ? dataMap.Format(flag) : null);
			if (dataMap.Text)
			{
				widget2.NoUnit = !flag;
			}
			return widget2;
		}

		private static Widget BarWidget(NObj it)
		{
			NObj nObj = it.Obj("m_data");
			DataMap dataMap = ((nObj != null) ? Map(nObj.Str("DataName"), nObj.Str("SubName")) : null);
			int num = it.Int("direction");
			int num2 = it.Int("width", 100);
			int num3 = it.Int("height", 10);
			bool flag = num == 2 || num == 3;
			Widget widget = new Widget();
			widget.Type = "bar";
			widget.Flat = true;
			widget.X = it.Int("posX");
			widget.Y = it.Int("posY");
			widget.W = ((!flag) ? num2 : num3);
			widget.H = ((!flag) ? num3 : num2);
			widget.Direction = num;
			widget.Radius = it.Int("radius");
			widget.Key = dataMap?.Key;
			widget.Min = 0.0;
			widget.Max = dataMap?.Max ?? 100.0;
			widget.Color = ColorHex(it.Obj("FrontColor"), "#3DA9FC", it.Int("FrontAlpha", 255));
			Widget widget2 = widget;
			if (it.Bool("useGradient"))
			{
				widget2.Color2 = ColorHex(it.Obj("GradientColor"), null, it.Int("FrontAlpha", 255));
			}
			if (!it.Bool("trBack"))
			{
				string text = ColorHex(it.Obj("BackColor"), "#333333", it.Int("BackAlpha", 255));
				if (it.Bool("fillBack"))
				{
					widget2.Back = text;
				}
				else
				{
					widget2.Back = "#00000000";
					if (it.Int("lineWidth") > 0)
					{
						widget2.Border = text;
						widget2.Thickness = it.Int("lineWidth");
					}
				}
			}
			else
			{
				widget2.Back = "#00000000";
			}
			return widget2;
		}

		private static Widget RingWidget(NObj it)
		{
			NObj nObj = it.Obj("m_data");
			DataMap dataMap = ((nObj != null) ? Map(nObj.Str("DataName"), nObj.Str("SubName")) : null);
			int num = it.Int("diameter", 50);
			int num2 = it.Int("totalAngel", 360);
			Widget widget = new Widget();
			widget.Type = "ring";
			widget.Flat = true;
			widget.X = it.Int("posX");
			widget.Y = it.Int("posY");
			widget.W = num;
			widget.H = num;
			widget.Thickness = Math.Max(1, it.Int("archWidth", 5));
			widget.Start = -90f + (float)it.Int("startPer") * 3.6f;
			widget.Sweep = ((num2 > 0) ? num2 : 360);
			widget.Key = dataMap?.Key;
			widget.Min = 0.0;
			widget.Max = dataMap?.Max ?? 100.0;
			widget.Color = ColorHex(it.Obj("FrontColor"), "#3DA9FC", it.Int("FrontAlpha", 255));
			widget.Back = ((!it.Bool("trBack")) ? ColorHex(it.Obj("BackColor"), "#333333", it.Int("BackAlpha", 255)) : "#00000000");
			Widget widget2 = widget;
			if (it.Bool("useGradient"))
			{
				widget2.Color2 = ColorHex(it.Obj("GradientColor"), null, it.Int("FrontAlpha", 255));
			}
			return widget2;
		}

		private static Widget ChartWidget(NObj it)
		{
			NObj nObj = it.Obj("m_data");
			DataMap dataMap = ((nObj != null) ? Map(nObj.Str("DataName"), nObj.Str("SubName")) : null);
			Widget widget = new Widget();
			widget.Type = "chart";
			widget.X = it.Int("posX");
			widget.Y = it.Int("posY");
			widget.W = it.Int("_width", 120);
			widget.H = it.Int("_height", 70);
			widget.Key = dataMap?.Key;
			widget.Min = 0.0;
			widget.Max = it.Dbl("maxValue", 100.0);
			widget.Color = ColorHex(it.Obj("LineColor"), "#3DA9FC");
			widget.Back = ColorHex(it.Obj("FillColor"), null);
			widget.Border = ((it.Int("borderWidth") <= 0) ? null : ColorHex(it.Obj("BorderColor"), null));
			widget.Points = 60;
			Widget widget2 = widget;
			if (dataMap != null && dataMap.Max != 100.0 && widget2.Max == 100.0)
			{
				widget2.Max = dataMap.Max;
			}
			if (dataMap != null && dataMap.Key.StartsWith("net."))
			{
				widget2.AutoMax = true;
			}
			return widget2;
		}

		private static DataMap N(string key, string unit, double max, string num = "0", double scale = 1.0)
		{
			DataMap dataMap = new DataMap();
			dataMap.Key = key;
			dataMap.Unit = unit;
			dataMap.Max = max;
			dataMap.Num = num;
			dataMap.Scale = scale;
			return dataMap;
		}

		private static DataMap T(string key)
		{
			DataMap dataMap = new DataMap();
			dataMap.Key = key;
			dataMap.Text = true;
			return dataMap;
		}

		private static DataMap Map(string name, string sub)
		{
			switch ((name ?? string.Empty).ToUpperInvariant())
			{
			case "CPUTEMP":
				return N("cpu.temp", "°", 100.0);
			case "CPUCLOCK":
				return N("cpu.clock", "MHz", 6000.0);
			case "CPULOAD":
				return N("cpu.load", "%", 100.0);
			case "CPUPWR":
				return N("cpu.power", "W", 200.0);
			case "CPUFAN":
				return N("cpu.fan", "RPM", 3000.0);
			case "CPUVOLTAGE":
				return N("cpu.voltage", "V", 2.0, "0.00");
			case "CPUMODEL":
				return T("cpu.model");
			case "GPUTEMP":
				return N("gpu.temp", "°", 100.0);
			case "GPUCLOCK":
				return N("gpu.clock", "MHz", 3000.0);
			case "GPULOAD":
				return N("gpu.load", "%", 100.0);
			case "GPUPWR":
				return N("gpu.power", "W", 400.0);
			case "GPUFAN":
				return N("gpu.fan", "RPM", 3000.0);
			case "GPUVOLTAGE":
				return N("gpu.voltage", "V", 2.0, "0.00");
			case "GPUMODEL":
				return T("gpu.model");
			case "GPURAM":
				return N("gpu.vram.used", "MB", 24576.0, "0", 1024.0);
			case "GPURAMLOAD":
				return N("gpu.vram.load", "%", 100.0);
			case "GPUVALIDRAM":
				return N("gpu.vram.free", "MB", 24576.0, "0", 1024.0);
			case "RAM":
				return N("ram.used", "M", 65536.0, "0", 1024.0);
			case "RAMVALID":
				return N("ram.free", "M", 65536.0, "0", 1024.0);
			case "RAM_GB":
				return N("ram.used", "G", 64.0, "0.0");
			case "RAMTOTAL_GB":
				return N("ram.total", "G", 64.0, "0.0");
			case "RAMLOAD":
				return N("ram.load", "%", 100.0);
			case "RAMMODEL":
				return T("ram.model");
			case "DRVLOAD":
				return N((!string.IsNullOrEmpty(sub)) ? ("drive." + sub.Substring(0, 1).ToUpperInvariant() + ".pct") : "drive.used.pct", "%", 100.0);
			case "HDDTEMP":
				return N(DiskPrefix(sub) + ".temp", "°", 100.0);
			case "HDDUSED":
				return N(DiskPrefix(sub) + ".used.pct", "%", 100.0);
			case "UPSPEED":
			{
				DataMap dataMap = new DataMap();
				dataMap.Key = "net.up";
				dataMap.Rate = true;
				dataMap.Max = 10000000.0;
				return dataMap;
			}
			case "DOWNDSPEED":
			{
				DataMap dataMap = new DataMap();
				dataMap.Key = "net.down";
				dataMap.Rate = true;
				dataMap.Max = 100000000.0;
				return dataMap;
			}
			case "VOLUME":
				return N("audio.volume", "%", 100.0);
			case "WEATHER":
				return N("weather.temp", "°C", 50.0);
			case "TIME":
				return T((!(sub == "h:m")) ? "time.sec" : "time");
			case "DAY":
				return T((sub == null || !sub.ToLowerInvariant().Contains("en")) ? "day" : "day.en");
			case "DATE":
				switch (sub)
				{
				case "Y":
					return T("date.y");
				case "M":
					return T("date.m");
				case "D":
					return T("date.d");
				case "Y-M-D":
					return T("date.iso");
				default:
					return T("date.iso");
				}
			default:
				return null;
			}
		}

		private static string DiskPrefix(string sub)
		{
			if (!int.TryParse(sub, out var result) || result < 1)
			{
				result = 1;
			}
			return "disk" + result;
		}

		private static byte[] BitmapBytes(object bmp)
		{
			if (!(bmp is NObj nObj))
			{
				return null;
			}
			return (!(nObj.Get("Data") is byte[] array) || array.Length <= 0) ? null : array;
		}

		public static string ColorHex(NObj c, string fallback, int alpha = 255)
		{
			if (c == null)
			{
				return fallback;
			}
			int num = c.Int("state");
			Color color;
			if (((uint)num & 2u) != 0)
			{
				color = Color.FromArgb((int)Convert.ToUInt32(Convert.ToInt64(c.Get("value")) & 0xFFFFFFFFu));
			}
			else if (((uint)num & (true ? 1u : 0u)) != 0)
			{
				color = Color.FromKnownColor((KnownColor)c.Int("knownColor"));
			}
			else
			{
				if ((num & 8) == 0 || c.Str("name") == null)
				{
					return fallback;
				}
				color = Color.FromName(c.Str("name"));
			}
			int num2 = color.A * Math.Max(0, Math.Min(255, alpha)) / 255;
			return $"#{num2:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
		}

		private static string MapFont(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return null;
			}
			string value;
			return (!FontNames.TryGetValue(name, out value)) ? name : value;
		}

		private static string FindSourceAppDir(string path)
		{
			try
			{
				DirectoryInfo directoryInfo = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(path)));
				int num = 0;
				while (num < 4 && directoryInfo != null)
				{
					if (Directory.Exists(Path.Combine(directoryInfo.FullName, "fonts")) || Directory.Exists(Path.Combine(directoryInfo.FullName, "theme")))
					{
						return directoryInfo.FullName;
					}
					num++;
					directoryInfo = directoryInfo.Parent;
				}
			}
			catch
			{
			}
			return null;
		}

		private static void CopyFonts(string sourceDir)
		{
			if (sourceDir == null)
			{
				return;
			}
			try
			{
				string path = Path.Combine(sourceDir, "fonts");
				if (!Directory.Exists(path))
				{
					return;
				}
				string fonts = AppPaths.Fonts;
				Directory.CreateDirectory(fonts);
				string[] files = Directory.GetFiles(path);
				foreach (string text in files)
				{
					string text2 = Path.GetExtension(text).ToLowerInvariant();
					if ((!(text2 != ".ttf") || !(text2 != ".otf")) && new FileInfo(text).Length <= 6291456)
					{
						string text3 = Path.Combine(fonts, Path.GetFileName(text));
						if (!File.Exists(text3))
						{
							File.Copy(text, text3);
						}
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("Temanın yazı tipleri kopyalanamadı: " + ex.Message);
			}
		}

		private static string FindVideo(string filePath, string videoName, NObj root, string themePath, string sourceDir, string assetDir, string assetRel, Result res)
		{
			List<string> list = new List<string>();
			// R55: temadaki video adi yalnizca dosya adi olarak kullanilir ("..\..\" gibi yollar ayiklanir)
			videoName = SafeVideoName(videoName);
			if (!string.IsNullOrEmpty(videoName))
			{
				list.Add(videoName);
			}
			string text = SafeVideoName(root.Str("videoName"));
			if (!string.IsNullOrEmpty(text) && !list.Contains(text))
			{
				list.Add(text);
			}
			List<string> list2 = new List<string>();
			string[] array = new string[3]
			{
				root.Str("videoPath"),
				root.Str("o_videoPath"),
				filePath
			};
			foreach (string text2 in array)
			{
				if (string.IsNullOrEmpty(text2))
				{
					continue;
				}
				list2.Add(text2);
				foreach (string item in list)
				{
					list2.Add(SafeCombine(text2, item));
				}
			}
			string directoryName = Path.GetDirectoryName(Path.GetFullPath(themePath));
			foreach (string item2 in list)
			{
				list2.Add(Path.Combine(directoryName, item2));
				if (sourceDir != null)
				{
					list2.Add(Path.Combine(sourceDir, "video", "800480", item2));
					list2.Add(Path.Combine(sourceDir, "Video", item2));
					list2.Add(Path.Combine(sourceDir, "video", item2));
				}
			}
			foreach (string item3 in list2)
			{
				try
				{
					if (item3 != null && File.Exists(item3))
					{
						string text3 = Path.GetExtension(item3).ToLowerInvariant();
						if (Array.IndexOf(VideoExts, text3) >= 0)
						{
							string destFileName = Path.Combine(assetDir, "video" + text3);
							File.Copy(item3, destFileName, overwrite: true);
							return assetRel + "/video" + text3;
						}
					}
				}
				catch
				{
				}
			}
			res.Notes.Add("Temanın videosu (" + string.Join(", ", list) + ") bulunamadı; video yerine düz arka plan kullanılacak. Videoyu Video sayfasından ya da tema oluşturucuda ayrıca seçebilirsiniz.");
			return null;
		}

		// Kopyalanmasina izin verilen video uzantilari (.h264 ekran tarafinda oynatilamadigi icin yok)
		private static readonly string[] VideoExts = new string[8] { ".mp4", ".m4v", ".mov", ".avi", ".mkv", ".wmv", ".webm", ".flv" };

		private static string SafeVideoName(string name)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				return null;
			}
			try
			{
				string fileName = Path.GetFileName(name.Replace('/', '\\').Split('\\').Last());
				return string.IsNullOrWhiteSpace(fileName) ? null : fileName;
			}
			catch
			{
				return null;
			}
		}

		private static string SafeCombine(string a, string b)
		{
			try
			{
				return Path.Combine(a, b);
			}
			catch
			{
				return null;
			}
		}
	}
}
