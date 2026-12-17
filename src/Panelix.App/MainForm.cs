using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Panelix.Display;
using Panelix.Sensors;
using Panelix.Theming;
using Microsoft.Win32;

namespace Panelix.App
{
	public sealed partial class MainForm : Form
	{
		private sealed class ThemeChoice
		{
			public string File;

			public string Title;

			public override string ToString()
			{
				return Title;
			}
		}

		private AppConfig _draft;

		private bool? _pendAuto;

		private bool? _pendAssoc;

		private Card _saveBar;

		private static readonly string[][] EqStyles = new string[11][]
		{
			new string[2] { "led", "Klasik LED (vurgu rengi)" },
			new string[2] { "cover", "Kapağın rengi" },
			new string[2] { "glass", "Buzlu cam" },
			new string[2] { "neon", "Neon parıltı" },
			new string[2] { "lines", "İnce çizgiler" },
			new string[2] { "mirror", "Ayna yansıması" },
			new string[2] { "center", "Ortadan simetrik" },
			new string[2] { "wave", "Dalga" },
			new string[2] { "dots", "Nokta matris" },
			new string[2] { "rainbow", "Gökkuşağı" },
			new string[2] { "vu", "Retro VU (yeşil-sarı-kırmızı)" }
		};

		private int _settingsTab;

		private Action _ownNoteHandler;

		private Segmented _settingsTabs;

		private Panel[] _settingsPanels;

		private string _cityQuery;

		private DateTime _cityAt;

		private Label _linkResult;

		private Label _musicTitle;

		private Label _musicArtist;

		private Card _musicCard;

		private System.Windows.Forms.Timer _feedbackTimer;

		private bool _screenWarn;

		private Label[] _devInfoVals;

		private Label _devInfoId;

		private SensorWindow _sensorWin;

		private KButton _themeSortBtn;

		private ToolTip _sortTip;

		private readonly Renderer _liveRenderer = new Renderer();

		private string _pendingThemeSig;

		private readonly Renderer _overlayPrevRenderer = new Renderer();

		private string _ovThemeName;

		private Theme _ovTheme;

		private DateTime _ovPrevAt;

		private string _pendingOverlay;

		private KButton _ovApply;

		private KButton _ovCancel;

		private static readonly Dictionary<string, Bitmap> _videoThumbs = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

		private static readonly HashSet<string> _videoThumbPending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		private static readonly Dictionary<string, List<Bitmap>> _videoLoops = new Dictionary<string, List<Bitmap>>(StringComparer.OrdinalIgnoreCase);

		private static readonly Queue<string> _loopQueue = new Queue<string>();

		private static bool _loopWorker;

		private readonly System.Windows.Forms.Timer _loopTimer = new System.Windows.Forms.Timer
		{
			Interval = 150
		};

		private int _loopTick;

		private Segmented _videoTabs;

		private int _videoTab;

		private List<DeviceVideoFile> _deviceVideos;

		private bool _deviceLoading;

		private string _deviceError;

		private string _lastPlayingRemote;

		private static readonly string[] VideoExts = new string[7] { ".mp4", ".m4v", ".mov", ".wmv", ".avi", ".mkv", ".gif" };

		private readonly HashSet<string> _removingVideos = new HashSet<string>();

		private DateTime _removedAt = DateTime.MinValue;

		private const string PendingKey = "\u0001hazirlaniyor";

		private readonly Dictionary<string, KeyValuePair<DateTime, DeviceVideoFile>> _justUploaded = new Dictionary<string, KeyValuePair<DateTime, DeviceVideoFile>>();

		private DateTime _pendingFailUntil;

		private string _pendingSig;

		private AppConfig _beforeChange;

		public const string Version = "1.0.0";

		public const string AppName = "Panelix";

		public const int W = 1360;

		public const int H = 860;

		public const int NavW = 216;

		public const int PageW = 1144;

		private const int LW = 752;

		private const int RX = 800;

		private const int GridCardW = 236;

		private readonly AppController _app;

		private readonly bool _admin;

		private readonly Renderer _previewRenderer = new Renderer();

		private readonly NotifyIcon _tray = new NotifyIcon();

		private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer
		{
			Interval = 1000
		};

		private readonly System.Windows.Forms.Timer _previewTimer = new System.Windows.Forms.Timer
		{
			Interval = 100
		};

		private bool _startHidden;

		private bool _exiting;

		private bool _pawnAsked;

		private bool _otherAsked;

		private bool _themesDirty = true;

		private Panel _navPanel;

		private readonly List<NavButton> _navButtons = new List<NavButton>();

		private readonly List<int> _navPages = new List<int>();

		private readonly List<Panel> _pages = new List<Panel>();

		private int _page;

		private Label _connTitle;

		private Label _connSub;

		private Panel _connDot;

		private Bezel _preview;

		private Label _screenSub;

		private Label _modeName;

		private Label _modeDesc;

		private Label _brightVal;

		private Segmented _modeSeg;

		private PictureBox _modeThumb;

		private Slider _bright;

		private Card _warnCard;

		private Card _modeCard;

		private Card _brightCard;

		private Card _liveCard;

		private Label _warnText;

		private KButton _warnAction;

		private KButton _pauseBtn;

		private KButton _cancelScreenBtn;

		private Action _warnHandler;

		private Chip _chipMode;

		private Chip _chipOrient;

		private Chip _chipRate;

		private Label[] _liveNames;

		private Label[] _liveVals;

		private Panel _screenLinks;

		private CardGrid _themeGrid;

		private TextBox _themeSearch;

		private Segmented _themeFilter;

		private Label _themesSub;

		private Label _selName;

		private Label _selDesc;

		private PictureBox _selPreview;

		private KButton _useBtn;

		private KButton _editBtn;

		private KButton _delBtn;

		private readonly Dictionary<string, Bitmap> _thumbCache = new Dictionary<string, Bitmap>();

		private readonly Dictionary<string, Theme> _themeCache = new Dictionary<string, Theme>();

		private Card _xferCard;

		private PictureBox _xferThumb;

		private Label _xferTitle;

		private Label _xferDetail;

		private Label _xferPct;

		private ProgressLine _xferBar;

		private KButton _xferCancel;

		private CardGrid _videoGrid;

		private Label _videoHint;

		private KButton _videoRemove;

		private KButton _videoPlay;

		private Card _videoLeft;

		private Card _videoRight;

		private KSelect _overlayCombo;

		private KSelect _themeSelTest;

		private PictureBox _overlayThumb;

		private Label _videoNow;

		private KButton _backToTheme;

		private bool _videoUiBusy;

		private DateTime _cancelShownUntil = DateTime.MinValue;

		private Panel _settingsScroll;

		private SensorTreeView _tree;

		private KField _filter;

		private static Icon _icon;

		private Action _balloonAction;

		private DateTime _lastTrayShow = DateTime.MinValue;

		private bool _trayHintShown;

		private readonly List<string> _importing = new List<string>();

		private string _lastModeKey;

		private int _previewCostMs;

		private DateTime _pawnCheckAt = DateTime.MinValue;

		private bool _pawnCached;

		private string ThemeSortCode
		{
			get
			{
				string themeSort = _app.Config.ThemeSort;
				return (!(themeSort == "za") && !(themeSort == "new")) ? "az" : themeSort;
			}
		}

		public static Icon AppIcon
		{
			get
			{
				if (_icon == null)
				{
					_icon = LoadIcon(Size.Empty);
					if (_icon == null)
					{
						try
						{
							_icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
						}
						catch
						{
						}
					}
					if (_icon == null)
					{
						_icon = MakeIcon();
					}
				}
				return _icon;
			}
		}

		public MainForm(AppController app, bool admin)
		{
			MainForm mainForm = this;
			_app = app;
			_admin = admin;
			Text = "Panelix";
			base.FormBorderStyle = FormBorderStyle.FixedSingle;
			base.MaximizeBox = false;
			base.AutoScaleMode = AutoScaleMode.None;
			base.ClientSize = new Size(1360, 860);
			base.StartPosition = FormStartPosition.CenterScreen;
			base.Icon = AppIcon;
			AllowDrop = true;
			base.KeyPreview = true;
			Lang.Set(Environment.GetEnvironmentVariable("EKRANPANELI_DIL") ?? app.Config.UiLanguage);
			UiStyle.AccentChoice = app.Config.UiAccent ?? "#FFD600";
			UiStyle.Set(Environment.GetEnvironmentVariable("EKRANPANELI_GORUNUM") ?? app.Config.UiTheme);
			Font = UiStyle.F(15f);
			try
			{
				string text = AppPaths.PreviewIn(ThemeStore.AssetDir("NZXT_dynamic"));
				if (text != null)
				{
					ThemeSwatch.Shot = LoadImage(text, 200, 120);
				}
			}
			catch
			{
			}
			BuildUi();
			_tray.Icon = LoadIcon(SystemInformation.SmallIconSize) ?? base.Icon;
			_tray.Text = "Panelix";
			_tray.Visible = true;
			BuildTrayMenu();
			_tray.MouseClick += delegate(object s, MouseEventArgs e)
			{
				if (e.Button == MouseButtons.Left)
				{
					if (mainForm.Visible && mainForm.WindowState != FormWindowState.Minimized && Form.ActiveForm == mainForm && (DateTime.Now - mainForm._lastTrayShow).TotalMilliseconds > 600.0)
					{
						if (mainForm._app.Config.CloseToTray || mainForm._app.Config.MinimizeToTray)
						{
							mainForm.Hide();
						}
						else
						{
							mainForm.WindowState = FormWindowState.Minimized;
						}
					}
					else
					{
						mainForm.ShowWindow();
						mainForm._lastTrayShow = DateTime.Now;
					}
				}
			};
			_tray.MouseDoubleClick += delegate(object s, MouseEventArgs e)
			{
				if (e.Button == MouseButtons.Left)
				{
					mainForm.ShowWindow();
					mainForm._lastTrayShow = DateTime.Now;
				}
			};
			_tray.BalloonTipClicked += delegate
			{
				if (mainForm._balloonAction != null)
				{
					Action balloonAction = mainForm._balloonAction;
					mainForm._balloonAction = null;
					balloonAction();
				}
			};
			_timer.Tick += delegate
			{
				mainForm.UiTick();
			};
			_timer.Start();
			_previewTimer.Tick += delegate
			{
				mainForm.PreviewTick();
			};
			_loopTimer.Tick += delegate
			{
				mainForm.AnimateVideoThumbs();
			};
			_app.Display.SpaceChooser = AskSpace;
			_app.Display.CandidateSources = CandidateVideoSources;
			_app.Display.StorageChanged += delegate
			{
				try
				{
					if (mainForm.IsHandleCreated && !mainForm.IsDisposed)
					{
						mainForm.BeginInvoke((Action)delegate
						{
							mainForm.ApplyStorage(mainForm._app.Display.LastStorage);
						});
					}
				}
				catch
				{
				}
			};
			_previewTimer.Start();
			SystemEvents.PowerModeChanged += OnPower;
			SystemEvents.SessionEnding += OnSessionEnding;
			SystemEvents.UserPreferenceChanged += OnUserPref;
			UiStyle.Changed += Restyle;
			_app.ThemeChanged += delegate
			{
				mainForm._themesDirty = true;
			};
			if (int.TryParse(Environment.GetEnvironmentVariable("EKRANPANELI_SAYFA"), out var result))
			{
				SelectPage(result);
			}
			if (Environment.GetEnvironmentVariable("EKRANPANELI_YERTEST") != null)
			{
				base.Shown += delegate
				{
					ThreadPool.QueueUserWorkItem(delegate
					{
						SpaceRequest spaceRequest = new SpaceRequest
						{
							NewName = "yeni-video.mp4",
							NewBytes = 3145728L,
							FreeKb = 1200L,
							MinFreeKb = 300L
						};
						List<string> list = (mainForm._app.Config.FavoriteVideos ?? new List<string>()).Concat(mainForm._app.Config.RecentVideos ?? new List<string>()).Distinct().ToList();
						for (int i = 0; i < 5; i++)
						{
							spaceRequest.Files.Add(new DeviceVideoFile
							{
								Remote = "/root/video/ep_" + i + ".mp4",
								Name = "ep_" + i + ".mp4",
								Bytes = 6L + (long)(i * 3) << 20,
								Source = ((i >= list.Count) ? null : list[i]),
								Uploaded = DateTime.UtcNow.AddDays(-i).Ticks,
								Favorite = (i == 1)
							});
						}
						mainForm.AskSpace(spaceRequest);
					});
				};
			}
			string dlg = Environment.GetEnvironmentVariable("EKRANPANELI_PENCERE");
			if (dlg != null)
			{
				base.Shown += delegate
				{
					mainForm.BeginInvoke((Action)delegate
					{
						if (dlg == "sor")
						{
							Dialogs.Ask(mainForm, T("Ekrandan sil"), F("\"{0}\" ekrandan silinsin mi?", "Abstract.mp4") + "\n\n" + T("Bilgisayardaki asıl video dosyasına dokunulmaz; gerekirse yeniden yüklenir."), new string[2]
							{
								T("Sil"),
								T("Vazgeç")
							}, T("Bir daha sorma"), out var _, 1);
						}
						else
						{
							if (dlg == "sd")
							{
								using (SdFormatDialog sdFormatDialog = new SdFormatDialog())
								{
									sdFormatDialog.ShowDialog(mainForm);
									return;
								}
							}
							if (dlg == "ilerleme")
							{
								ProgressPopup.Run(mainForm, T("Ekrandan siliniyor"), () => ProgressPopup.State.Busy(F("Siliniyor: {0}", "Abstract.mp4"), 0.4), 600, delegate
								{
								});
							}
							else
							{
								if (dlg == "pawnio")
								{
									using (PawnIoDialog pawnIoDialog = new PawnIoDialog(mainForm._app))
									{
										pawnIoDialog.ShowDialog(mainForm);
										return;
									}
								}
								if (dlg == "menu")
								{
									Point screenLocation = mainForm.PointToScreen(new Point(300, 200));
									mainForm._tray.ContextMenuStrip.Show(screenLocation);
								}
								else if (dlg == "tema")
								{
									mainForm.SelectPage(4);
									mainForm._themeSelTest.Open();
								}
								else if (dlg == "temafav")
								{
									mainForm.SelectPage(1);
								}
								else if (dlg == "liste")
								{
									mainForm.SelectPage(2);
									mainForm._overlayCombo.Open();
								}
								else if (dlg == "sensorpencere")
								{
									mainForm.OpenSensorWindow();
								}
								else if (dlg == "sensorayar")
								{
									mainForm.OpenSensorSettings();
								}
								else if (dlg.StartsWith("kaydir"))
								{
									mainForm.SelectPage(4);
									mainForm._settingsScroll.AutoScrollPosition = new Point(0, int.Parse(dlg.Substring(6)));
								}
								else
								{
									if (dlg == "sensorsec")
									{
										using (SensorPicker sensorPicker = new SensorPicker(mainForm._app.Sensors.Current, "gpu.temp", optional: true))
										{
											sensorPicker.ShowDialog(mainForm);
											return;
										}
									}
									if (dlg == "duzenleyici" || dlg == "duzenleyici2")
									{
										ThemeEditorForm ed = new ThemeEditorForm(mainForm._app, mainForm._app.Config.Theme);
										ed.Show(mainForm);
										if (dlg == "duzenleyici2")
										{
											System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer
											{
												Interval = 2500
											};
											tm.Tick += delegate
											{
												tm.Stop();
												Widget widget = ed.Theme.Widgets.FirstOrDefault((Widget x) => x.Type == "ring") ?? ed.Theme.Widgets.FirstOrDefault((Widget x) => x.Type == "spectrum");
												if (widget != null)
												{
													ed.SelectWidget(widget);
												}
											};
											tm.Start();
										}
									}
									else if (dlg == "iskelet")
									{
										mainForm.SelectPage(2);
										mainForm._videoGrid.Items.Clear();
										mainForm._videoGrid.EmptyText = string.Empty;
										mainForm._videoGrid.Skeleton = 3;
									}
									else if (dlg == "halka")
									{
										mainForm.SelectPage(2);
										Bitmap image = mainForm.ThemeThumb(mainForm._app.Config.Theme);
										mainForm._videoGrid.Items.Add(new CardGrid.Item
										{
											Key = "a",
											Title = "Oni-Mask.mp4",
											Image = image,
											Progress = 0.42,
											Phase = F("Yükleniyor {0}%", 42),
											Cancelable = true
										});
										mainForm._videoGrid.Items.Add(new CardGrid.Item
										{
											Key = "b",
											Title = "Abstract.mp4",
											Image = image,
											Progress = -1.0,
											Phase = T("Siliniyor…")
										});
										mainForm._videoGrid.Items.Add(new CardGrid.Item
										{
											Key = "c",
											Title = "Nissan350Z.mp4",
											Image = image,
											Progress = 0.0,
											Phase = T("Yüklenemedi"),
											Failed = true
										});
										mainForm._videoGrid.Items.Add(new CardGrid.Item
										{
											Key = "d",
											Title = "Gundam.mp4",
											Image = image,
											Deletable = true,
											Sub = "1,9 MB, İç bellek",
											Badge = T("Ekranda"),
											Star = true
										});
										mainForm._videoGrid.Reflow();
										mainForm._videoGrid.SetProgress("b", -1.0, T("Siliniyor…"));
									}
								}
							}
						}
					});
				};
			}
			RefreshUi();
		}

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private static string F(string s, params object[] a)
		{
			return Lang.F(s, a);
		}

		private static Icon LoadIcon(Size size)
		{
			try
			{
				using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("Panelix.icon.ico"))
				{
					if (stream == null)
					{
						return null;
					}
					return (!size.IsEmpty) ? new Icon(stream, size) : new Icon(stream);
				}
			}
			catch
			{
				return null;
			}
		}

		private void BuildTrayMenu()
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Items.Add(T("Göster"), null, delegate
			{
				ShowWindow();
			});
			contextMenuStrip.Items.Add(T("Sensörler"), null, delegate
			{
				OpenSensorWindow();
			});
			contextMenuStrip.Items.Add(T("Ayarlar"), null, delegate
			{
				ShowWindow();
				SelectPage(4);
			});
			contextMenuStrip.Items.Add(T("Tema oluşturucu"), null, delegate
			{
				OpenEditor(null, fromTray: true);
			});
			contextMenuStrip.Items.Add(T("Ekranı kapat / aç"), null, delegate
			{
				TogglePause();
			});
			contextMenuStrip.Items.Add(T("Yeniden bağlan"), null, delegate
			{
				_app.Display.Reconnect();
			});
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add(T("Çıkış"), null, delegate
			{
				ExitApp();
			}).Tag = "danger";
			contextMenuStrip.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			ContextMenuStrip contextMenuStrip2 = _tray.ContextMenuStrip;
			_tray.ContextMenuStrip = contextMenuStrip;
			UiStyle.Menu(contextMenuStrip);
			contextMenuStrip2?.Dispose();
		}

		private void BuildUi()
		{
			SuspendLayout();
			int page = _page;
			foreach (Control item in base.Controls.Cast<Control>().ToList())
			{
				base.Controls.Remove(item);
				item.Dispose();
			}
			_navButtons.Clear();
			_pages.Clear();
			RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			Font = UiStyle.F(15f);
			_navPanel = Ui.Put(this, new Panel
			{
				Tag = "nav"
			}, 0, 0, 216, 860);
			BuildNav();
			_pages.Add(BuildScreenPage());
			_pages.Add(BuildThemesPage());
			_pages.Add(BuildVideoPage());
			_pages.Add(new StoragePage(_app));
			_pages.Add(BuildSettingsPage());
			_pages.Add(BuildDataPage());
			foreach (Panel page2 in _pages)
			{
				Ui.Put(this, page2, 216, 0, 1144, 860);
				page2.Visible = false;
			}
			_themesDirty = true;
			SelectPage(page);
			ResumeLayout();
			Restyle();
		}

		private void Balloon(string title, string text, Action onClick)
		{
			_balloonAction = onClick;
			_tray.ShowBalloonTip(5000, title, text, ToolTipIcon.Info);
		}

		private void Restyle()
		{
			UiStyle.Apply(this);
			if (_tray.ContextMenuStrip != null)
			{
				UiStyle.Menu(_tray.ContextMenuStrip);
			}
			if (_connDot != null)
			{
				_connDot.Invalidate();
			}
			Invalidate(invalidateChildren: true);
		}

		private void OnUserPref(object s, UserPreferenceChangedEventArgs e)
		{
			if (_app.Config.UiTheme == "sistem" && (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.VisualStyle))
			{
				BeginInvoke((Action)delegate
				{
					UiStyle.Set("sistem");
				});
			}
		}

		public void StartHidden()
		{
			_startHidden = true;
		}

		protected override void SetVisibleCore(bool value)
		{
			if (_startHidden && !base.IsHandleCreated)
			{
				CreateHandle();
				value = false;
				StartupChecks();
			}
			base.SetVisibleCore(value);
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			UiStyle.TitleBar(this);
			StartupChecks();
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			UiStyle.TitleBar(this);
		}

		public void ShowWindow()
		{
			_startHidden = false;
			Show();
			base.ShowInTaskbar = true;
			if (base.WindowState == FormWindowState.Minimized)
			{
				base.WindowState = FormWindowState.Normal;
			}
			Activate();
			BringToFront();
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			if (_themeGrid != null && _themeGrid.Focused)
			{
				switch (keyData)
				{
				case Keys.Delete:
					DeleteSelectedTheme();
					return true;
				case Keys.Enter:
					UseSelectedTheme();
					return true;
				}
			}
			if (_videoGrid != null && _videoGrid.Focused)
			{
				switch (keyData)
				{
				case Keys.Delete:
					RemoveSelectedVideos();
					return true;
				case Keys.Enter:
					PlaySelectedVideo();
					return true;
				}
			}
			return base.ProcessCmdKey(ref msg, keyData);
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			if (base.WindowState == FormWindowState.Minimized && _app.Config.MinimizeToTray && base.Visible)
			{
				Hide();
				if (!_trayHintShown)
				{
					_trayHintShown = true;
					Balloon("Panelix", T("Saatin yanında çalışmaya devam ediyor. Açmak için simgeye tıklayın."), ShowWindow);
				}
			}
		}

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			if (!_exiting && e.CloseReason == CloseReason.UserClosing && _app.Config.CloseToTray)
			{
				e.Cancel = true;
				Hide();
				if (!_trayHintShown)
				{
					_trayHintShown = true;
					Balloon("Panelix", T("Arka planda çalışmaya devam ediyor. Çıkmak için saatin yanındaki simgeye sağ tıklayın."), ShowWindow);
				}
			}
			else if (!_exiting)
			{
				ExitApp();
			}
			else
			{
				base.OnFormClosing(e);
			}
		}

		private void RestartApp()
		{
			try
			{
				Log.Write("Program yeniden baslatiliyor");
				ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, "--yeniden");
				processStartInfo.UseShellExecute = false;
				Process.Start(processStartInfo);
			}
			catch (Exception ex)
			{
				Log.Write("Yeniden baslatilamadi: " + ex.Message);
				return;
			}
			ExitApp();
		}

		private void ExitApp()
		{
			_exiting = true;
			try
			{
				_app.Display.ShowGoodbye(3000);
			}
			catch
			{
			}
			_timer.Stop();
			SystemEvents.PowerModeChanged -= OnPower;
			SystemEvents.SessionEnding -= OnSessionEnding;
			SystemEvents.UserPreferenceChanged -= OnUserPref;
			UiStyle.Changed -= Restyle;
			_tray.Visible = false;
			foreach (Form item in Application.OpenForms.Cast<Form>().ToList())
			{
				if (item != this)
				{
					try
					{
						item.Close();
					}
					catch
					{
					}
				}
			}
			Close();
		}

		private void OnSessionEnding(object sender, SessionEndingEventArgs e)
		{
			Log.Write("Windows kapaniyor, ekrana logo gonderiliyor");
			try
			{
				_app.Display.ShowGoodbye(2500);
			}
			catch
			{
			}
		}

		private void OnPower(object sender, PowerModeChangedEventArgs e)
		{
			if (e.Mode == PowerModes.Suspend)
			{
				Log.Write("Bilgisayar uykuya geciyor, ekrana logo gonderiliyor");
				try
				{
					_app.Display.ShowGoodbye(2500);
				}
				catch
				{
				}
			}
			if (e.Mode == PowerModes.Resume)
			{
				Log.Write("Bilgisayar uykudan uyandi, ekran yeniden baglaniyor");
				_app.Display.Reconnect();
			}
		}

		private void StartupChecks()
		{
			if (_otherAsked)
			{
				return;
			}
			_otherAsked = true;
			if (!DisplayService.OtherAppRunning())
			{
				return;
			}
			if (_app.Config.AutoCloseOtherApp)
			{
				CloseOtherApp(showErrors: false);
			}
			else if (!base.Visible)
			{
				Balloon(T("Ekran başka uygulamada"), T("Ekranı üretici uygulaması kullanıyor. Kapatmak için tıklayın."), delegate
				{
					ShowWindow();
					AskCloseOtherApp();
				});
			}
			else
			{
				BeginInvoke(new Action(AskCloseOtherApp));
			}
		}

		private void AskCloseOtherApp()
		{
			if (!DisplayService.OtherAppRunning() || Dialogs.Ask(this, T("Ekran başka uygulamada"), T("Ekranın üretici uygulaması çalışıyor ve ekranın bağlantısını tutuyor. İkisi aynı anda çalışamaz.\n\nO uygulama kapatılsın mı?"), new string[2]
			{
				T("Kapat"),
				T("Şimdi değil")
			}, T("Bir daha sorma, her açılışta otomatik kapat"), out var isChecked) != 0)
			{
				return;
			}
			if (isChecked)
			{
				Change(delegate(AppConfig n)
				{
					n.AutoCloseOtherApp = true;
				});
			}
			CloseOtherApp(showErrors: true);
		}

		private void CloseOtherApp(bool showErrors)
		{
			bool flag = DisplayService.CloseOtherApp();
			_app.Display.Reconnect();
			if (!flag && showErrors)
			{
				Dialogs.Info(this, "Panelix", T("Üretici uygulaması kapatılamadı. Lütfen onun simgesinden elle çıkın."));
			}
		}

		private void Change(Action<AppConfig> edit)
		{
			AppConfig appConfig = _app.Config.Clone();
			edit(appConfig);
			_app.ApplyConfig(appConfig);
		}

		protected override void OnDragEnter(DragEventArgs e)
		{
			base.OnDragEnter(e);
			if (e.Data.GetData(DataFormats.FileDrop) is string[] source && source.Any((string f) => IsThemeFile(f) || VideoPlayer.IsSupported(f)))
			{
				e.Effect = DragDropEffects.Copy;
			}
		}

		protected override void OnDragDrop(DragEventArgs e)
		{
			base.OnDragDrop(e);
			if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
			{
				OpenFiles(files);
			}
		}

		private void BuildNav()
		{
			Panel navPanel = _navPanel;
			Panel logo = new Panel
			{
				Tag = "nav"
			};
			logo.Paint += delegate(object s, PaintEventArgs e)
			{
				Graphics graphics = e.Graphics;
				Ui.Smooth(graphics);
				Ui.Text(graphics, "Panelix", UiStyle.D(26f), UiStyle.NavFore, new Rectangle(12, 4, logo.Width - 24, 40));
			};
			Ui.Put(navPanel, logo, 12, 16, 192, 48);
			string[][] array = new string[6][]
			{
				new string[3]
				{
					"screen",
					T("Ekran"),
					"0"
				},
				new string[3]
				{
					"themes",
					T("Temalar"),
					"1"
				},
				new string[3]
				{
					"video",
					T("Video"),
					"2"
				},
				new string[3]
				{
					"sensors",
					T("Sensörler"),
					"5"
				},
				new string[3]
				{
					"storage",
					T("Depolama"),
					"3"
				},
				new string[3]
				{
					"settings",
					T("Ayarlar"),
					"4"
				}
			};
			_navPages.Clear();
			for (int i = 0; i < array.Length; i++)
			{
				int idx = int.Parse(array[i][2]);
				NavButton navButton = Ui.Put(navPanel, new NavButton(array[i][0], array[i][1]), 12, 80 + i * 48, 192, 44);
				navButton.Click += delegate
				{
					SelectPage(idx);
				};
				_navButtons.Add(navButton);
				_navPages.Add(idx);
			}
			Card parent = Ui.Put(navPanel, new Card
			{
				Kind = "navcard"
			}, 12, 756, 192, 88);
			_connDot = Ui.Put(parent, new Panel
			{
				Tag = "keep"
			}, 14, 18, 10, 10);
			_connDot.Paint += delegate(object s, PaintEventArgs e)
			{
				e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
				e.Graphics.Clear(UiStyle.NavCard);
				using (SolidBrush brush = new SolidBrush((!_app.Display.Connected) ? UiStyle.Bad : UiStyle.Ok))
				{
					e.Graphics.FillEllipse(brush, 0, 0, 9, 9);
				}
			};
			_connTitle = Ui.Put(parent, Ui.Lbl(string.Empty, UiStyle.F(14f, 2), "navfore"), 30, 10, 152, 24);
			_connSub = Ui.Put(parent, Ui.Lbl(string.Empty, UiStyle.F(13f), "navsub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 14, 36, 168, 44);
		}

		private void SelectPage(int i)
		{
			if (i < 0 || i >= _pages.Count)
			{
				i = 0;
			}
			if (_page == 4 && i != 4 && _saveBar != null && !ConfirmLeaveSettings())
			{
				for (int j = 0; j < _navButtons.Count; j++)
				{
					_navButtons[j].Selected = _navPages[j] == 4;
				}
				return;
			}
			if (_page == 2 && i != 2 && _pendingOverlay != null)
			{
				_pendingOverlay = null;
				SyncVideoUi();
				UpdateOverlayButtons();
			}
			_page = i;
			_loopTimer.Enabled = i == 2;
			for (int k = 0; k < _pages.Count; k++)
			{
				_pages[k].Visible = k == i;
			}
			for (int l = 0; l < _navButtons.Count; l++)
			{
				_navButtons[l].Selected = _navPages[l] == i;
			}
			if (i == 1 && _themesDirty)
			{
				FillThemes();
			}
			if (i == 2)
			{
				SyncVideoUi();
				if (_videoTab == 0)
				{
					RefreshDeviceVideos(force: false);
				}
				FillVideos();
			}
			RefreshUi();
		}

		private Label Header(Panel page, string title, string sub, params KButton[] buttons)
		{
			int num = 1112;
			foreach (KButton kButton in buttons)
			{
				int num2 = Math.Max(110, kButton.PreferredWidth);
				num -= num2;
				Ui.Put(page, kButton, num, 34, num2, 40);
				num -= 8;
			}
			int w = Math.Max(200, num - 32 - 16);
			Ui.Put(page, Ui.Lbl(title, UiStyle.D(30f)), 32, 24, w, 40);
			return Ui.Put(page, Ui.Lbl(sub, UiStyle.F(15f), "sub"), 32, 64, w, 24);
		}

		private static KButton Btn(string text, Action click, string style = "secondary")
		{
			KButton kButton = new KButton(text, style);
			kButton.Click += delegate
			{
				click();
			};
			return kButton;
		}

		private Label SectionTitle(Control parent, string text, int x, int y, int w)
		{
			return Ui.Put(parent, Ui.Lbl(text, UiStyle.F(17f, 2)), x, y, w, 26);
		}

		private bool _wasVisible = true;

		[DllImport("psapi.dll")]
		private static extern bool EmptyWorkingSet(IntPtr hProcess);

		private static string Truncate(string s, int n)
		{
			return (s.Length > n) ? s.Substring(0, n) : s;
		}

		private static void OpenPath(string url)
		{
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo(url);
				processStartInfo.UseShellExecute = true;
				Process.Start(processStartInfo);
			}
			catch
			{
			}
		}

		public static Icon MakeIcon()
		{
			using (Bitmap bitmap = new Bitmap(32, 32))
			{
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.SmoothingMode = SmoothingMode.AntiAlias;
					using (SolidBrush brush = new SolidBrush(Color.FromArgb(26, 34, 48)))
					{
						graphics.FillRectangle(brush, 1, 4, 30, 24);
					}
					using (Pen pen = new Pen(Color.FromArgb(245, 184, 65), 2f))
					{
						graphics.DrawRectangle(pen, 2, 6, 27, 19);
					}
					using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(245, 184, 65)))
					{
						graphics.FillRectangle(brush2, 10, 14, 12, 4);
					}
				}
				return Icon.FromHandle(bitmap.GetHicon());
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_timer.Dispose();
				_previewTimer.Dispose();
				_tray.Dispose();
				_previewRenderer.Dispose();
			}
			base.Dispose(disposing);
		}
	}
}
