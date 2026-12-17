using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Panelix.Display;
using Panelix.Sensors;
using Panelix.Theming;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace Panelix.App
{
	public sealed class AppController : IDisposable
	{
		private readonly Renderer _displayRenderer = new Renderer
		{
			Intro = true
		};

		private readonly object _themeLock = new object();

		private Theme _theme;

		private string _themeName;

		private DateTime _themeStamp;

		private readonly object _videoLock = new object();

		private VideoPlayer _video;

		private Theme _videoOnlyTheme;

		private Theme _overlaySource;

		private Theme _overlayTheme;

		private readonly Timer _nightTimer;

		private bool _nightWas;

		private string _ovName;

		private DateTime _ovStamp;

		private Theme _ovTheme;

		private int _videoRot;

		private readonly Renderer _overlayRenderer = new Renderer
		{
			Intro = true
		};

		private Theme _overlaySrc2;

		private Theme _overlayAlpha;

		private static long _carrierLen = -1L;

		public const long OldCarrierLength = 11302L;

		private string _carPath;

		private bool _carIs;

		private DateTime _carAt;

		private const string TaskName = "Panelix";

		private const string OldTaskName = "EkranPaneli";

		private const string ProgId = "EkranPaneli.Tema";

		public AppConfig Config { get; private set; }

		public SensorHub Sensors { get; private set; }

		public DisplayService Display { get; private set; }

		/// <summary>Secili tema okunamadiysa adi (R10); okununca null.</summary>
		public volatile string ThemeError;

		public Theme CurrentTheme
		{
			get
			{
				bool flag = false;
				Theme theme2;
				lock (_themeLock)
				{
					string text = Config.Theme ?? "full-panel";
					string path = ThemeStore.JsonPath(text);
					DateTime dateTime = ((!File.Exists(path)) ? DateTime.MinValue : File.GetLastWriteTimeUtc(path));
					if (_theme == null || text != _themeName || dateTime != _themeStamp)
					{
						try
						{
							Theme theme = Theme.Load(text);
							if (theme == null)
							{
								theme = DefaultThemes.Full();
								Log.Write("Tema bulunamadi: " + text + ", varsayilan kullaniliyor");
							}
							_theme = theme;
							ThemeError = null;
							if (_themeName != null)
							{
								Log.Write("Tema yuklendi: " + text);
							}
						}
						catch (Exception ex)
						{
							Log.Write("Tema okunamadi (" + text + "): " + ex.Message);
							// R10: sessiz kalmasin; arayuzde uyari, bozuk dosyanin bir kopyasi .bozuk olarak saklanir (asil dosyaya dokunulmaz)
							ThemeError = text;
							try
							{
								if (File.Exists(path))
								{
									File.Copy(path, path + ".bozuk", overwrite: true);
								}
							}
							catch
							{
							}
							if (_theme == null)
							{
								_theme = DefaultThemes.Full();
							}
						}
						_themeName = text;
						_themeStamp = dateTime;
						_displayRenderer.ClearCache();
						Display.Redraw();
						flag = true;
					}
					theme2 = _theme;
				}
				if (flag)
				{
					Action themeChanged = this.ThemeChanged;
					if (themeChanged != null)
					{
						try
						{
							themeChanged();
							return theme2;
						}
						catch
						{
							return theme2;
						}
					}
				}
				return theme2;
			}
		}

		/// <summary>Panelix penceresi ekranda mi (MainForm bildirir). Gorunurken her sensor okunur (canli degerler, onizlemeler).</summary>
		public volatile bool UiVisible = true;

		/// <summary>Tema duzenleyici ya da sensor penceresi acikken her sey okunur.</summary>
		public volatile bool FullSensorsWanted;

		private SensorDemand _demand;

		private object _demandKey;

		/// <summary>Su an hangi sensorlere ihtiyac var (R44): ekrandaki tema + paylasilan sensorler; pencere aciksa hepsi.</summary>
		public SensorDemand CurrentDemand()
		{
			AppConfig c = Config;
			if (UiVisible || FullSensorsWanted)
			{
				return SensorDemand.Everything;
			}
			Theme t = DisplayTheme;
			object key = Tuple.Create<object, string, int, string>(t, c.DisplayMode, c.ShareSensors ? (c.SharedKeys.Count * 31 + string.Join("|", c.SharedKeys).GetHashCode()) : 0, c.EqStyle);
			SensorDemand d = _demand;
			if (d != null && object.Equals(_demandKey, key))
			{
				return d;
			}
			d = new SensorDemand();
			d.AddTheme(t);
			if (c.ShareSensors)
			{
				foreach (string k in c.SharedKeys)
				{
					d.Keys.Add(k);
				}
			}
			_demand = d;
			_demandKey = key;
			return d;
		}

		public Theme DisplayTheme
		{
			get
			{
				Theme t = CurrentTheme;
				if (Config.DisplayMode != "video")
				{
					return t;
				}
				Theme theme = OverlayThemeForVideo();
				if (theme != null)
				{
					t = theme;
					if (!object.ReferenceEquals(_overlaySource, t))
					{
						Theme theme2 = t.Clone();
						if (Renderer.IsMostlyOpaque(theme2.BackgroundImage))
						{
							theme2.BackgroundImage = null;
						}
						theme2.BackgroundVideo = null;
						theme2.Widgets.RemoveAll((Widget w) => w.Type == "image" && w.X <= 0 && w.Y <= 0 && w.W >= t.Width - 2 && w.H >= t.Height - 2 && Renderer.IsMostlyOpaque(w.Image));
						_overlayTheme = theme2;
						_overlaySource = t;
					}
					return _overlayTheme;
				}
				bool flag = Config.Orientation == Orientation.Dikey || Config.Orientation == Orientation.DikeyTers;
				int num = ((!flag) ? 800 : 480);
				int height = ((!flag) ? 480 : 800);
				if (_videoOnlyTheme == null || _videoOnlyTheme.Width != num)
				{
					_videoOnlyTheme = new Theme
					{
						Name = "Video",
						Width = num,
						Height = height,
						Background = "#000000"
					};
				}
				return _videoOnlyTheme;
			}
		}

		public string ActiveVideoPath
		{
			get
			{
				string text = ((!(Config.DisplayMode == "video")) ? CurrentTheme.BackgroundVideo : Config.VideoFile);
				if (string.IsNullOrWhiteSpace(text))
				{
					return null;
				}
				try
				{
					return ThemeStore.Resolve(text);
				}
				catch
				{
					return null;
				}
			}
		}

		public VideoPlayer Video
		{
			get
			{
				lock (_videoLock)
				{
					return _video;
				}
			}
		}

		public bool VideoActive => Video != null;

		public bool DeviceVideoWanted
		{
			get
			{
				try
				{
					return DeviceVideoRequest() != null;
				}
				catch
				{
					return false;
				}
			}
		}

		public bool SensorsNeedFrames
		{
			get
			{
				string text = Config.VideoPriority ?? "katman";
				if (text == "akici")
				{
					return false;
				}
				if (text == "katman")
				{
					return false;
				}
				return HasSensorWidgets(DisplayTheme);
			}
		}

		public event Action ThemeChanged;

		public AppController(bool demo)
		{
			AppPaths.EnsureLayout();
			DefaultThemes.EnsureWritten();
			ThemeHousekeeping.Run(DefaultThemes.CurrentVersion);
			Config = AppConfig.Load();
			if (!File.Exists(AppPaths.ConfigFile))
			{
				Config.Save();
			}
			if (string.Equals(Config.Theme, "weather", StringComparison.OrdinalIgnoreCase) && !File.Exists(ThemeStore.JsonPath("weather")))
			{
				Config.Theme = "clock-weather";
				Config.Save();
			}
			if (string.Equals(Config.Theme, "MIKU", StringComparison.OrdinalIgnoreCase) && !File.Exists(ThemeStore.JsonPath("MIKU")) && File.Exists(ThemeStore.JsonPath("MIKU_Color change")))
			{
				Config.Theme = "MIKU_Color change";
				Config.Save();
			}
			Sensors = new SensorHub(() => Config, demo);
			Sensors.Demand = CurrentDemand;
			Net.Enabled = () => Config.NetworkEnabled;
			Display = new DisplayService(RenderForDisplay, () => Config, EffectiveOrientation, FrameIntervalMs);
			Display.DeviceVideoRequest = DeviceVideoRequest;
			Display.RenderOverlay = RenderOverlay;
			Renderer.SpectrumStyleOf = () => Config.EqStyle;
			Display.FastOverlay = () => (Config.MusicEnabled && HasSpectrum(DisplayTheme)) || Renderer.IsAnimated(DisplayTheme);
			Display.CarrierOverlay = PlayingCarrier;
			Display.ThemeName = delegate
			{
				Theme displayTheme = DisplayTheme;
				return (displayTheme == null) ? string.Empty : displayTheme.Name;
			};
			Display.BrightnessNow = EffectiveBrightness;
			Display.FrameKey = StillFrameKey;
			_nightTimer = new Timer(delegate
			{
				NightCheck();
			}, null, 30000, 30000);
		}

		public bool NightActive(DateTime now)
		{
			AppConfig config = Config;
			if (!config.NightDim)
			{
				return false;
			}
			int num = Math.Max(0, Math.Min(23, config.NightFrom));
			int num2 = Math.Max(0, Math.Min(23, config.NightTo));
			int hour = now.Hour;
			if (num == num2)
			{
				return false;
			}
			return (num < num2) ? (hour >= num && hour < num2) : (hour >= num || hour < num2);
		}

		public int EffectiveBrightness()
		{
			AppConfig config = Config;
			return (!NightActive(DateTime.Now)) ? config.Brightness : Math.Min(config.Brightness, Math.Max(5, config.NightBrightness));
		}

		private void NightCheck()
		{
			try
			{
				bool flag = NightActive(DateTime.Now);
				if (flag != _nightWas)
				{
					_nightWas = flag;
					Log.Write((!flag) ? "Gece kisma bitti" : "Gece kisma basladi");
					Display.SetBrightness(EffectiveBrightness());
				}
			}
			catch
			{
			}
		}

		public void Start()
		{
			Sensors.Start();
			Display.Start();
		}

		private Theme OverlayThemeForVideo()
		{
			string videoOverlayTheme = Config.VideoOverlayTheme;
			if (string.IsNullOrEmpty(videoOverlayTheme))
			{
				return null;
			}
			try
			{
				string path = ThemeStore.JsonPath(videoOverlayTheme);
				if (!File.Exists(path))
				{
					return null;
				}
				DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(path);
				if (_ovTheme == null || _ovName != videoOverlayTheme || _ovStamp != lastWriteTimeUtc)
				{
					_ovTheme = Theme.Load(videoOverlayTheme);
					_ovName = videoOverlayTheme;
					_ovStamp = lastWriteTimeUtc;
				}
				return _ovTheme;
			}
			catch
			{
				return null;
			}
		}

		public int ActiveVideoRotation(string path)
		{
			if (Config.DisplayMode == "video" || path == null)
			{
				return 0;
			}
			try
			{
				return ThemeVideo.RotationFor(CurrentTheme, path);
			}
			catch
			{
				return 0;
			}
		}

		private void EnsureVideo(Theme t)
		{
			string activeVideoPath = ActiveVideoPath;
			int num = ActiveVideoRotation(activeVideoPath);
			VideoPlayer old = null;
			lock (_videoLock)
			{
				if (activeVideoPath == null || !VideoPlayer.IsSupported(activeVideoPath) || IsCarrierFile(activeVideoPath))
				{
					if (_video != null)
					{
						old = _video;
						_video = null;
						Display.Redraw();
					}
				}
				else if (_video == null || !string.Equals(_video.Path, activeVideoPath, StringComparison.OrdinalIgnoreCase) || _videoRot != num)
				{
					old = _video;
					_video = new VideoPlayer(activeVideoPath, t.Width, t.Height, num);
					_videoRot = num;
					Log.Write("Video başlatıldı: " + activeVideoPath + ((num == 0) ? string.Empty : (" (" + num + "° döndürülerek)")));
				}
			}
			if (old == null)
			{
				return;
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					old.Dispose();
				}
				catch
				{
				}
			});
		}

		public Bitmap RenderFrame(Renderer r)
		{
			Theme displayTheme = DisplayTheme;
			EnsureVideo(displayTheme);
			Bitmap bitmap = null;
			VideoPlayer video = Video;
			if (video != null)
			{
				bitmap = video.GetFrame();
			}
			try
			{
				return r.Render(displayTheme, Sensors.Current, bitmap);
			}
			finally
			{
				bitmap?.Dispose();
			}
		}

		/// <summary>Durağan temada kareyi belirleyenler; aynıysa çizim atlanır (R47). Pencere açıkken ya da hareketli temada null.</summary>
		private object StillFrameKey()
		{
			if (UiVisible || FullSensorsWanted || Config.DisplayMode == "video" || Video != null)
			{
				return null;
			}
			Theme t = DisplayTheme;
			if (t == null || Renderer.IsAnimated(t) || HasSpectrum(t) || !string.IsNullOrEmpty(t.BackgroundVideo))
			{
				return null;
			}
			// Saat de sensor turuyla geliyor (time.*): yeni tur yoksa ekrandaki hicbir sey degismez
			return Tuple.Create<object, object, object, int, Point>(Sensors.Current, t, Config, EffectiveBrightness(), PixelShiftNow());
		}

		private static readonly Point[] ShiftSteps = new Point[9]
		{
			new Point(0, 0),
			new Point(2, 0),
			new Point(2, 2),
			new Point(0, 2),
			new Point(-2, 2),
			new Point(-2, 0),
			new Point(-2, -2),
			new Point(0, -2),
			new Point(2, -2)
		};

		/// <summary>Ekran yanmasina karsi kaydirma (R38): ayarda aciksa ve tema duraganken 10 dakikada bir sonraki adim.</summary>
		private Point PixelShiftNow()
		{
			if (!Config.PixelShift || Config.DisplayMode == "video" || Video != null)
			{
				return Point.Empty;
			}
			Theme t = DisplayTheme;
			if (t == null || Renderer.IsAnimated(t) || HasSpectrum(t))
			{
				return Point.Empty;
			}
			long step = DateTime.UtcNow.Ticks / TimeSpan.FromMinutes(10.0).Ticks;
			return ShiftSteps[(int)(step % ShiftSteps.Length)];
		}

		/// <summary>Ekran sayfasindaki onizleme acik mi (MainForm bildirir). Aciksa ekrana giden kare onizlemeye de verilir (R31).</summary>
		public volatile bool PreviewWanted;

		private readonly object _lastFrameLock = new object();

		private Bitmap _lastFrame;

		private DateTime _lastFrameAt;

		/// <summary>Ekrana son gonderilen karenin kopyasi; yoksa ya da maxAgeMs'den eskiyse null (cagiran kendisi cizer).</summary>
		public Bitmap LastDisplayFrameCopy(int maxAgeMs)
		{
			lock (_lastFrameLock)
			{
				if (_lastFrame == null || (DateTime.UtcNow - _lastFrameAt).TotalMilliseconds > (double)maxAgeMs || !Display.Connected)
				{
					return null;
				}
				return (Bitmap)_lastFrame.Clone();
			}
		}

		private void KeepForPreview(Bitmap b)
		{
			lock (_lastFrameLock)
			{
				_lastFrame?.Dispose();
				_lastFrame = null;
				if (b != null && PreviewWanted)
				{
					_lastFrame = (Bitmap)b.Clone();
					_lastFrameAt = DateTime.UtcNow;
				}
			}
		}

		private Bitmap RenderForDisplay()
		{
			Bitmap bitmap = RenderShifted();
			try
			{
				KeepForPreview(bitmap);
			}
			catch
			{
			}
			return bitmap;
		}

		private Bitmap RenderShifted()
		{
			Bitmap bitmap = RenderFrame(_displayRenderer);
			Point shift = PixelShiftNow();
			if (bitmap == null || shift.IsEmpty)
			{
				return bitmap;
			}
			try
			{
				Bitmap moved = new Bitmap(bitmap.Width, bitmap.Height, bitmap.PixelFormat);
				using (Graphics g = Graphics.FromImage(moved))
				{
					g.Clear(Color.Black);
					g.DrawImageUnscaled(bitmap, shift.X, shift.Y);
				}
				bitmap.Dispose();
				return moved;
			}
			catch
			{
				return bitmap;
			}
		}

		private static bool IsCarrierLength(long len)
		{
			return len == _carrierLen || len == 11302;
		}

		public static bool IsCarrierVideo(string rel)
		{
			if (string.IsNullOrEmpty(rel))
			{
				return false;
			}
			try
			{
				return IsCarrierFile(ThemeStore.Resolve(rel));
			}
			catch
			{
				return false;
			}
		}

		private bool PlayingCarrier()
		{
			string activeVideoPath = ActiveVideoPath;
			if (activeVideoPath == null)
			{
				return false;
			}
			if (activeVideoPath == _carPath && (DateTime.UtcNow - _carAt).TotalSeconds < 2.0)
			{
				return _carIs;
			}
			bool flag = IsCarrierFile(activeVideoPath);
			_carPath = activeVideoPath;
			_carIs = flag;
			_carAt = DateTime.UtcNow;
			return flag;
		}

		public static bool IsCarrierFile(string full)
		{
			try
			{
				if (string.IsNullOrEmpty(full))
				{
					return false;
				}
				if (_carrierLen < 0)
				{
					using (Stream stream = typeof(AppController).Assembly.GetManifestResourceStream("Panelix.tasiyici.mp4"))
					{
						_carrierLen = stream?.Length ?? 0;
					}
				}
				return _carrierLen > 0 && File.Exists(full) && IsCarrierLength(new FileInfo(full).Length);
			}
			catch
			{
				return false;
			}
		}

		public static Theme MakeOverlayTheme(Theme t)
		{
			Theme theme = t.Clone();
			theme.Background = ((!IsCarrierVideo(t.BackgroundVideo)) ? "#00000000" : ((!string.IsNullOrEmpty(t.Background)) ? t.Background : "#000000"));
			if (!string.IsNullOrEmpty(t.BackgroundImage) && !Renderer.IsMostlyOpaque(t.BackgroundImage))
			{
				theme.Widgets.Insert(0, new Widget
				{
					Type = "image",
					Image = t.BackgroundImage,
					X = 0,
					Y = 0,
					W = t.Width,
					H = t.Height
				});
			}
			theme.BackgroundImage = null;
			theme.BackgroundVideo = null;
			theme.Widgets.RemoveAll((Widget w) => w.Type == "image" && w.X <= 0 && w.Y <= 0 && w.W >= t.Width - 2 && w.H >= t.Height - 2 && Renderer.IsMostlyOpaque(w.Image));
			return theme;
		}

		private Bitmap RenderOverlay()
		{
			Theme displayTheme = DisplayTheme;
			if (displayTheme == null || displayTheme.Widgets.Count == 0)
			{
				return null;
			}
			if (!object.ReferenceEquals(_overlaySrc2, displayTheme))
			{
				_overlayAlpha = MakeOverlayTheme(displayTheme);
				_overlaySrc2 = displayTheme;
				_overlayRenderer.ClearCache();
			}
			return _overlayRenderer.Render(_overlayAlpha, Sensors.Current, null);
		}

		private DeviceVideoJob DeviceVideoRequest()
		{
			string activeVideoPath = ActiveVideoPath;
			if (activeVideoPath == null || !File.Exists(activeVideoPath) || !VideoPlayer.IsSupported(activeVideoPath))
			{
				return null;
			}
			if (SensorsNeedFrames)
			{
				return null;
			}
			int rotate;
			switch (EffectiveOrientation())
			{
			case Orientation.Dikey:
				rotate = 270;
				break;
			case Orientation.DikeyTers:
				rotate = 90;
				break;
			case Orientation.YatayTers:
				rotate = 180;
				break;
			default:
				rotate = 0;
				break;
			}
			DeviceVideoJob deviceVideoJob = new DeviceVideoJob();
			deviceVideoJob.Source = activeVideoPath;
			deviceVideoJob.Rotate = rotate;
			deviceVideoJob.SrcRotate = ActiveVideoRotation(activeVideoPath);
			return deviceVideoJob;
		}

		public static bool HasSpectrum(Theme t)
		{
			if (t == null || t.Widgets == null)
			{
				return false;
			}
			foreach (Widget widget in t.Widgets)
			{
				if (!widget.Hidden && widget.Type == "spectrum")
				{
					return true;
				}
			}
			return false;
		}

		public static bool HasSensorWidgets(Theme t)
		{
			if (t == null || t.Widgets == null)
			{
				return false;
			}
			foreach (Widget widget in t.Widgets)
			{
				if (!widget.Hidden)
				{
					if (widget.Type == "value" || widget.Type == "bar" || widget.Type == "ring" || widget.Type == "chart" || widget.Type == "spectrum")
					{
						return true;
					}
					if (widget.Type == "text" && widget.Text != null && widget.Text.Contains("{"))
					{
						return true;
					}
				}
			}
			return false;
		}

		private int FrameIntervalMs()
		{
			if (Display != null && Display.DeviceVideoPlaying)
			{
				return Math.Max(250, Config.RefreshMs);
			}
			if (VideoActive)
			{
				return 1000 / Math.Max(1, Math.Min(30, Config.VideoFps));
			}
			if (Config.MusicEnabled && HasSpectrum(DisplayTheme))
			{
				return 100;
			}
			return Math.Max(250, Config.RefreshMs);
		}

		public Orientation EffectiveOrientation()
		{
			Orientation orientation = Config.Orientation;
			if (!Config.AutoOrientation)
			{
				return orientation;
			}
			Theme displayTheme = DisplayTheme;
			bool flag = displayTheme.Height > displayTheme.Width;
			bool flag2 = orientation == Orientation.Dikey || orientation == Orientation.DikeyTers;
			if (flag == flag2)
			{
				return orientation;
			}
			if (flag)
			{
				return (orientation != Orientation.YatayTers) ? Orientation.Dikey : Orientation.DikeyTers;
			}
			return (orientation == Orientation.DikeyTers) ? Orientation.YatayTers : Orientation.Yatay;
		}

		public void ApplyConfig(AppConfig newCfg)
		{
			AppConfig config = Config;
			Config = newCfg;
			Config.Save();
			if (config.Brightness != newCfg.Brightness || config.NightDim != newCfg.NightDim || config.NightFrom != newCfg.NightFrom || config.NightTo != newCfg.NightTo || config.NightBrightness != newCfg.NightBrightness)
			{
				_nightWas = NightActive(DateTime.Now);
				Display.SetBrightness(EffectiveBrightness());
			}
			if (config.ComPort != newCfg.ComPort)
			{
				Display.Reconnect();
			}
			if (config.Orientation != newCfg.Orientation || config.Theme != newCfg.Theme || config.DisplayMode != newCfg.DisplayMode || config.VideoFile != newCfg.VideoFile || config.VideoOverlayTheme != newCfg.VideoOverlayTheme || config.AutoOrientation != newCfg.AutoOrientation)
			{
				_overlaySource = null;
				Display.Redraw();
			}
			if (config.WeatherLatitude != newCfg.WeatherLatitude || config.WeatherLongitude != newCfg.WeatherLongitude || config.WeatherEnabled != newCfg.WeatherEnabled || config.Fahrenheit != newCfg.Fahrenheit)
			{
				Sensors.RefreshWeather();
			}
		}

		private static void Recycle(string path, bool dir)
		{
			try
			{
				if (dir)
				{
					FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
				}
				else
				{
					FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
				}
			}
			catch (Exception ex)
			{
				Log.Write("Geri donusum kutusuna tasinamadi, siliniyor: " + ex.Message);
				if (dir)
				{
					Directory.Delete(path, recursive: true);
				}
				else
				{
					File.Delete(path);
				}
			}
		}

		public void DeleteTheme(string name)
		{
			string path = ThemeStore.JsonPath(name);
			if (File.Exists(path))
			{
				Recycle(path, dir: false);
			}
			string path2 = ThemeStore.AssetDir(name);
			if (Directory.Exists(path2))
			{
				lock (_videoLock)
				{
					if (_video != null && _video.Path.StartsWith(Path.GetFullPath(path2), StringComparison.OrdinalIgnoreCase))
					{
						_video.Dispose();
						_video = null;
					}
				}
				try
				{
					Recycle(path2, dir: true);
				}
				catch (Exception ex)
				{
					Log.Write("Tema klasoru silinemedi: " + ex.Message);
				}
			}
			Log.Write("Tema silindi: " + name);
			if (!string.Equals(Config.Theme, name, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			string text = null;
			using (List<string>.Enumerator enumerator = Theme.ListNames().GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					string current = enumerator.Current;
					text = current;
				}
			}
			UseTheme(text ?? "full-panel");
		}

		private void ThemeNotice(string name)
		{
			if (!IsStillTheme(name) || Display.PlayingRemote != null)
			{
				Display.Notice(Lang.T("Tema yükleniyor"), ThemeTitle(name), StatusScreen.ThemePreviewPath(name));
			}
		}

		public void UseTheme(string name)
		{
			Display.ClearCancel();
			ThemeNotice(name);
			AppConfig appConfig = Config.Clone();
			appConfig.Theme = name;
			appConfig.DisplayMode = "tema";
			if (IsStillTheme(name))
			{
				appConfig.LastStillTheme = name;
			}
			ApplyConfig(appConfig);
		}

		public static string ThemeTitle(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return string.Empty;
			}
			try
			{
				Theme theme = Theme.Load(name);
				if (theme != null)
				{
					if (!string.IsNullOrWhiteSpace(theme.Name))
					{
						if (theme.Name != "Tema")
						{
							return Lang.T(theme.Name);
						}
						return name;
					}
					return name;
				}
				return name;
			}
			catch
			{
				return name;
			}
		}

		private static bool IsStillTheme(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return false;
			}
			try
			{
				Theme theme = Theme.Load(name);
				return theme != null && string.IsNullOrEmpty(theme.BackgroundVideo);
			}
			catch
			{
				return false;
			}
		}

		public void FallbackToStillTheme(string why)
		{
			string text = null;
			string[] array = new string[3] { Config.Theme, Config.LastStillTheme, "full-panel" };
			foreach (string text2 in array)
			{
				if (IsStillTheme(text2))
				{
					text = text2;
					break;
				}
			}
			if (text == null)
			{
				foreach (string item in Theme.ListNames())
				{
					if (IsStillTheme(item))
					{
						text = item;
						break;
					}
				}
			}
			if (text == null)
			{
				DefaultThemes.Full().Save("full-panel");
				text = "full-panel";
			}
			Display.CancelTransfer();
			Display.ClearCancel();
			ThemeNotice(text);
			AppConfig appConfig = Config.Clone();
			appConfig.DisplayMode = "tema";
			appConfig.VideoFile = string.Empty;
			appConfig.Theme = text;
			appConfig.LastStillTheme = text;
			Log.Write("Video silindi (" + why + "); videosuz temaya gecildi: " + text);
			ApplyConfig(appConfig);
		}

		public void PlayVideo(string file)
		{
			Display.ClearCancel();
			Display.Notice(Lang.T("Video açılıyor"), (!string.IsNullOrEmpty(file)) ? Path.GetFileName(file) : string.Empty, (!string.IsNullOrEmpty(file)) ? StatusScreen.VideoThumbCachePath(file) : null);
			AppConfig appConfig = Config.Clone();
			if (!string.IsNullOrEmpty(file))
			{
				appConfig.VideoFile = file;
				if (appConfig.RecentVideos == null)
				{
					appConfig.RecentVideos = new List<string>();
				}
				appConfig.RecentVideos.RemoveAll((string p) => string.Equals(p, file, StringComparison.OrdinalIgnoreCase));
				appConfig.RecentVideos.Insert(0, file);
				if (appConfig.RecentVideos.Count > 12)
				{
					appConfig.RecentVideos.RemoveRange(12, appConfig.RecentVideos.Count - 12);
				}
			}
			appConfig.DisplayMode = "video";
			ApplyConfig(appConfig);
		}

		public void SetMode(string mode)
		{
			Display.ClearCancel();
			if (mode == "video")
			{
				Display.Notice(Lang.T("Video açılıyor"), Path.GetFileName(Config.VideoFile ?? string.Empty), StatusScreen.VideoThumbCachePath(Config.VideoFile ?? string.Empty));
			}
			else
			{
				ThemeNotice(Config.Theme);
			}
			AppConfig appConfig = Config.Clone();
			appConfig.DisplayMode = ((!(mode == "video")) ? "tema" : "video");
			ApplyConfig(appConfig);
		}

		public static bool IsBuiltinTheme(string key)
		{
			return File.Exists(Path.Combine(AppPaths.BuiltinThemes, key + ".json"));
		}

		/// <summary>Iceri aktarilinca temanin alacagi ad (R51: ayni adli tema var mi diye once bakmak icin).</summary>
		public static string ImportName(string path)
		{
			if (Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase))
			{
				return Theme.SafeName(Path.GetFileNameWithoutExtension(path));
			}
			return Theme.SafeName(TurthemeImporter.PeekName(path));
		}

		/// <summary>"Ad", "Ad (2)", "Ad (3)"... ilk bos olan.</summary>
		public static string UniqueThemeName(string name, ICollection<string> reserved = null)
		{
			string text = name;
			int num = 2;
			while (ThemeStore.Exists(text) || (reserved != null && reserved.Contains(text)))
			{
				text = Theme.SafeName(name + " (" + num++ + ")");
			}
			return text;
		}

		public TurthemeImporter.Result ImportTheme(string path, bool apply = true, string targetName = null)
		{
			string text = Path.GetExtension(path).ToLowerInvariant();
			string name0 = targetName ?? ImportName(path);
			// Yerlesik temanin uzerine asla yazilmaz: ayni adda gelirse yeni adla eklenir (R51)
			if (IsBuiltinTheme(name0))
			{
				targetName = UniqueThemeName(name0);
				Log.Write("Ice aktarilan tema yerlesik bir temayla ayni adda; '" + targetName + "' olarak eklendi");
			}
			TurthemeImporter.Result result2;
			if (text == ".json")
			{
				Theme theme = Theme.FromJson(File.ReadAllText(path));
				string name = targetName ?? Theme.SafeName(Path.GetFileNameWithoutExtension(path));
				theme.Builtin = null;
				theme.Save(name);
				TurthemeImporter.Result result = new TurthemeImporter.Result();
				result.Name = name;
				result.Theme = theme;
				result2 = result;
			}
			else
			{
				result2 = TurthemeImporter.Import(path, targetName);
				Renderer.ReloadPrivateFonts();
			}
			_displayRenderer.ClearCache();
			if (apply)
			{
				UseTheme(result2.Name);
			}
			return result2;
		}

		public static bool AutoStartEnabled()
		{
			// R19: gorev "Panelix" adiyla kuruluyor; eski surumun "EkranPaneli" gorevi de sayilir (ilk yonetici acilisinda tasinir)
			return RunSchtasks("/Query /TN \"" + TaskName + "\"") == 0 || RunSchtasks("/Query /TN \"" + OldTaskName + "\"") == 0;
		}

		public static bool SetAutoStart(bool on)
		{
			if (!on)
			{
				RunSchtasks("/Delete /TN \"" + OldTaskName + "\" /F");
				return RunSchtasks("/Delete /TN \"" + TaskName + "\" /F") == 0;
			}
			return CreateTask(Process.GetCurrentProcess().MainModule.FileName);
		}

		private static bool CreateTask(string exe)
		{
			string name = WindowsIdentity.GetCurrent().Name;
			string contents = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n  <RegistrationInfo><Description>Panelix: Windows ile baslat</Description></RegistrationInfo>\r\n  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + X(name) + "</UserId><Delay>PT5S</Delay></LogonTrigger></Triggers>\r\n  <Principals><Principal id=\"Author\"><UserId>" + X(name) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\r\n  <Settings>\r\n    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>\r\n    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n    <AllowHardTerminate>true</AllowHardTerminate>\r\n    <StartWhenAvailable>true</StartWhenAvailable>\r\n    <IdleSettings><StopOnIdleEnd>false</StopOnIdleEnd><RestartOnIdle>false</RestartOnIdle></IdleSettings>\r\n    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n    <Enabled>true</Enabled>\r\n    <Hidden>false</Hidden>\r\n    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n    <Priority>5</Priority>\r\n  </Settings>\r\n  <Actions Context=\"Author\"><Exec><Command>\"" + X(exe) + "\"</Command><Arguments>--tepsi</Arguments><WorkingDirectory>" + X(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions>\r\n</Task>\r\n";
			string text = Path.Combine(Path.GetTempPath(), "panelix-gorev-" + Guid.NewGuid().ToString("N") + ".xml");
			try
			{
				File.WriteAllText(text, contents, Encoding.Unicode);
				int num = RunSchtasks("/Create /TN \"" + TaskName + "\" /XML \"" + text + "\" /F");
				if (num == 0)
				{
					RunSchtasks("/Delete /TN \"" + OldTaskName + "\" /F");
				}
				Log.Write("Windows ile baslat gorevi kuruldu: " + exe + " (sonuc " + num + ")");
				return num == 0;
			}
			catch (Exception ex)
			{
				Log.Write("Baslangic gorevi kurulamadi: " + ex.Message);
				return false;
			}
			finally
			{
				try
				{
					File.Delete(text);
				}
				catch
				{
				}
			}
		}

		private static string X(string s)
		{
			return SecurityElement.Escape(s ?? string.Empty);
		}

		/// <summary>Windows ile baslat gorevi baska (eski) bir exe'yi gosteriyor ve yetki olmadigi icin duzeltilemedi.</summary>
		public static volatile bool AutoStartBroken;

		public static void RepairAutoStart()
		{
			RepairAutoStart(fix: true);
		}

		public static void RepairAutoStart(bool fix)
		{
			try
			{
				string text = SchtasksOutput("/Query /TN \"" + TaskName + "\" /XML");
				bool old = false;
				if (text == null)
				{
					text = SchtasksOutput("/Query /TN \"" + OldTaskName + "\" /XML");
					old = text != null;
				}
				if (text != null)
				{
					string fileName = Process.GetCurrentProcess().MainModule.FileName;
					Match match = Regex.Match(text, "<Command>(.*?)</Command>", RegexOptions.Singleline);
					string text2 = ((!match.Success) ? string.Empty : WebUtility.HtmlDecode(match.Groups[1].Value).Trim().Trim('"'));
					bool flag = string.Equals(text2, fileName, StringComparison.OrdinalIgnoreCase);
					bool flag2 = text.IndexOf("<ExecutionTimeLimit>PT0S</ExecutionTimeLimit>", StringComparison.OrdinalIgnoreCase) < 0;
					if (old && fix)
					{
						// Eski adli gorev: yeni adla kur, eskisini sil
						Log.Write("Windows ile baslat gorevi yeni adina tasiniyor");
						CreateTask(fileName);
					}
					else if (!flag && !fix)
					{
						AutoStartBroken = true;
						Log.Write("Windows ile baslat gorevi eski bir konumu gosteriyor (" + text2 + "); yonetici yetkisi olmadan duzeltilemedi");
					}
					else if (!flag || flag2)
					{
						Log.Write("Windows ile baslat gorevi guncelleniyor (eski hedef: " + ((text2.Length != 0) ? text2 : "?") + ((!File.Exists(text2)) ? ", dosya yok" : string.Empty) + ")");
						CreateTask(fileName);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("Baslangic gorevi denetlenemedi: " + ex.Message);
			}
		}

		private static string SchtasksOutput(string args)
		{
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo("schtasks.exe", args);
				processStartInfo.CreateNoWindow = true;
				processStartInfo.UseShellExecute = false;
				processStartInfo.RedirectStandardOutput = true;
				processStartInfo.RedirectStandardError = true;
				ProcessStartInfo startInfo = processStartInfo;
				using (Process process = Process.Start(startInfo))
				{
					string text = process.StandardOutput.ReadToEnd();
					process.StandardError.ReadToEnd();
					process.WaitForExit(10000);
					return (process.ExitCode != 0) ? null : text;
				}
			}
			catch
			{
				return null;
			}
		}

		private static int RunSchtasks(string args)
		{
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo("schtasks.exe", args);
				processStartInfo.CreateNoWindow = true;
				processStartInfo.UseShellExecute = false;
				processStartInfo.RedirectStandardOutput = true;
				processStartInfo.RedirectStandardError = true;
				ProcessStartInfo startInfo = processStartInfo;
				using (Process process = Process.Start(startInfo))
				{
					process.StandardOutput.ReadToEnd();
					process.StandardError.ReadToEnd();
					process.WaitForExit(10000);
					return process.ExitCode;
				}
			}
			catch (Exception ex)
			{
				Log.Write("schtasks hatasi: " + ex.Message);
				return -1;
			}
		}

		public static bool FileAssociationEnabled()
		{
			try
			{
				using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Classes\\EkranPaneli.Tema\\shell\\open\\command"))
				{
					string text = ((registryKey != null) ? (registryKey.GetValue(string.Empty) as string) : null);
					return text != null && text.IndexOf(Process.GetCurrentProcess().MainModule.FileName, StringComparison.OrdinalIgnoreCase) >= 0;
				}
			}
			catch
			{
				return false;
			}
		}

		public static void SetFileAssociation(bool on)
		{
			try
			{
				RegistryKey currentUser = Registry.CurrentUser;
				if (on)
				{
					string fileName = Process.GetCurrentProcess().MainModule.FileName;
					using (RegistryKey registryKey = currentUser.CreateSubKey("Software\\Classes\\.turtheme"))
					{
						registryKey.SetValue(string.Empty, "EkranPaneli.Tema");
					}
					using (RegistryKey registryKey2 = currentUser.CreateSubKey("Software\\Classes\\EkranPaneli.Tema"))
					{
						registryKey2.SetValue(string.Empty, "Panelix teması");
					}
					using (RegistryKey registryKey3 = currentUser.CreateSubKey("Software\\Classes\\EkranPaneli.Tema\\DefaultIcon"))
					{
						registryKey3.SetValue(string.Empty, "\"" + fileName + "\",0");
					}
					using (RegistryKey registryKey4 = currentUser.CreateSubKey("Software\\Classes\\EkranPaneli.Tema\\shell\\open\\command"))
					{
						registryKey4.SetValue(string.Empty, "\"" + fileName + "\" \"%1\"");
					}
				}
				else
				{
					currentUser.DeleteSubKeyTree("Software\\Classes\\EkranPaneli.Tema", throwOnMissingSubKey: false);
					using (RegistryKey registryKey5 = currentUser.OpenSubKey("Software\\Classes\\.turtheme", writable: true))
					{
						if (registryKey5 != null && registryKey5.GetValue(string.Empty) as string== "EkranPaneli.Tema")
						{
							registryKey5.SetValue(string.Empty, string.Empty);
						}
					}
				}
				SHChangeNotify(134217728, 0, IntPtr.Zero, IntPtr.Zero);
			}
			catch (Exception ex)
			{
				Log.Write("Dosya iliskilendirmesi degistirilemedi: " + ex.Message);
			}
		}

		[DllImport("shell32.dll")]
		private static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);

		public void Dispose()
		{
			_nightTimer.Dispose();
			Display.Dispose();
			lock (_videoLock)
			{
				if (_video != null)
				{
					_video.Dispose();
				}
				_video = null;
			}
			Sensors.Dispose();
			_displayRenderer.Dispose();
		}
	}
}
