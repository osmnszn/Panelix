using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Panelix.App;

namespace Panelix.Display
{
	public sealed partial class DisplayService : IDisposable
	{
		public enum VideoPhases
		{
			None,
			Preparing,
			Uploading,
			Starting,
			Playing,
			Failed
		}

		private readonly Func<Bitmap> _render;

		private readonly Func<AppConfig> _config;

		private readonly Func<Orientation> _orientation;

		private readonly Func<int> _intervalMs;

		private readonly ConcurrentQueue<Action<RevCDevice>> _commands = new ConcurrentQueue<Action<RevCDevice>>();

		private Thread _thread;

		private volatile bool _stop;

		private volatile bool _forceFull;

		private volatile bool _forceReconnect;

		private volatile bool _paused;

		private DateTime _pauseChangedAt = DateTime.MinValue;

		private int[] _lastSent;

		public Func<DeviceVideoJob> DeviceVideoRequest;

		private volatile string _playingRemote;

		private string _failedKey;

		private volatile string _noticeTitle;

		private volatile string _noticeSub;

		private volatile string _noticeImage;

		private volatile string _noticeTag;

		private DateTime _lastStatusFrame = DateTime.MinValue;

		private double _lastStatusProg = -2.0;

		private Bitmap _thumbFor;

		private string _thumbForPath;

		private volatile bool _overlayRedraw;

		private volatile bool _goodbye;

		private DateTime _testUntil = DateTime.MinValue;

		private int _testShown = -1;

		public Func<int> BrightnessNow;

		private long _shown;

		private bool _fullFramesOnly;

		private DateTime _stillLogAt = DateTime.UtcNow;

		private long _stillShown0;

		private string _playingKey;

		private string _fallbackRemote;

		public const long MinFreeKb = 300L;

		private const string IntDirC = "/root/video/";

		private const string SdDirC = "/mnt/SDCARD/video/";

		private static readonly string[] VideoExts = new string[6] { ".mp4", ".m4v", ".mov", ".avi", ".mkv", ".wmv" };

		public Func<SpaceRequest, List<string>> SpaceChooser;

		private readonly object _storLock = new object();

		private bool _storBusy;

		private readonly List<Action<StorageSnapshot>> _storWaiters = new List<Action<StorageSnapshot>>();

		public Func<IEnumerable<string>> CandidateSources;

		private DateTime _connectReadAt = DateTime.MinValue;

		private DateTime _diagAt = DateTime.MaxValue;

		private string _diagWhen;

		private int[] _lastOverlay;

		private int[] _ovBufA;

		private int[] _ovBufB;

		public Func<Bitmap> RenderOverlay;

		private string _lastPort;

		private DateTime _lastUsbRestart = DateTime.MinValue;

		private volatile bool _usbRestartRequested;

		private volatile bool _cancel;

		private volatile string _pendingDelete;

		private volatile string _skipKey;

		private volatile string _currentKey;

		private int _writeTimeouts;

		private DateTime _overlaySuspendedUntil = DateTime.MinValue;

		private DateTime _lastOverlayAt = DateTime.MinValue;


		private int _overlayRefreshMs;

		private int _overlayLogs;

		private const int OverlayBudget = 40000;

		public Func<bool> FastOverlay;

		public Func<bool> CarrierOverlay;

		public Func<string> ThemeName;

		private bool _kbLast = true;

		private bool _kbKnown;

		private int _ovInterval = 80;

		private readonly Stopwatch _ovClock = Stopwatch.StartNew();

		private double _ovLastStart;

		private readonly List<double> _ovCosts = new List<double>();

		private readonly List<double> _ovPeriods = new List<double>();

		private double _ovPenaltyUntil;

		private double _ovLastQuery;

		private double _devRate = 18.0;

		private double _rcAt = -1.0;

		private long _rcLast = -1L;

		private int _ovMinInterval = 48;

		private int _ovVisCount;

		private double _ovVisiblePct = 100.0;

		private DateTime _ovLogAt = DateTime.MinValue;

		private int _ovSent;

		private int _ovBad;

		private double _ovSentMs;

		private double _ovRenderMs;

		private double _ovPx;

		private double _ovKB;

		private DateTime _ovStatAt = DateTime.UtcNow;

		private int _frames;

		private int _statFrames;

		private double _renderMs;

		private DateTime _fpsStart = DateTime.UtcNow;

		private DateTime _statStart = DateTime.UtcNow;

		private bool _fineTimer;

		public string Status { get; private set; }

		public bool Connected { get; private set; }

		public string DeviceInfo { get; private set; }

		public DeviceModel Model { get; private set; }

		public double Fps { get; private set; }

		public bool BlockedByOtherApp { get; private set; }

		public string VideoState { get; private set; }

		public bool DeviceVideoPlaying => _playingRemote != null;

		public DateTime LastFullAt { get; private set; }

		public string PortName => _lastPort;

		public bool TestRunning => DateTime.UtcNow < _testUntil;

		public bool Paused
		{
			get
			{
				return _paused;
			}
			set
			{
				_paused = value;
				_pauseChangedAt = DateTime.UtcNow;
				Log.Write((!value) ? "Kullanici ekrani acti" : "Kullanici ekrani kapatti");
				if (value)
				{
					_commands.Enqueue(delegate(RevCDevice d)
					{
						d.ScreenOff();
					});
					return;
				}
				_commands.Enqueue(delegate(RevCDevice d)
				{
					d.ScreenOn();
					d.SetBrightness(CurBrightness());
					_playingRemote = null;
				});
				_forceFull = true;
			}
		}

		public VideoPhases VideoPhase { get; private set; }

		public double VideoProgress { get; private set; }

		public long ShownCounter => Interlocked.Read(ref _shown);

		public string PlayingRemote => _playingRemote;

		public StorageSnapshot LastStorage { get; private set; }

		public bool StorageBusy => _storBusy;

		public string OverlayStatus { get; private set; }

		public bool TransferActive
		{
			get
			{
				VideoPhases videoPhase = VideoPhase;
				return videoPhase == VideoPhases.Preparing || videoPhase == VideoPhases.Uploading || (videoPhase == VideoPhases.Starting && _currentKey != null && _playingRemote == null);
			}
		}

		public bool DeviceFrozen { get; private set; }

		/// <summary>R25: cihazin tek bakista durumu (dagitik bayraklardan turetilir; tani ve arayuz icin).</summary>
		public enum DeviceStates
		{
			Baglaniyor,
			Hazir,
			Yukleniyor,
			VideoBasliyor,
			Katman,
			Kurtariliyor,
			Kapali
		}

		public DeviceStates State
		{
			get
			{
				if (_paused)
				{
					return DeviceStates.Kapali;
				}
				if (DeviceFrozen || _recFirstErr != DateTime.MinValue)
				{
					return DeviceStates.Kurtariliyor;
				}
				if (!Connected)
				{
					return DeviceStates.Baglaniyor;
				}
				switch (VideoPhase)
				{
				case VideoPhases.Preparing:
				case VideoPhases.Uploading:
					return DeviceStates.Yukleniyor;
				case VideoPhases.Starting:
					return DeviceStates.VideoBasliyor;
				case VideoPhases.Playing:
					return DeviceStates.Katman;
				default:
					return DeviceStates.Hazir;
				}
			}
		}

		public bool OverlaySuspended => DateTime.UtcNow < _overlaySuspendedUntil;

		private bool OverlayOnCarrier
		{
			get
			{
				try
				{
					return CarrierOverlay != null && CarrierOverlay();
				}
				catch
				{
					return false;
				}
			}
		}

		private bool OverlayIsFast
		{
			get
			{
				try
				{
					return FastOverlay != null && FastOverlay();
				}
				catch
				{
					return false;
				}
			}
		}

		public double DeviceRenderRate => _devRate;

		public double OverlayVisiblePct => _ovVisiblePct;

		public double OverlayRate { get; private set; }

		public event Action StatusChanged;

		public event Action StorageChanged;

		public DisplayService(Func<Bitmap> render, Func<AppConfig> config, Func<Orientation> orientation = null, Func<int> intervalMs = null)
		{
			_render = render;
			_config = config;
			_orientation = orientation ?? ((Func<Orientation>)(() => _config().Orientation));
			_intervalMs = intervalMs ?? ((Func<int>)(() => Math.Max(250, _config().RefreshMs)));
			Status = "Başlatılıyor";
		}

		public void Start()
		{
			_thread = new Thread(Loop)
			{
				IsBackground = true,
				Name = "Ekran",
				// Islem BelowNormal; ekrana gonderim bir ust seviyede kalsin ki oyun yukunde de akici olsun (R46)
				Priority = ThreadPriority.AboveNormal
			};
			_thread.Start();
		}

		public void SetBrightness(int p)
		{
			_commands.Enqueue(delegate(RevCDevice d)
			{
				d.SetBrightness(p);
			});
		}

		public void RunOnDevice(Action<RevCDevice> work, Action<Exception> done, bool stopVideoFirst = false)
		{
			if (!Connected)
			{
				done(new InvalidOperationException("Ekran bağlı değil."));
				return;
			}
			_commands.Enqueue(delegate(RevCDevice d)
			{
				Exception ex = null;
				if (stopVideoFirst)
				{
					StopVideoAndShowFrame(d);
				}
				try
				{
					work(d);
				}
				catch (Exception ex2)
				{
					ex = ex2;
				}
				UploadCancelledException ex3 = ex as UploadCancelledException;
				if (ex3 != null)
				{
					_pendingDelete = ex3.Remote;
					_lastUsbRestart = DateTime.MinValue;
					_usbRestartRequested = true;
					_forceReconnect = true;
				}
				_lastSent = null;
				_forceFull = true;
				if (ex3 == null && NeedsFreshLinkAfterStorage())
				{
					_forceReconnect = true;
					Log.Write("Depolama komutundan sonra kare akisi icin baglanti tazeleniyor");
				}
				try
				{
					done(ex);
				}
				catch (Exception __e1)
				{
					Log.Debug("DisplayService:418", __e1);
				}
			});
		}

		public void Notice(string title, string sub, string imagePath = null, string tag = null)
		{
			_noticeSub = sub;
			_noticeImage = imagePath;
			_noticeTag = tag;
			_noticeTitle = title;
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private static string F(string s, params object[] a)
		{
			return Lang.F(s, a);
		}

		private void SendStatusScreen(RevCDevice dev, StatusKind kind, string tag, string title, string sub, double progress, string progressLabel, string note, Image thumb, bool force = false)
		{
			if (!force && (DateTime.UtcNow - _lastStatusFrame).TotalMilliseconds < 900.0 && Math.Abs(progress - _lastStatusProg) < 0.05)
			{
				return;
			}
			_lastStatusFrame = DateTime.UtcNow;
			_lastStatusProg = progress;
			Orientation orientation = _orientation();
			bool portrait = orientation == Orientation.Dikey || orientation == Orientation.DikeyTers;
			try
			{
				using (Bitmap logical = StatusScreen.Render(portrait, kind, tag, title, sub, progress, progressLabel, note, thumb))
				{
					dev.SendFull(ToPhysical(logical, orientation));
				}
			}
			catch (Exception ex)
			{
				Log.Write("Durum ekrani gonderilemedi: " + ex.Message);
			}
			_lastSent = null;
		}

		public void Redraw()
		{
			_forceFull = true;
			_overlayRedraw = true;
		}

		public void Reconnect()
		{
			_goodbye = false;
			_forceReconnect = true;
			// Kim istedi: gunlukte nedensiz "Baglaniyor" satirlari kalmasin
			string caller = "?";
			try
			{
				System.Reflection.MethodBase m = new StackTrace(1, false).GetFrame(0).GetMethod();
				caller = m.DeclaringType.Name + "." + m.Name;
			}
			catch
			{
			}
			Log.Write("Yeniden baglanma istendi (" + caller + ")");
		}

		public void StartScreenTest(int seconds)
		{
			if (Connected)
			{
				_testShown = -1;
				_testUntil = DateTime.UtcNow.AddSeconds(seconds);
				Log.Write("Ekran testi basladi (" + seconds + " sn)");
			}
		}

		private int CurBrightness()
		{
			try
			{
				return (BrightnessNow == null) ? _config().Brightness : BrightnessNow();
			}
			catch
			{
				return _config().Brightness;
			}
		}

		public void ShowGoodbye(int waitMs)
		{
			if (!Connected)
			{
				return;
			}
			ManualResetEvent done = new ManualResetEvent(initialState: false);
			_goodbye = true;
			_commands.Enqueue(delegate(RevCDevice d)
			{
				try
				{
					d.ScreenOn();
					_playingRemote = null;
					Orientation orientation = _orientation();
					using (Bitmap logical = StatusScreen.RenderLogo(orientation == Orientation.Dikey || orientation == Orientation.DikeyTers))
					{
						d.SendFull(ToPhysical(logical, orientation));
					}
					Log.Write("Ekrana Panelix logosu gonderildi");
				}
				catch (Exception ex)
				{
					Log.Write("Logo gonderilemedi: " + ex.Message);
				}
				finally
				{
					done.Set();
				}
			});
			done.WaitOne(waitMs);
		}

		private void SetStatus(string s, bool connected)
		{
			bool flag = s != Status || connected != Connected;
			Status = s;
			Connected = connected;
			if (!flag)
			{
				return;
			}
			Log.Write("Ekran: " + s);
			NoteState();
			Action statusChanged = this.StatusChanged;
			if (statusChanged == null)
			{
				return;
			}
			try
			{
				statusChanged();
			}
			catch (Exception __e2)
			{
				Log.Debug("DisplayService:573", __e2);
			}
		}

		private string _recWhy;

		private DateTime _recFirstErr = DateTime.MinValue;

		private DateTime _recUsbDone = DateTime.MinValue;

		private double _recDetect;

		private double _recUsb;

		private long _rcSeen = -1L;

		private double _rcChangedAt;

		private DateTime _stallRedrawAt = DateTime.MinValue;

		/// <summary>
		/// R47: kareyi belirleyen her seyin ozeti (sensor turu, tema, saat). Onceki kareyle ayniysa tema hic cizilmez.
		/// null donerse her turda cizilir (video, animasyon, pencere acik).
		/// </summary>
		public Func<object> FrameKey;

		private object _lastFrameKey;

		[DllImport("winmm.dll")]
		private static extern uint timeBeginPeriod(uint ms);

		[DllImport("winmm.dll")]
		private static extern uint timeEndPeriod(uint ms);

		public void Dispose()
		{
			_stop = true;
			if (_thread != null)
			{
				_thread.Join(3000);
			}
			FineTimer(on: false);
		}
	}
}
