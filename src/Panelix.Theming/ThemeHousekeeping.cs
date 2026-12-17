using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace Panelix.Theming
{
	public static class ThemeHousekeeping
	{
		private const string FontsDoneMarker = ".yazi-tipleri-temizlendi";

		private static readonly Dictionary<string, string[]> Catalog = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			{
				"Arknights",
				new string[2] { "Arknights", "Oyun ve anime" }
			},
			{
				"Cyberpunk 2077",
				new string[2] { "Cyberpunk 2077", "Oyun ve anime" }
			},
			{
				"Genshin",
				new string[2] { "Genshin Impact", "Oyun ve anime" }
			},
			{
				"Red Dead Redemption 2",
				new string[2] { "Red Dead Redemption 2", "Oyun ve anime" }
			},
			{
				"Marvel’s Spider-man",
				new string[2] { "Marvel's Spider-Man", "Oyun ve anime" }
			},
			{
				"race car",
				new string[2] { "Race Car", "Oyun ve anime" }
			},
			{
				"Dragon Ball",
				new string[2] { "Dragon Ball", "Oyun ve anime" }
			},
			{
				"Dragon Ball_vertical",
				new string[2] { "Dragon Ball (dikey)", "Oyun ve anime" }
			},
			{
				"EVANGELION-01",
				new string[2] { "Evangelion 01", "Oyun ve anime" }
			},
			{
				"Gundam",
				new string[2] { "Gundam", "Oyun ve anime" }
			},
			{
				"MIKU",
				new string[2] { "Miku", "Oyun ve anime" }
			},
			{
				"MIKU_Color change",
				new string[2] { "Miku (renk değişen)", "Oyun ve anime" }
			},
			{
				"Pikachu theme",
				new string[2] { "Pikachu", "Oyun ve anime" }
			},
			{
				"bilibili_2233",
				new string[2] { "Bilibili 2233", "Oyun ve anime" }
			},
			{
				"kiana",
				new string[2] { "Kiana", "Oyun ve anime" }
			},
			{
				"tide",
				new string[2] { "Tide", "Oyun ve anime" }
			},
			{
				"Colorful UI theme",
				new string[2] { "Colorful UI", "Oyun ve anime" }
			},
			{
				"White UI Theme",
				new string[2] { "White UI", "Oyun ve anime" }
			},
			{
				"GIGABYTE",
				new string[2] { "Gigabyte", "Donanım markası" }
			},
			{
				"RAZER",
				new string[2] { "Razer", "Donanım markası" }
			},
			{
				"ROG",
				new string[2] { "ROG", "Donanım markası" }
			},
			{
				"ROG2",
				new string[2] { "ROG 2", "Donanım markası" }
			},
			{
				"ROG starry sky",
				new string[2] { "ROG Starry Sky", "Donanım markası" }
			},
			{
				"msi",
				new string[2] { "MSI", "Donanım markası" }
			},
			{
				"NZXT_BLUR",
				new string[2] { "NZXT Blur", "Donanım markası" }
			},
			{
				"NZXT_C",
				new string[2] { "NZXT C", "Donanım markası" }
			},
			{
				"NZXT_color",
				new string[2] { "NZXT Color", "Donanım markası" }
			},
			{
				"NZXT_dynamic",
				new string[2] { "NZXT Dynamic", "Donanım markası" }
			},
			{
				"VIPER",
				new string[2] { "Viper", "Donanım markası" }
			},
			{
				"Blue",
				new string[2] { "Blue", "Uzay ve teknoloji" }
			},
			{
				"Blue vertical",
				new string[2] { "Blue (dikey)", "Uzay ve teknoloji" }
			},
			{
				"Cyan Theme",
				new string[2] { "Cyan", "Uzay ve teknoloji" }
			},
			{
				"Dataization",
				new string[2] { "Dataization", "Uzay ve teknoloji" }
			},
			{
				"digital technology",
				new string[2] { "Digital Technology", "Uzay ve teknoloji" }
			},
			{
				"earth",
				new string[2] { "Earth", "Uzay ve teknoloji" }
			},
			{
				"sci-fi deep space",
				new string[2] { "Sci-Fi Deep Space", "Uzay ve teknoloji" }
			},
			{
				"starry sky",
				new string[2] { "Starry Sky", "Uzay ve teknoloji" }
			},
			{
				"Techwaer",
				new string[2] { "Techwear", "Uzay ve teknoloji" }
			},
			{
				"Technology theme",
				new string[2] { "Technology", "Uzay ve teknoloji" }
			},
			{
				"Technology horizontal screen",
				new string[2] { "Technology (yatay)", "Uzay ve teknoloji" }
			},
			{
				"Gradient Theme",
				new string[2] { "Gradient", "Sade" }
			},
			{
				"Horizontal screen 6 grid",
				new string[2] { "6 Grid", "Sade" }
			},
			{
				"Simple future purple horizontal",
				new string[2] { "Simple Future Purple (yatay)", "Sade" }
			},
			{
				"Simple futuristic purple",
				new string[2] { "Simple Future Purple (dikey)", "Sade" }
			},
			{
				"Simplicity",
				new string[2] { "Simplicity", "Sade" }
			},
			{
				"TaskManager",
				new string[2] { "Task Manager", "Sade" }
			},
			{
				"purple theme",
				new string[2] { "Purple", "Sade" }
			}
		};

		private const string ImportedMarker = ".ice-aktarilanlar-1";

		public static void Run(int builtinVersion)
		{
			try
			{
				OldMarkers(builtinVersion);
			}
			catch (Exception ex)
			{
				Log.Write("Eski isaret dosyalari silinemedi: " + ex.Message);
			}
			try
			{
				UnusedFonts();
			}
			catch (Exception ex2)
			{
				Log.Write("Yazi tipi temizligi yapilamadi: " + ex2.Message);
			}
			try
			{
				TidyImported();
			}
			catch (Exception ex3)
			{
				Log.Write("Ice aktarilan temalar duzenlenemedi: " + ex3.Message);
			}
			try
			{
				SortImportedIntoFolders();
			}
			catch (Exception ex4)
			{
				Log.Write("Ice aktarilan temalar klasorlere ayrilamadi: " + ex4.Message);
			}
			try
			{
				Orphans();
			}
			catch (Exception ex5)
			{
				Log.Write("Sahipsiz tema klasorleri temizlenemedi: " + ex5.Message);
			}
			try
			{
				ShrinkPreviews();
			}
			catch (Exception ex6)
			{
				Log.Write("Onizlemeler kucultulemedi: " + ex6.Message);
			}
		}

		public static string[] Known(string fileKey)
		{
			string[] value;
			return (fileKey == null || !Catalog.TryGetValue(fileKey, out value)) ? null : value;
		}

		public static string FolderOf(string category)
		{
			switch (category)
			{
			case "Oyun":
			case "Anime":
			case "Oyun ve anime":
				return "Oyun ve anime";
			case "Donanım markası":
				return "Donanım markası";
			case "Uzay ve teknoloji":
				return "Uzay ve teknoloji";
			case "Sade":
				return "Sade";
			default:
				return null;
			}
		}

		private static void SortImportedIntoFolders()
		{
			string importedThemes = AppPaths.ImportedThemes;
			if (!Directory.Exists(importedThemes))
			{
				return;
			}
			int num = 0;
			string[] files = Directory.GetFiles(importedThemes, "*.json");
			foreach (string text in files)
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
				string category = null;
				string[] array = Known(fileNameWithoutExtension);
				if (array != null)
				{
					category = array[1];
				}
				else
				{
					try
					{
						Theme theme = Theme.Load(fileNameWithoutExtension);
						if (theme != null)
						{
							category = theme.Category;
						}
					}
					catch
					{
					}
				}
				string text2 = FolderOf(category);
				if (text2 == null)
				{
					continue;
				}
				string text3 = Path.Combine(importedThemes, text2);
				Directory.CreateDirectory(text3);
				string text4 = Path.Combine(text3, fileNameWithoutExtension + ".json");
				if (File.Exists(text4))
				{
					continue;
				}
				string text5 = Path.Combine(importedThemes, fileNameWithoutExtension + ".files");
				string text6 = Path.Combine(text3, fileNameWithoutExtension + ".files");
				try
				{
					if (Directory.Exists(text5) && !Directory.Exists(text6))
					{
						Directory.Move(text5, text6);
					}
					File.Move(text, text4);
					num++;
				}
				catch (Exception ex)
				{
					Log.Write("Tema tasinamadi (" + fileNameWithoutExtension + "): " + ex.Message);
				}
			}
			if (num > 0)
			{
				Log.Write("Ice aktarilan temalar bolum klasorlerine ayrildi: " + num);
			}
		}

		private static void TidyImported()
		{
			string importedThemes = AppPaths.ImportedThemes;
			string path = Path.Combine(AppPaths.Themes, ".ice-aktarilanlar-1");
			if (!Directory.Exists(importedThemes) || File.Exists(path))
			{
				return;
			}
			int num = 0;
			string text = Path.Combine(importedThemes, "MIKU.json");
			string path2 = Path.Combine(importedThemes, "MIKU_Color change.json");
			if (File.Exists(text) && File.Exists(path2))
			{
				Recycle(text);
				string text2 = Path.Combine(importedThemes, "MIKU.files");
				if (Directory.Exists(text2))
				{
					RecycleDir(text2);
				}
				Log.Write("Kopya tema kaldirildi (Geri Donusum Kutusu): MIKU");
			}
			string[] files = Directory.GetFiles(importedThemes, "*.json");
			foreach (string path3 in files)
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path3);
				string[] array = Known(fileNameWithoutExtension);
				if (array == null)
				{
					continue;
				}
				Theme theme = null;
				try
				{
					theme = Theme.Load(fileNameWithoutExtension);
				}
				catch
				{
				}
				if (theme == null || theme.Source != "ithal")
				{
					continue;
				}
				bool flag = false;
				if (string.Equals(theme.Name, fileNameWithoutExtension, StringComparison.Ordinal) && theme.Name != array[0])
				{
					theme.Name = array[0];
					flag = true;
				}
				if (string.IsNullOrEmpty(theme.Category))
				{
					theme.Category = array[1];
					flag = true;
				}
				if (flag)
				{
					try
					{
						theme.Save(fileNameWithoutExtension);
						num++;
					}
					catch (Exception ex)
					{
						Log.Write("Tema kaydedilemedi (" + fileNameWithoutExtension + "): " + ex.Message);
					}
				}
			}
			try
			{
				File.WriteAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " " + num + " tema duzenlendi");
			}
			catch
			{
			}
			Log.Write("Ice aktarilan temalar duzenlendi: " + num);
		}

		private static void Orphans()
		{
			List<string> list = ThemeStore.ImportedFolders();
			list.Add(AppPaths.MyThemes);
			list.Add(AppPaths.BuiltinThemes);
			foreach (string item in list)
			{
				if (!Directory.Exists(item))
				{
					continue;
				}
				string[] directories = Directory.GetDirectories(item, "*.files");
				foreach (string text in directories)
				{
					string fileName = Path.GetFileName(text);
					fileName = fileName.Substring(0, fileName.Length - ".files".Length);
					if (!File.Exists(Path.Combine(item, fileName + ".json")))
					{
						RecycleDir(text);
						Log.Write("Sahipsiz tema klasoru kaldirildi (Geri Donusum Kutusu): " + Path.GetFileName(text));
					}
				}
			}
			string[] array = new string[2] { "t-game-1.png", "t-music-1.png" };
			foreach (string text2 in array)
			{
				string text3 = Path.Combine(AppPaths.BuiltinThemes, text2);
				if (File.Exists(text3))
				{
					Recycle(text3);
					Log.Write("Eski yerlesik tema artigi kaldirildi: " + text2);
				}
			}
		}

		private static void ShrinkPreviews()
		{
			int num = 0;
			long num2 = 0L;
			List<string> list = ThemeStore.ImportedFolders();
			list.Add(AppPaths.MyThemes);
			foreach (string item in list)
			{
				if (!Directory.Exists(item))
				{
					continue;
				}
				string[] directories = Directory.GetDirectories(item, "*.files");
				foreach (string text in directories)
				{
					string text2 = Path.Combine(text, "preview.png");
					string text3 = Path.Combine(text, "preview.jpg");
					if (!File.Exists(text2))
					{
						continue;
					}
					long length = new FileInfo(text2).Length;
					if (!File.Exists(text3))
					{
						if (length < 122880)
						{
							continue;
						}
						try
						{
							MakeJpg(text2, text3);
						}
						catch (Exception ex)
						{
							Log.Write("Onizleme kucultulemedi (" + Path.GetFileName(text) + "): " + ex.Message);
							continue;
						}
					}
					num2 += length - new FileInfo(text3).Length;
					Recycle(text2);
					num++;
				}
			}
			if (num > 0)
			{
				Log.Write($"Onizlemeler kucultuldu: {num} tema, {(double)num2 / 1048576.0:0.0} MB kazanildi");
			}
		}

		public static void MakeJpg(string src, string dst)
		{
			using (MemoryStream stream = new MemoryStream(File.ReadAllBytes(src)))
			{
				using (Image image = Image.FromStream(stream))
				{
					float num = Math.Min(1f, 400f / (float)Math.Max(image.Width, image.Height));
					int width = Math.Max(1, (int)Math.Round((float)image.Width * num));
					int height = Math.Max(1, (int)Math.Round((float)image.Height * num));
					using (Bitmap bitmap = new Bitmap(width, height))
					{
						using (Graphics graphics = Graphics.FromImage(bitmap))
						{
							graphics.Clear(Color.Black);
							graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
							graphics.DrawImage(image, 0, 0, width, height);
						}
						ImageCodecInfo encoder = Array.Find(ImageCodecInfo.GetImageEncoders(), (ImageCodecInfo c) => c.MimeType == "image/jpeg");
						EncoderParameters encoderParameters = new EncoderParameters(1);
						encoderParameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 86L);
						string text = dst + ".tmp";
						bitmap.Save(text, encoder, encoderParameters);
						if (File.Exists(dst))
						{
							File.Delete(dst);
						}
						File.Move(text, dst);
					}
				}
			}
		}

		private static void Recycle(string f)
		{
			if (!ToRecycleBin(f))
			{
				string text = Path.Combine(AppPaths.Root, "Kaldirilanlar");
				Directory.CreateDirectory(text);
				string text2 = Path.Combine(text, Path.GetFileName(Path.GetDirectoryName(f)) + " - " + Path.GetFileName(f));
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
				File.Move(f, text2);
			}
		}

		private static void RecycleDir(string d)
		{
			try
			{
				RecycleDirCore(d);
				return;
			}
			catch
			{
			}
			string text = Path.Combine(AppPaths.Root, "Kaldirilanlar");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, Path.GetFileName(d));
			if (Directory.Exists(text2))
			{
				text2 = text2 + "-" + DateTime.Now.Ticks;
			}
			Directory.Move(d, text2);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void RecycleDirCore(string d)
		{
			FileSystem.DeleteDirectory(d, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
		}

		private static void OldMarkers(int version)
		{
			if (!Directory.Exists(AppPaths.Themes))
			{
				return;
			}
			string[] array = new string[2] { ".layout-3", ".duzen-2" };
			foreach (string path in array)
			{
				try
				{
					string path2 = Path.Combine(AppPaths.Root, path);
					if (File.Exists(path2))
					{
						File.Delete(path2);
					}
				}
				catch
				{
				}
			}
			string b = ".builtin-v" + version;
			string[] files = Directory.GetFiles(AppPaths.Themes, ".builtin-v*");
			foreach (string path3 in files)
			{
				if (!string.Equals(Path.GetFileName(path3), b, StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						File.Delete(path3);
					}
					catch
					{
					}
				}
			}
		}

		public static HashSet<string> UsedFontNames()
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in Theme.ListNames())
			{
				Theme theme = null;
				try
				{
					theme = Theme.Load(item);
				}
				catch
				{
				}
				if (theme == null)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(theme.Font))
				{
					hashSet.Add(theme.Font.Trim());
				}
				if (theme.Widgets == null)
				{
					continue;
				}
				foreach (Widget widget in theme.Widgets)
				{
					if (!string.IsNullOrEmpty(widget.Font))
					{
						hashSet.Add(widget.Font.Trim());
					}
				}
			}
			return hashSet;
		}

		private static void UnusedFonts()
		{
			string fonts = AppPaths.Fonts;
			string path = Path.Combine(AppPaths.Themes, ".yazi-tipleri-temizlendi");
			if (!Directory.Exists(fonts) || File.Exists(path))
			{
				return;
			}
			HashSet<string> hashSet = UsedFontNames();
			List<string> list = new List<string>();
			long num = 0L;
			string[] files = Directory.GetFiles(fonts);
			foreach (string text in files)
			{
				string text2 = Path.GetExtension(text).ToLowerInvariant();
				if (text2 != ".ttf" && text2 != ".otf")
				{
					continue;
				}
				List<string> list2 = FamiliesOf(text);
				if (list2.Count == 0)
				{
					continue;
				}
				bool flag = false;
				foreach (string item in list2)
				{
					if (hashSet.Contains(item))
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					continue;
				}
				try
				{
					long length = new FileInfo(text).Length;
					if (!ToRecycleBin(text))
					{
						string text3 = Path.Combine(AppPaths.Root, "Kullanilmayan yazi tipleri");
						Directory.CreateDirectory(text3);
						File.Move(text, Path.Combine(text3, Path.GetFileName(text)));
					}
					list.Add(Path.GetFileName(text));
					num += length;
				}
				catch (Exception ex)
				{
					Log.Write("Yazi tipi tasinamadi: " + Path.GetFileName(text) + " - " + ex.Message);
				}
			}
			try
			{
				File.WriteAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " " + list.Count + " yazi tipi Geri Donusum Kutusu'na tasindi:\r\n" + string.Join("\r\n", list));
			}
			catch
			{
			}
			Log.Write(string.Format("Kullanilmayan yazi tipleri kaldirildi (Geri Donusum Kutusu): {0} dosya, {1:0.0} MB ({2})", list.Count, (double)num / 1048576.0, string.Join(", ", list)));
		}

		private static bool ToRecycleBin(string f)
		{
			try
			{
				RecycleCore(f);
				return true;
			}
			catch
			{
				return false;
			}
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static void RecycleCore(string f)
		{
			FileSystem.DeleteFile(f, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
		}

		private static List<string> FamiliesOf(string file)
		{
			List<string> list = new List<string>();
			try
			{
				using (PrivateFontCollection privateFontCollection = new PrivateFontCollection())
				{
					privateFontCollection.AddFontFile(file);
					FontFamily[] families = privateFontCollection.Families;
					foreach (FontFamily fontFamily in families)
					{
						list.Add(fontFamily.Name);
					}
				}
			}
			catch
			{
			}
			try
			{
				foreach (string item in NameTable(file))
				{
					if (!list.Contains(item))
					{
						list.Add(item);
					}
				}
				return list;
			}
			catch
			{
				return list;
			}
		}

		private static List<string> NameTable(string file)
		{
			List<string> list = new List<string>();
			byte[] d = File.ReadAllBytes(file);
			Func<int, int> func = (int o) => (int)(((uint)d[o] << 8) | (uint)d[o + 1]);
			Func<int, long> func2 = (int o) => (long)(((uint)d[o] << 24) | ((uint)d[o + 1] << 16) | ((uint)d[o + 2] << 8) | (uint)d[o + 3]);
			int num = func(4);
			for (int i = 0; i < num; i++)
			{
				int num2 = 12 + i * 16;
				if (num2 + 16 > d.Length)
				{
					break;
				}
				string @string = Encoding.ASCII.GetString(d, num2, 4);
				if (@string != "name")
				{
					continue;
				}
				int num3 = (int)func2(num2 + 8);
				int num4 = func(num3 + 2);
				int num5 = num3 + func(num3 + 4);
				for (int j = 0; j < num4; j++)
				{
					int num6 = num3 + 6 + j * 12;
					int num7 = func(num6);
					int num8 = func(num6 + 6);
					int num9 = func(num6 + 8);
					int num10 = num5 + func(num6 + 10);
					if ((num8 == 1 || num8 == 4 || num8 == 16 || num8 == 21) && num10 + num9 <= d.Length)
					{
						string text = ((num7 != 3 && num7 != 0) ? Encoding.ASCII.GetString(d, num10, num9) : Encoding.BigEndianUnicode.GetString(d, num10, num9));
						text = text.Trim('\0', ' ');
						if (text.Length > 0 && !list.Contains(text))
						{
							list.Add(text);
						}
					}
				}
				break;
			}
			return list;
		}
	}
}
