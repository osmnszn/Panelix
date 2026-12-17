using System;
using System.IO;
using System.Linq;

namespace Panelix
{
	public static class AppPaths
	{
		private static string _root;

		public const string AssetSuffix = ".files";

		public const string PreviewFile = "preview.png";

		public const string PreviewJpg = "preview.jpg";

		public const string LoopExt = ".loop.jpg";

		public const string MusicVideoName = "Music background.mp4";

		public static string Root
		{
			get
			{
				if (_root != null)
				{
					return _root;
				}
				string text = DataOverride;
				if (string.IsNullOrEmpty(text))
				{
					string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
					text = ((!string.IsNullOrEmpty(folderPath)) ? Path.Combine(folderPath, "Panelix") : ExeDir);
				}
				try
				{
					Directory.CreateDirectory(text);
				}
				catch
				{
					text = ExeDir;
				}
				_root = text;
				return text;
			}
		}

		public static string ExeDir => AppDomain.CurrentDomain.BaseDirectory;

		public static string Themes => Path.Combine(Root, "Themes");

		public static string BuiltinThemes => Path.Combine(Themes, "Default themes");

		public static string MyThemes => Path.Combine(Themes, "My themes");

		public static string ImportedThemes => Path.Combine(Themes, "Imported");

		public static string ConfigFile => Path.Combine(Root, "settings.json");

		public static string Fonts => Path.Combine(ImportedThemes, "fonts");

		public static string Videos => Path.Combine(Root, "Videos");

		public static string BuiltinVideos => Path.Combine(Videos, "Default videos");

		public static string MyVideos => Path.Combine(Videos, "My videos");

		private static string _local;

		/// <summary>
		/// Yeniden uretilebilen dosyalar (onbellek, kapaklar, gunluk) icin yerel klasor: %LOCALAPPDATA%\Panelix (R01).
		/// Belgeler OneDrive ile esitlenince her kapak ve gunluk satiri buluta gidiyordu. Veri klasoru ortam degiskeniyle
		/// verilmisse (deneme/tasinabilir kullanim) her sey o klasorde kalir.
		/// </summary>
		public static string LocalRoot
		{
			get
			{
				if (_local != null)
				{
					return _local;
				}
				string text = Root;
				if (string.IsNullOrEmpty(DataOverride))
				{
					try
					{
						string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
						if (!string.IsNullOrEmpty(folderPath))
						{
							string text2 = Path.Combine(folderPath, "Panelix");
							Directory.CreateDirectory(text2);
							text = text2;
						}
					}
					catch
					{
						text = Root;
					}
				}
				_local = text;
				return text;
			}
		}

		/// <summary>Kullanicinin verdigi veri klasoru (PANELIX_VERI; eski adi EKRANPANELI_VERI de okunur).</summary>
		public static string DataOverride
		{
			get
			{
				string text = Environment.GetEnvironmentVariable("PANELIX_VERI");
				if (string.IsNullOrEmpty(text))
				{
					text = Environment.GetEnvironmentVariable("EKRANPANELI_VERI");
				}
				return text;
			}
		}

		/// <summary>
		/// Eski surumun Belgeler\Panelix\Cache klasorunu ve gunlugunu bir kez yerel klasore tasir.
		/// Yalnizca programin kendi urettigi dosyalar tasinir; tasinamayan dosya yerinde kalir (yeniden uretilir).
		/// </summary>
		public static void MigrateLocal()
		{
			try
			{
				string local = LocalRoot;
				if (string.Equals(Path.GetFullPath(local).TrimEnd('\\', '/'), Path.GetFullPath(Root).TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
				{
					return;
				}
				string text = Path.Combine(Root, "Cache");
				if (Directory.Exists(text))
				{
					string text2 = Path.Combine(local, "Cache");
					foreach (string item in Directory.GetFiles(text, "*", SearchOption.AllDirectories))
					{
						try
						{
							string text3 = Path.Combine(text2, item.Substring(text.Length).TrimStart('\\', '/'));
							Directory.CreateDirectory(Path.GetDirectoryName(text3));
							if (File.Exists(text3))
							{
								File.Delete(item);
							}
							else
							{
								File.Move(item, text3);
							}
						}
						catch
						{
						}
					}
					foreach (string item2 in Directory.GetDirectories(text, "*", SearchOption.AllDirectories).OrderByDescending((string d) => d.Length))
					{
						try
						{
							Directory.Delete(item2, recursive: false);
						}
						catch
						{
						}
					}
					try
					{
						Directory.Delete(text, recursive: false);
					}
					catch
					{
					}
				}
				foreach (string text4 in new string[3] { "Panelix.log", "Panelix.log.1", "Panelix.log.2" })
				{
					string text5 = Path.Combine(Root, text4);
					string text6 = Path.Combine(local, text4);
					try
					{
						if (File.Exists(text5) && !File.Exists(text6))
						{
							File.Move(text5, text6);
						}
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
		}

		public static string Cache => Path.Combine(LocalRoot, "Cache");

		public static string Thumbnails => Path.Combine(Cache, "thumbnails");

		public static string DeviceIndex => Path.Combine(Cache, "device-index.json");

		public static string PreviewIn(string assetDir)
		{
			string text = Path.Combine(assetDir, "preview.jpg");
			if (File.Exists(text))
			{
				return text;
			}
			string text2 = Path.Combine(assetDir, "preview.png");
			return (!File.Exists(text2)) ? null : text2;
		}

		public static void EnsureLayout()
		{
			string[] array = new string[6] { BuiltinThemes, MyThemes, ImportedThemes, BuiltinVideos, MyVideos, Cache };
			foreach (string path in array)
			{
				try
				{
					Directory.CreateDirectory(path);
				}
				catch
				{
				}
			}
		}

		public static void MigrateLayout()
		{
			EnsureLayout();
		}
	}
}
