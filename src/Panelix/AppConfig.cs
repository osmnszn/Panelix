using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using Panelix.Display;

namespace Panelix
{
	public class AppConfig
	{
		public string ComPort = "AUTO";

		public int Brightness = 60;

		public Orientation Orientation;

		public int RefreshMs = 1000;

		public string ThemeSort = "az";

		public List<string> SensorTreeState = new List<string>();

		public string SensorWindowBounds;

		public bool SensorWindowTopMost;

		public int SensorWindowPanes = 1;

		// RivaTuner (AIDA64 bellegi) paylasimi: yeni kurulumlarda kapali (R12). SharedKeys bos/null ise hepsi paylasilir.
		public bool ShareSensors;

		public List<string> SharedKeys = new List<string>();

		// Ag ozellikleri ana anahtari (hava, ping, albüm kapagi): kapaliyken hicbir adrese baglanilmaz.
		public bool NetworkEnabled = true;

		// Ekran yanmasina karsi statik temalarda 10 dk'da bir ±2 px kaydirma (varsayilan kapali).
		public bool PixelShift;

		public string Theme = "full-panel";

		public string LastStillTheme;

		public double WeatherLatitude = 41.01;

		public double WeatherLongitude = 28.98;

		public string WeatherCity = "Istanbul";

		public bool WeatherEnabled = true;

		public string PingHost = "1.1.1.1";

		public bool Fahrenheit;

		public string NetworkAdapter = string.Empty;

		public string Disk = "C";

		public Dictionary<string, string> SensorOverrides = new Dictionary<string, string>();

		public string UiTheme = "koyu";

		public string UiAccent = "#FFD600";

		public bool MusicEnabled = true;

		public string EqStyle = "led";

		public bool BlackTransparent = true;

		public bool NightDim;

		public int NightFrom = 23;

		public int NightTo = 7;

		public int NightBrightness = 20;

		public bool MusicCovers = true;

		public string UiLanguage = string.Empty;

		public List<string> RecentVideos = new List<string>();

		public bool CloseToTray = true;

		public bool MinimizeToTray = true;

		public bool StartMinimized;

		public bool AskPawnIo = true;

		public bool AutoCloseOtherApp;

		public string DisplayMode = "tema";

		public string VideoFile = string.Empty;

		public int VideoFps = 15;

		public bool VideoFastTransfer;

		public bool DeviceVideo = true;

		public int ConfigRev = 115;

		public string VideoPriority = "katman";

		public string VideoStorage = "otomatik";

		public bool DeviceKeepOnlyCurrent;

		public List<string> FavoriteThemes = new List<string>();

		public int ScreenWidth;

		public int ScreenHeight;

		public List<string> FavoriteVideos = new List<string>();

		public string VideoOverlayTheme = string.Empty;

		public bool AutoOrientation = true;

		public int EditorGrid = 10;

		public bool EditorSnap = true;

		public static AppConfig Load()
		{
			try
			{
				if (File.Exists(AppPaths.ConfigFile))
				{
					JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
					AppConfig appConfig = javaScriptSerializer.Deserialize<AppConfig>(File.ReadAllText(AppPaths.ConfigFile));
					if (appConfig != null)
					{
						if (appConfig.SensorOverrides == null)
						{
							appConfig.SensorOverrides = new Dictionary<string, string>();
						}
						if (!File.ReadAllText(AppPaths.ConfigFile).Contains("\"ConfigRev\""))
						{
							appConfig.ConfigRev = 0;
						}
						if (appConfig.ConfigRev < 114)
						{
							appConfig.ConfigRev = 114;
						}
						if (appConfig.ConfigRev < 115)
						{
							if (appConfig.EqStyle == "cover")
							{
								appConfig.EqStyle = "led";
							}
							appConfig.ConfigRev = 115;
							appConfig.Save();
						}
						if (appConfig.SharedKeys == null)
						{
							appConfig.SharedKeys = new List<string>();
						}
						if (appConfig.FavoriteVideos == null)
						{
							appConfig.FavoriteVideos = new List<string>();
						}
						if (appConfig.FavoriteThemes == null)
						{
							appConfig.FavoriteThemes = new List<string>();
						}
						return appConfig;
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("Ayarlar okunamadi: " + ex.Message);
				try
				{
					string configFile = AppPaths.ConfigFile;
					string text = configFile + ".bak";
					File.Copy(configFile, configFile + ".bozuk", overwrite: true);
					if (File.Exists(text))
					{
						AppConfig appConfig2 = new JavaScriptSerializer().Deserialize<AppConfig>(File.ReadAllText(text));
						if (appConfig2 != null)
						{
							if (appConfig2.SensorOverrides == null)
							{
								appConfig2.SensorOverrides = new Dictionary<string, string>();
							}
							if (appConfig2.FavoriteVideos == null)
							{
								appConfig2.FavoriteVideos = new List<string>();
							}
							if (appConfig2.FavoriteThemes == null)
							{
								appConfig2.FavoriteThemes = new List<string>();
							}
							Log.Write("Ayarlar yedekten (settings.json.bak) geri yuklendi; bozuk dosya settings.json.bozuk olarak saklandi.");
							File.Copy(text, configFile, overwrite: true);
							return appConfig2;
						}
					}
				}
				catch (Exception ex2)
				{
					Log.Write("Ayar yedegi de okunamadi: " + ex2.Message);
				}
				Log.Write("Varsayilan ayarlar kullaniliyor.");
			}
			return new AppConfig();
		}

		public void Save()
		{
			try
			{
				string configFile = AppPaths.ConfigFile;
				string text = configFile + ".tmp";
				string destinationBackupFileName = configFile + ".bak";
				File.WriteAllText(text, Json.Pretty(new JavaScriptSerializer().Serialize(this)));
				if (File.Exists(configFile))
				{
					File.Replace(text, configFile, destinationBackupFileName, ignoreMetadataErrors: true);
				}
				else
				{
					File.Move(text, configFile);
				}
			}
			catch (Exception ex)
			{
				Log.Write("Ayarlar kaydedilemedi: " + ex.Message);
			}
		}

		public AppConfig Clone()
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			return javaScriptSerializer.Deserialize<AppConfig>(javaScriptSerializer.Serialize(this));
		}
	}
}
