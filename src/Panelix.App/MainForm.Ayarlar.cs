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
	// MainForm: Ayarlar sayfasi, varsayilana sifirlama, lisanslar, PawnIO (R57: 5 700 satirlik tek dosya sayfalara bolundu; davranis ayni)
	public partial class MainForm
	{
		private void Edit(Action<AppConfig> edit)
		{
			if (_draft == null)
			{
				_draft = _app.Config.Clone();
			}
			edit(_draft);
			UpdateSaveBar();
		}

		private static string Ser(AppConfig c)
		{
			return new JavaScriptSerializer().Serialize(c);
		}

		private bool SettingsDirty()
		{
			if (_draft != null && Ser(_draft) != Ser(_app.Config))
			{
				return true;
			}
			bool flag = false;
			try
			{
				flag = AppController.AutoStartEnabled();
			}
			catch
			{
			}
			bool flag2 = false;
			try
			{
				flag2 = AppController.FileAssociationEnabled();
			}
			catch
			{
			}
			return (_pendAuto.HasValue && _pendAuto.Value != flag) || (_pendAssoc.HasValue && _pendAssoc.Value != flag2);
		}

		private void UpdateSaveBar()
		{
			if (_saveBar == null)
			{
				return;
			}
			bool flag = SettingsDirty();
			if (_saveBar.Visible != flag)
			{
				_saveBar.Visible = flag;
				if (flag)
				{
					_saveBar.BringToFront();
				}
			}
		}

		private void SaveSettings()
		{
			AppConfig config = _app.Config;
			if (_pendAuto.HasValue)
			{
				bool flag = false;
				try
				{
					flag = AppController.AutoStartEnabled();
				}
				catch
				{
				}
				if (_pendAuto.Value != flag && !AppController.SetAutoStart(_pendAuto.Value))
				{
					Dialogs.Info(this, "Panelix", T("Başlangıç ayarı değiştirilemedi. Programı yönetici olarak çalıştırdığınızdan emin olun."));
				}
			}
			if (_pendAssoc.HasValue)
			{
				try
				{
					AppController.SetFileAssociation(_pendAssoc.Value);
				}
				catch (Exception ex)
				{
					Log.Write("Dosya iliskisi degistirilemedi: " + ex.Message);
				}
			}
			_pendAuto = (_pendAssoc = null);
			AppConfig draft = _draft;
			_draft = null;
			if (draft != null)
			{
				_app.ApplyConfig(draft);
				if (_bright != null && _bright.Value != draft.Brightness)
				{
					// Varsayilana sifirlama parlakligi da degistirebilir; Ekran sayfasindaki kaydirici guncel kalsin
					_bright.Value = draft.Brightness;
					_brightVal.Text = draft.Brightness + "%";
				}
				if (draft.ComPort != config.ComPort)
				{
					_app.Display.Reconnect();
				}
				if ((draft.VideoPriority != config.VideoPriority || draft.DeviceVideo != config.DeviceVideo) && (draft.DisplayMode == "video" || _app.DeviceVideoWanted))
				{
					_app.Display.RestartDeviceVideo();
				}
				UiStyle.AccentChoice = draft.UiAccent ?? "#FFD600";
				UiStyle.Set(draft.UiTheme);
				string text = ((!string.IsNullOrEmpty(config.UiLanguage)) ? config.UiLanguage : Lang.Detect());
				string text2 = ((!string.IsNullOrEmpty(draft.UiLanguage)) ? draft.UiLanguage : Lang.Detect());
				if (text2 != text || text2 != Lang.Code)
				{
					Lang.Set(text2);
					BuildTrayMenu();
					BeginInvoke((Action)delegate
					{
						BuildUi();
						SelectPage(4);
					});
					return;
				}
			}
			Log.Write("Ayarlar kaydedildi.");
			RebuildSettings();
		}

		private void CancelSettings()
		{
			_draft = null;
			_pendAuto = (_pendAssoc = null);
			UiStyle.AccentChoice = _app.Config.UiAccent ?? "#FFD600";
			UiStyle.Set(_app.Config.UiTheme);
			RebuildSettings();
		}

		private void ResetSettingsToDefaults()
		{
			AppConfig d = new AppConfig();
			Edit(delegate(AppConfig n)
			{
				n.UiLanguage = d.UiLanguage;
				n.UiTheme = d.UiTheme;
				n.UiAccent = d.UiAccent;
				n.CloseToTray = d.CloseToTray;
				n.MinimizeToTray = d.MinimizeToTray;
				n.StartMinimized = d.StartMinimized;
				n.ComPort = d.ComPort;
				n.Orientation = d.Orientation;
				n.AutoOrientation = d.AutoOrientation;
				n.RefreshMs = d.RefreshMs;
				n.AskPawnIo = d.AskPawnIo;
				n.Disk = d.Disk;
				n.PingHost = d.PingHost;
				n.WeatherEnabled = d.WeatherEnabled;
				n.Fahrenheit = d.Fahrenheit;
				n.WeatherCity = d.WeatherCity;
				n.WeatherLatitude = d.WeatherLatitude;
				n.WeatherLongitude = d.WeatherLongitude;
				n.AutoCloseOtherApp = d.AutoCloseOtherApp;
				n.VideoPriority = d.VideoPriority;
				n.VideoStorage = d.VideoStorage;
				n.DeviceKeepOnlyCurrent = d.DeviceKeepOnlyCurrent;
				n.VideoFps = d.VideoFps;
				n.DeviceVideo = d.DeviceVideo;
				// R52: eksik kalanlar (parlaklik dahil). Temalar, videolar, sik kullanilanlar ve ekrandaki secim korunur.
				n.Brightness = d.Brightness;
				n.NightDim = d.NightDim;
				n.NightFrom = d.NightFrom;
				n.NightTo = d.NightTo;
				n.NightBrightness = d.NightBrightness;
				n.BlackTransparent = d.BlackTransparent;
				n.EqStyle = d.EqStyle;
				n.MusicEnabled = d.MusicEnabled;
				n.MusicCovers = d.MusicCovers;
				n.NetworkAdapter = d.NetworkAdapter;
				n.ShareSensors = d.ShareSensors;
				n.NetworkEnabled = d.NetworkEnabled;
				n.PixelShift = d.PixelShift;
				n.EditorGrid = d.EditorGrid;
				n.EditorSnap = d.EditorSnap;
				n.VideoFastTransfer = d.VideoFastTransfer;
			});
			UiStyle.AccentChoice = _draft.UiAccent ?? "#FFD600";
			UiStyle.Set(_draft.UiTheme);
			RebuildSettings();
		}

		private void RebuildSettings()
		{
			if (_pages.Count >= 5)
			{
				Panel panel = _pages[4];
				int y = ((_settingsScroll != null) ? (-_settingsScroll.AutoScrollPosition.Y) : 0);
				SuspendLayout();
				Panel panel2 = BuildSettingsPage();
				_pages[4] = panel2;
				Ui.Put(this, panel2, 216, 0, 1144, 860);
				panel2.Visible = _page == 4;
				base.Controls.Remove(panel);
				panel.Dispose();
				ResumeLayout();
				UiStyle.Apply(panel2);
				Restyle();
				_settingsScroll.AutoScrollPosition = new Point(0, y);
			}
		}

		private bool ConfirmLeaveSettings()
		{
			if (!SettingsDirty())
			{
				_draft = null;
				_pendAuto = (_pendAssoc = null);
				return true;
			}
			bool isChecked;
			switch (Dialogs.Ask(this, T("Ayarlar"), T("Ayarlarda kaydedilmemiş değişiklikler var."), new string[3]
			{
				T("Kaydet"),
				T("Kaydetme"),
				T("Vazgeç")
			}, null, out isChecked))
			{
			case 0:
				SaveSettings();
				return true;
			case 1:
				CancelSettings();
				return true;
			default:
				return false;
			}
		}

		private static bool HasRealVideo(Theme t)
		{
			return t != null && !string.IsNullOrEmpty(t.BackgroundVideo) && !AppController.IsCarrierVideo(t.BackgroundVideo);
		}

		private void ShowSettingsTab(int i)
		{
			if (_settingsPanels != null)
			{
				i = Math.Max(0, Math.Min(_settingsPanels.Length - 1, i));
				_settingsTab = i;
				if (_settingsTabs != null && _settingsTabs.SelectedIndex != i)
				{
					_settingsTabs.SelectedIndex = i;
				}
				for (int j = 0; j < _settingsPanels.Length; j++)
				{
					_settingsPanels[j].Visible = j == i;
				}
				_settingsScroll = _settingsPanels[i];
				if (_saveBar != null)
				{
					_saveBar.BringToFront();
				}
			}
		}

		private Panel BuildSettingsPage()
		{
			Panel panel = new Panel();
			AppConfig c = _draft ?? _app.Config;
			Ui.Put(panel, Ui.Lbl(T("Ayarlar"), UiStyle.D(30f)), 32, 24, 560, 40);
			Ui.Put(panel, Ui.Lbl(T("Değişiklikler Kaydet'e basınca kalıcı olur; bazıları önizleme için hemen görünür."), UiStyle.F(15f), "sub"), 32, 64, 600, 24);
			string[] array = new string[6]
			{
				T("Genel"),
				T("Ekran"),
				T("Sensörler"),
				T("Müzik ve hava"),
				T("Gelişmiş"),
				T("Hakkında")
			};
			Segmented tabs = Ui.Put(panel, new Segmented
			{
				Items = array,
				Font = UiStyle.F(14f, 2)
			}, 32, 104, Math.Min(1062, 760), 42);
			_settingsTabs = tabs;
			Panel[] panels = new Panel[array.Length];
			int[] ys = new int[array.Length];
			for (int j = 0; j < panels.Length; j++)
			{
				panels[j] = Ui.Put(panel, new Panel
				{
					AutoScroll = true
				}, 0, 162, 1144, 698);
				ys[j] = 0;
			}
			_settingsPanels = panels;
			Func<int, int, Card> func = delegate(int tab, int h)
			{
				Card result = Ui.Put(panels[tab], new Card(), 32, ys[tab], 1062, h);
				ys[tab] += h + 16;
				return result;
			};
			Card parent = func(0, 246);
			SectionTitle(parent, T("Dil ve görünüm"), 20, 16, 300);
			Ui.Put(parent, Ui.Lbl(T("Dil"), UiStyle.F(15f)), 20, 62, 370, 36);
			KSelect langBox = Ui.Put(parent, new KSelect
			{
				Font = UiStyle.F(15f),
				MaxDropDownItems = 10
			}, 400, 62, 380, 36);
			string[][] languages = Lang.Languages;
			foreach (string[] array2 in languages)
			{
				langBox.Items.Add((!(array2[1] == array2[2])) ? (array2[1] + "  (" + array2[2] + ")") : array2[1]);
			}
			string effLang = ((!string.IsNullOrEmpty(c.UiLanguage)) ? c.UiLanguage : Lang.Detect());
			langBox.SelectedIndex = Math.Max(0, Array.FindIndex(Lang.Languages, (string[] l) => l[0] == effLang));
			langBox.SelectionChangeCommitted += delegate
			{
				int i2 = langBox.SelectedIndex;
				if (i2 >= 0)
				{
					Edit(delegate(AppConfig n)
					{
						n.UiLanguage = Lang.Languages[i2][0];
					});
				}
			};
			ToggleCheck follow = Ui.Put(parent, new ToggleCheck
			{
				Text = T("Windows'un açık / koyu ayarını izle"),
				Checked = (c.UiTheme == "sistem"),
				Font = UiStyle.F(14f)
			}, 682, 14, 360, 30);
			string[][] modes = new string[10][]
			{
				new string[2]
				{
					"koyu",
					T("Koyu")
				},
				new string[2]
				{
					"lacivert",
					T("Koyu lacivert")
				},
				new string[2]
				{
					"oled",
					T("Karanlık (OLED)")
				},
				new string[2]
				{
					"sari-kenar",
					T("Sarı kenar")
				},
				new string[2]
				{
					"mor",
					T("Mor gece")
				},
				new string[2]
				{
					"zumrut",
					T("Zümrüt")
				},
				new string[2]
				{
					"bordo",
					T("Bordo")
				},
				new string[2]
				{
					"acik",
					T("Aydınlık")
				},
				new string[2]
				{
					"gunes",
					T("Güneş")
				},
				new string[2]
				{
					"gokyuzu",
					T("Gökyüzü")
				}
			};
			List<AccentDot> accentDots = new List<AccentDot>();
			Action syncAccentDots = delegate
			{
				string mode = UiStyle.Mode;
				bool flag4 = UiStyle.HasOwnAccent(mode);
				string b = (_draft ?? _app.Config).UiAccent ?? "#FFD600";
				foreach (AccentDot item in accentDots)
				{
					item.Enabled = !flag4;
					item.Checked = !flag4 && string.Equals(item.Hex, b, StringComparison.OrdinalIgnoreCase);
				}
			};
			Ui.Put(parent, Ui.Lbl(T("Program teması"), UiStyle.F(15f)), 20, 120, 370, 38);
			KSelect themeSel = Ui.Put(parent, new KSelect
			{
				Font = UiStyle.F(15f),
				MaxDropDownItems = 10
			}, 400, 120, 380, 40);
			_themeSelTest = themeSel;
			string[][] array3 = modes;
			foreach (string[] array4 in array3)
			{
				themeSel.Items.Add(array4[1]);
			}
			themeSel.Swatch = (int i) => UiStyle.PreviewColors(modes[i][0]);
			Action syncTheme = delegate
			{
				int val = Array.FindIndex(modes, (string[] md) => md[0] == UiStyle.Mode);
				themeSel.SelectedIndex = Math.Max(0, val);
			};
			syncTheme();
			themeSel.SelectionChangeCommitted += delegate
			{
				string m = modes[Math.Max(0, themeSel.SelectedIndex)][0];
				Edit(delegate(AppConfig n)
				{
					n.UiTheme = m;
				});
				follow.Checked = false;
				UiStyle.Set(m);
				syncAccentDots();
			};
			follow.CheckedChanged += delegate
			{
				if (follow.Checked)
				{
					Edit(delegate(AppConfig n)
					{
						n.UiTheme = "sistem";
					});
					UiStyle.Set("sistem");
					syncTheme();
					syncAccentDots();
				}
				else if ((_draft ?? _app.Config).UiTheme == "sistem")
				{
					Edit(delegate(AppConfig n)
					{
						n.UiTheme = UiStyle.Mode;
					});
				}
			};
			Ui.Put(parent, Ui.Lbl(T("Vurgu rengi"), UiStyle.F(15f)), 20, 180, 370, 36);
			string[] array5 = new string[6]
			{
				T("Sarı"),
				T("Turuncu"),
				T("Nane"),
				T("Camgöbeği"),
				T("Çivit"),
				T("Pembe")
			};
			for (int num = 0; num < UiStyle.Accents.Length; num++)
			{
				string hex = UiStyle.Accents[num][0];
				AccentDot dot = Ui.Put(parent, new AccentDot
				{
					Hex = hex,
					AccessibleName = array5[num]
				}, 400 + num * 44, 182, 32, 32);
				ToolTip toolTip = new ToolTip();
				toolTip.SetToolTip(dot, array5[num]);
				dot.Click += delegate
				{
					if (dot.Enabled)
					{
						Edit(delegate(AppConfig n)
						{
							n.UiAccent = hex;
						});
						UiStyle.SetAccent(hex);
						syncAccentDots();
					}
				};
				accentDots.Add(dot);
			}
			Label ownNote = Ui.Put(parent, Ui.Lbl(T("Bu temanın kendi vurgu rengi var."), UiStyle.F(13f), "sub"), 672, 180, 370, 36);
			if (_ownNoteHandler != null)
			{
				UiStyle.Changed -= _ownNoteHandler;
			}
			_ownNoteHandler = delegate
			{
				if (!ownNote.IsDisposed)
				{
					ownNote.Visible = UiStyle.HasOwnAccent(UiStyle.Mode);
				}
			};
			UiStyle.Changed += _ownNoteHandler;
			ownNote.Visible = UiStyle.HasOwnAccent(UiStyle.Mode);
			syncAccentDots();
			Card parent2 = func(0, 186);
			SectionTitle(parent2, T("Başlangıç ve pencere"), 20, 16, 400);
			bool flag = false;
			try
			{
				flag = AppController.AutoStartEnabled();
			}
			catch
			{
			}
			string text = T("Windows açılınca başlat");
			bool? pendAuto = _pendAuto;
			CheckBox cAuto = Check(parent2, text, (!pendAuto.HasValue) ? flag : pendAuto.Value, 20, 52, 1022);
			cAuto.CheckedChanged += delegate
			{
				_pendAuto = cAuto.Checked;
				UpdateSaveBar();
			};
			CheckBox cClose = Check(parent2, T("Pencere kapatılınca saatin yanında çalışmaya devam et"), c.CloseToTray, 20, 84, 1022);
			cClose.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.CloseToTray = cClose.Checked;
				});
			};
			CheckBox cMin = Check(parent2, T("Simge durumuna küçültünce görev çubuğundan gizle"), c.MinimizeToTray, 20, 116, 1022);
			cMin.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.MinimizeToTray = cMin.Checked;
				});
			};
			CheckBox cHid = Check(parent2, T("Açılışta pencereyi gösterme, yalnızca saatin yanında başla"), c.StartMinimized, 20, 148, 1022);
			cHid.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.StartMinimized = cHid.Checked;
				});
			};
			Card parent3 = func(1, 180);
			SectionTitle(parent3, T("Ekran"), 20, 16, 400);
			Ui.Put(parent3, Ui.Lbl(T("Bağlantı noktası"), UiStyle.F(15f)), 20, 50, 370, 36);
			KSelect port = Ui.Put(parent3, new KSelect
			{
				Font = UiStyle.F(15f)
			}, 400, 50, 380, 36);
			Action action = delegate
			{
				string comPort = (_draft ?? _app.Config).ComPort;
				port.Items.Clear();
				port.Items.Add(T("Otomatik bul"));
				int selectedIndex = 0;
				foreach (ComPortInfo item2 in PortFinder.List())
				{
					int num12 = port.Items.Add(item2);
					if (item2.Port == comPort)
					{
						selectedIndex = num12;
					}
				}
				port.SelectedIndex = selectedIndex;
			};
			action();
			port.SelectedIndexChanged += delegate
			{
				string v = ((!(port.SelectedItem is ComPortInfo)) ? "AUTO" : ((ComPortInfo)port.SelectedItem).Port);
				Edit(delegate(AppConfig n)
				{
					n.ComPort = v;
				});
			};
			Ui.Put(parent3, Btn(T("Yenile"), action), 790, 50, 110, 36);
			Ui.Put(parent3, Ui.Lbl(T("Yön"), UiStyle.F(15f)), 20, 94, 370, 36);
			KSelect orient = Ui.Put(parent3, new KSelect
			{
				Font = UiStyle.F(15f)
			}, 400, 94, 380, 36);
			orient.Items.AddRange(new object[4]
			{
				T("Yatay"),
				T("Dikey"),
				T("Yatay, ters"),
				T("Dikey, ters")
			});
			orient.SelectedIndex = (int)c.Orientation;
			orient.SelectedIndexChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.Orientation = (Panelix.Display.Orientation)orient.SelectedIndex;
				});
			};
			CheckBox cAo = Check(parent3, T("Dikey temalarda ekranı kendiliğinden döndür"), c.AutoOrientation, 20, 140, 1022);
			cAo.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.AutoOrientation = cAo.Checked;
				});
			};
			Card parent4 = func(1, 196);
			SectionTitle(parent4, T("Gece kısma"), 20, 16, 400);
			CheckBox cN = Check(parent4, T("Gece saatlerinde ekranı kıs"), c.NightDim, 20, 52, 1022);
			Ui.Put(parent4, Ui.Lbl(T("Başlangıç ve bitiş saati"), UiStyle.F(15f)), 20, 94, 370, 34);
			NumberStepper nf = Ui.Put(parent4, new NumberStepper
			{
				Min = 0.0,
				Max = 23.0,
				Step = 1.0,
				Value = Math.Max(0, Math.Min(23, c.NightFrom)),
				Unit = ":00"
			}, 400, 94, 150, 34);
			NumberStepper nt = Ui.Put(parent4, new NumberStepper
			{
				Min = 0.0,
				Max = 23.0,
				Step = 1.0,
				Value = Math.Max(0, Math.Min(23, c.NightTo)),
				Unit = ":00"
			}, 570, 94, 150, 34);
			Ui.Put(parent4, Ui.Lbl(T("Gece parlaklığı"), UiStyle.F(15f)), 20, 138, 370, 34);
			NumberStepper nb = Ui.Put(parent4, new NumberStepper
			{
				Min = 5.0,
				Max = 100.0,
				Step = 5.0,
				Value = Math.Max(5, Math.Min(100, c.NightBrightness)),
				Unit = " %"
			}, 400, 138, 150, 34);
			Action syncN = delegate
			{
				NumberStepper numberStepper = nf;
				bool @checked = cN.Checked;
				nb.Enabled = @checked;
				nt.Enabled = @checked;
				numberStepper.Enabled = @checked;
			};
			syncN();
			cN.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.NightDim = cN.Checked;
				});
				syncN();
			};
			nf.ValueChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.NightFrom = (int)nf.Value;
				});
			};
			nt.ValueChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.NightTo = (int)nt.Value;
				});
			};
			nb.ValueChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.NightBrightness = (int)nb.Value;
				});
			};
			Card parent5 = func(1, 96);
			Ui.Put(parent5, Ui.Lbl(T("Ekran testi"), UiStyle.F(17f, 2)), 20, 14, 762, 26);
			Ui.Put(parent5, Ui.Lbl(T("15 saniye boyunca siyahtan beyaza gri basamaklar ve ana renkler gösterilir; sonra ekran kaldığı yerden devam eder."), UiStyle.F(13f), "sub"), 20, 42, 762, 40);
			Ui.Put(parent5, Btn(T("Testi başlat"), delegate
			{
				if (!_app.Display.Connected)
				{
					Dialogs.Info(this, T("Ekran testi"), T("Ekran bağlı değil."));
				}
				else
				{
					_app.Display.StartScreenTest(15);
				}
			}), 842, 26, 200, 40);
			Card parent6 = func(1, 172);
			SectionTitle(parent6, T("Bağlı ekran"), 20, 16, 400);
			string[] array6 = new string[6]
			{
				T("Model"),
				T("Çözünürlük"),
				T("Yazılım sürümü"),
				T("Bağlantı"),
				T("İç bellek"),
				T("SD kart")
			};
			int num2 = 511;
			_devInfoVals = new Label[array6.Length];
			for (int num3 = 0; num3 < array6.Length; num3++)
			{
				int num4 = num3 / 3;
				int num5 = num3 % 3;
				int num6 = 20 + num4 * (num2 + 20);
				int y = 52 + num5 * 36;
				Ui.Put(parent6, Ui.Lbl(array6[num3], UiStyle.F(14f), "sub"), num6, y, 150, 30);
				_devInfoVals[num3] = Ui.Put(parent6, Ui.Lbl("—", UiStyle.F(14f, 2)), num6 + 150, y, num2 - 150, 30);
			}
			_devInfoId = Ui.Put(parent6, Ui.Lbl(string.Empty, UiStyle.F(12f), "sub"), 20, 150, 1022, 18);
			UpdateDeviceInfo();
			Card parent7 = func(1, 590);
			SectionTitle(parent7, T("Video"), 20, 16, 400);
			Ui.Put(parent7, Ui.Lbl(T("Sensörler videoyla nasıl gösterilsin?"), UiStyle.F(15f, 2)), 20, 52, 1022, 26);
			string[][] array7 = new string[3][]
			{
				new string[3]
				{
					"katman",
					T("Sensörler videonun üstünde (varsayılan)"),
					T("Video ekranın kendi oynatıcısında oynar, sensörler üstüne çizilir.")
				},
				new string[3]
				{
					"sensor",
					T("Video bilgisayardan, kare kare"),
					T("Sensörler kesin görünür ama video saniyede 2-3 kare oynar. Katman sorun çıkarırsa kullanın.")
				},
				new string[3]
				{
					"akici",
					T("Yalnızca video"),
					T("Sensörler gösterilmez.")
				}
			};
			List<RadioCard> radios = new List<RadioCard>();
			for (int num7 = 0; num7 < array7.Length; num7++)
			{
				string id = array7[num7][0];
				RadioCard rc = Ui.Put(parent7, new RadioCard(array7[num7][1], array7[num7][2]), 20, 84 + num7 * 72, 1022, 64);
				rc.Checked = (c.VideoPriority ?? "katman") == id;
				rc.Picked += delegate
				{
					foreach (RadioCard item3 in radios)
					{
						item3.Checked = item3 == rc;
					}
					Edit(delegate(AppConfig n)
					{
						n.VideoPriority = id;
					});
				};
				radios.Add(rc);
			}
			Ui.Put(parent7, Ui.Lbl(T("Ekrana yükleme"), UiStyle.F(15f, 2)), 20, 306, 1022, 26);
			Segmented where = Ui.Put(parent7, new Segmented
			{
				Items = new string[3]
				{
					T("Otomatik"),
					T("İç bellek"),
					T("SD kart")
				},
				Font = UiStyle.F(14f, 2)
			}, 20, 338, 420, 42);
			where.SelectedIndex = ((c.VideoStorage == "ic") ? 1 : ((c.VideoStorage == "sd") ? 2 : 0));
			where.Changed += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.VideoStorage = ((where.SelectedIndex == 1) ? "ic" : ((where.SelectedIndex != 2) ? "otomatik" : "sd"));
				});
			};
			CheckBox keep = Check(parent7, T("Cihaz depolamasında yalnızca oynatılan videoyu tut."), c.DeviceKeepOnlyCurrent, 20, 390, 1022);
			keep.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.DeviceKeepOnlyCurrent = keep.Checked;
				});
			};
			Ui.Put(parent7, Ui.Lbl(T("Kare kare yöntemde en fazla kare/sn"), UiStyle.F(15f)), 20, 430, 370, 34);
			NumberStepper fps = Ui.Put(parent7, new NumberStepper
			{
				Min = 1.0,
				Max = 30.0,
				Step = 1.0,
				Value = Math.Max(1, Math.Min(30, c.VideoFps))
			}, 400, 430, 180, 34);
			fps.ValueChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.VideoFps = (int)fps.Value;
				});
			};
			Ui.Put(parent7, Btn(T("Varsayılana dön"), delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.VideoPriority = "katman";
					n.VideoStorage = "otomatik";
					n.DeviceKeepOnlyCurrent = false;
					n.VideoFps = 15;
					n.DeviceVideo = true;
				});
				foreach (RadioCard item4 in radios)
				{
					item4.Checked = item4 == radios[0];
				}
				where.SelectedIndex = 0;
				keep.Checked = false;
				fps.SetSilently(15.0);
			}), 20, 482, 200, 38);
			Card parent8 = func(2, 380);
			SectionTitle(parent8, T("Sensörler ve veriler"), 20, 16, 400);
			bool flag2 = PawnIoInstaller.IsInstalled();
			Ui.Put(parent8, Ui.Lbl((!flag2) ? T("PawnIO sürücüsü kurulu değil: işlemci sıcaklığı ve anakart fanları görünmüyor.") : T("PawnIO sürücüsü kurulu: işlemci sıcaklığı ve anakart fanları okunuyor."), UiStyle.F(14f), (!flag2) ? "bad" : "ok"), 20, 52, 802, 30);
			Ui.Put(parent8, Btn((!flag2) ? T("PawnIO'yu kur") : T("Kontrol et"), delegate
			{
				if (PawnIoInstaller.IsInstalled())
				{
					Dialogs.Info(this, "PawnIO", T("PawnIO sürücüsü zaten kurulu."));
				}
				else
				{
					ShowPawnIoDialog();
				}
			}, (!flag2) ? "primary" : "secondary"), 842, 48, 200, 38);
			CheckBox cAsk = Check(parent8, T("PawnIO kurulu değilse açılışta kurmayı öner"), c.AskPawnIo, 20, 92, 1022);
			cAsk.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.AskPawnIo = cAsk.Checked;
				});
			};
			Ui.Put(parent8, Ui.Lbl(T("Sensörler kaç milisaniyede bir güncellensin"), UiStyle.F(15f)), 20, 134, 370, 34);
			NumberStepper refresh = Ui.Put(parent8, new NumberStepper
			{
				Min = 250.0,
				Max = 10000.0,
				Step = 250.0,
				Value = Math.Max(250, Math.Min(10000, c.RefreshMs)),
				Unit = " ms"
			}, 400, 134, 200, 34);
			refresh.ValueChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.RefreshMs = (int)refresh.Value;
				});
			};
			Ui.Put(parent8, Ui.Lbl(T("Doluluğu gösterilecek sürücü"), UiStyle.F(15f)), 20, 176, 370, 34);
			KField disk = Ui.Put(parent8, new KField
			{
				Text = c.Disk
			}, 400, 176, 64, 34);
			disk.Committed += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.Disk = ((!string.IsNullOrEmpty(disk.Text)) ? disk.Text.Trim().Substring(0, 1).ToUpperInvariant() : "C");
				});
			};
			Ui.Put(parent8, Ui.Lbl(T("Ping adresi"), UiStyle.F(15f)), 20, 218, 370, 34);
			KField ping = Ui.Put(parent8, new KField
			{
				Text = c.PingHost,
				Placeholder = "1.1.1.1"
			}, 400, 218, 240, 34);
			ping.Committed += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.PingHost = ((!string.IsNullOrWhiteSpace(ping.Text)) ? ping.Text.Trim() : "1.1.1.1");
				});
			};
			CheckBox cF = Check(parent8, T("Sıcaklıkları °F göster"), c.Fahrenheit, 20, 264, 1022);
			cF.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.Fahrenheit = cF.Checked;
				});
			};
			CheckBox cShare = Check(parent8, T("Sensörleri RivaTuner ile paylaş (Overlay Editor'da AIDA veri kaynağı)"), c.ShareSensors, 20, 302, 1022);
			cShare.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.ShareSensors = cShare.Checked;
				});
			};
			Ui.Put(parent8, Ui.Lbl(T("Yalnızca seçtiğiniz sensörler paylaşılır: Sensörler sayfasında bir sensöre sağ tıklayıp \"RivaTuner'a paylaş\"ı seçin. Seçim yoksa hiçbir şey paylaşılmaz."), UiStyle.F(13f), "sub"), 20, 336, 1022, 24);
			Card parent9 = func(3, 200);
			SectionTitle(parent9, T("Müzik"), 20, 16, 400);
			CheckBox cMus = Check(parent9, T("Çalan müziği ve ses spektrumunu göster"), c.MusicEnabled, 20, 52, 1022);
			cMus.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.MusicEnabled = cMus.Checked;
				});
			};
			Ui.Put(parent9, Ui.Lbl(T("Ekolayzır görünümü"), UiStyle.F(15f)), 20, 94, 370, 34);
			KSelect eq = Ui.Put(parent9, new KSelect
			{
				Font = UiStyle.F(15f)
			}, 400, 94, 380, 36);
			string[][] eqStyles = EqStyles;
			foreach (string[] array8 in eqStyles)
			{
				eq.Items.Add(T(array8[1]));
			}
			int num9 = Array.FindIndex(EqStyles, (string[] es) => es[0] == (c.EqStyle ?? "led"));
			eq.SelectedIndex = ((num9 >= 0) ? num9 : 0);
			eq.SelectedIndexChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.EqStyle = EqStyles[Math.Max(0, eq.SelectedIndex)][0];
				});
			};
			Ui.Put(parent9, Ui.Lbl(T("Kendi stili seçilmemiş ekolayzırlarda kullanılır."), UiStyle.F(13f), "sub"), 792, 94, Math.Max(120, 250), 36);
			CheckBox cCov = Check(parent9, T("Albüm kapağını internetten bul (sanatçı ve şarkı adı Apple'ın iTunes aramasına gönderilir)"), c.MusicCovers, 20, 142, 1022);
			cCov.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.MusicCovers = cCov.Checked;
				});
			};
			Card parent10 = func(3, 150);
			SectionTitle(parent10, T("Hava durumu"), 20, 16, 400);
			CheckBox cW = Check(parent10, T("Hava durumunu göster (open-meteo.com)"), c.WeatherEnabled, 20, 52, 1022);
			cW.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.WeatherEnabled = cW.Checked;
				});
			};
			Ui.Put(parent10, Ui.Lbl(T("Şehir"), UiStyle.F(15f)), 20, 94, 370, 34);
			KField city = Ui.Put(parent10, new KField
			{
				Text = c.WeatherCity,
				Placeholder = T("Şehir adı yazın")
			}, 400, 94, 240, 34);
			Label cityInfo = Ui.Put(parent10, Ui.Lbl(CoordText(c.WeatherLatitude, c.WeatherLongitude), UiStyle.F(13f), "sub"), 760, 94, 282, 34);
			Action search = delegate
			{
				SearchCity(city, cityInfo);
			};
			Ui.Put(parent10, Btn(T("Bul"), delegate
			{
				search();
			}), 650, 94, 96, 34);
			city.Committed += delegate
			{
				if (!string.Equals(city.Text.Trim(), (_draft ?? _app.Config).WeatherCity ?? string.Empty, StringComparison.CurrentCultureIgnoreCase))
				{
					search();
				}
			};
			Card parent11 = func(4, 196);
			SectionTitle(parent11, T("Ekrana aktarım"), 20, 16, 400);
			CheckBox cBlack = Check(parent11, T("Hareketli temalarda siyah alanları saydam gönder"), c.BlackTransparent, 20, 52, 1022);
			cBlack.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.BlackTransparent = cBlack.Checked;
				});
			};
			Ui.Put(parent11, Ui.Lbl(T("Açıkken ekran saniyede ~24 kare çizer. Görüntüde boşluk ya da titreme olursa kapatın."), UiStyle.F(13f), "sub"), 20, 84, 1022, 24);
			CheckBox cShift = Check(parent11, T("Ekran yanmasına karşı durağan temaları ara ara birkaç piksel kaydır"), c.PixelShift, 20, 122, 1022);
			cShift.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.PixelShift = cShift.Checked;
				});
			};
			Ui.Put(parent11, Ui.Lbl(T("10 dakikada bir en fazla 2 piksel; fark edilmez. Hareketli temalar ve videolar zaten değiştiği için etkilenmez."), UiStyle.F(13f), "sub"), 20, 154, 1022, 24);
			Card parent12 = func(4, 186);
			SectionTitle(parent12, T("Diğer"), 20, 16, 400);
			CheckBox cOther = Check(parent12, T("Ekranın üretici uygulaması açıksa sormadan kapat"), c.AutoCloseOtherApp, 20, 52, 1022);
			cOther.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.AutoCloseOtherApp = cOther.Checked;
				});
			};
			bool flag3 = false;
			try
			{
				flag3 = AppController.FileAssociationEnabled();
			}
			catch
			{
			}
			string text2 = T(".turtheme dosyalarına çift tıklayınca Panelix ile aç");
			bool? pendAssoc = _pendAssoc;
			CheckBox cAssoc = Check(parent12, text2, (!pendAssoc.HasValue) ? flag3 : pendAssoc.Value, 20, 84, 1022);
			cAssoc.CheckedChanged += delegate
			{
				_pendAssoc = cAssoc.Checked;
				UpdateSaveBar();
			};
			CheckBox cNet = Check(parent12, T("İnternet özelliklerini kullan (hava durumu, albüm kapağı, ping)"), c.NetworkEnabled, 20, 116, 1022);
			cNet.CheckedChanged += delegate
			{
				Edit(delegate(AppConfig n)
				{
					n.NetworkEnabled = cNet.Checked;
				});
			};
			Ui.Put(parent12, Ui.Lbl(T("Kapalıyken Panelix hiçbir adrese bağlanmaz. Açıkken de yalnızca ekrandaki tema kullanıyorsa bağlanır."), UiStyle.F(13f), "sub"), 20, 148, 1022, 24);
			Card parent13 = func(4, 100);
			Ui.Put(parent13, Ui.Lbl(T("Varsayılana sıfırla"), UiStyle.F(17f, 2)), 20, 14, 762, 26);
			Ui.Put(parent13, Ui.Lbl(T("Tüm ayarlar (parlaklık dâhil) ilk kurulumdaki haline döner. Temalar, videolar ve ekranda gösterilen seçim korunur."), UiStyle.F(13f), "sub"), 20, 42, 780, 42);
			Ui.Put(parent13, Btn(T("Varsayılana sıfırla"), ResetSettingsToDefaults, "danger"), 822, 30, 220, 40);
			Card parent14 = func(5, 168);
			SectionTitle(parent14, F("Panelix {0}", "1.0.0"), 20, 16, 150);
			Ui.Put(parent14, Ui.Lbl(F("derleme {0} · {1}", BuildInfo.Number, BuildInfo.Date), UiStyle.F(13f), "sub"), 176, 20, 360, 22);
			Ui.Put(parent14, Ui.Lbl(T("USB sensör ekranları için sade sistem monitörü. Sensörler: LibreHardwareMonitor (MPL-2.0). Video: Windows Media Foundation. Hava durumu: open-meteo.com. Albüm kapakları: iTunes arama (yalnızca sanatçı ve şarkı adı gönderilir). İnternete yalnızca hava durumu, albüm kapağı, ping ve PawnIO kurulumu için çıkılır."), UiStyle.F(14f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 20, 48, 1022, 66);
			Ui.Put(parent14, Btn(T("Günlük dosyası"), delegate
			{
				OpenPath(Log.FilePath);
			}), 20, 116, 170, 38);
			Ui.Put(parent14, Btn(T("Panelix klasörü"), delegate
			{
				OpenPath(AppPaths.Root);
			}), 200, 116, 170, 38);
			Ui.Put(parent14, Btn(T("Lisanslar"), ShowLicenses), 380, 116, 170, 38);
			for (int num10 = 0; num10 < panels.Length; num10++)
			{
				Ui.Put(panels[num10], new Panel
				{
					BackColor = Color.Transparent
				}, 32, ys[num10], 10, 104);
			}
			tabs.Changed += delegate
			{
				ShowSettingsTab(tabs.SelectedIndex);
			};
			tabs.SelectedIndex = _settingsTab;
			ShowSettingsTab(_settingsTab);
			_saveBar = Ui.Put(panel, new Card
			{
				Kind = "raised"
			}, 32, 776, 1062, 68);
			Ui.Put(_saveBar, Ui.Lbl(T("Kaydedilmemiş değişiklikler var."), UiStyle.F(15f, 2)), 22, 0, 420, 68);
			int num11 = 1062;
			Ui.Put(_saveBar, Btn(T("Kaydet"), SaveSettings, "primary"), num11 - 16 - 140, 14, 140, 40);
			Ui.Put(_saveBar, Btn(T("Vazgeç"), CancelSettings), num11 - 16 - 140 - 10 - 120, 14, 120, 40);
			_saveBar.BringToFront();
			_saveBar.Visible = SettingsDirty();
			return panel;
		}

		private static string CoordText(double lat, double lon)
		{
			return string.Format(Lang.Culture, "{0:0.00}°, {1:0.00}°", lat, lon);
		}

		private void SearchCity(KField field, Label info)
		{
			string q = (field.Text ?? string.Empty).Trim();
			if (q.Length < 2)
			{
				info.Text = T("En az iki harf yazın.");
			}
			else
			{
				if (q == _cityQuery && (DateTime.Now - _cityAt).TotalSeconds < 3.0)
				{
					return;
				}
				_cityQuery = q;
				_cityAt = DateTime.Now;
				info.Text = T("Aranıyor…");
				string lang = Lang.Code;
				ThreadPool.QueueUserWorkItem(delegate
				{
					List<Tuple<string, string, double, double>> found = new List<Tuple<string, string, double, double>>();
					string err = null;
					try
					{
						string address = "https://geocoding-api.open-meteo.com/v1/search?count=6&format=json&language=" + Uri.EscapeDataString(lang) + "&name=" + Uri.EscapeDataString(q);
						string input;
						using (WebClient webClient = Net.Client())
						{
							webClient.Encoding = Encoding.UTF8;
							input = webClient.DownloadString(address);
						}
						Dictionary<string, object> dictionary = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(input);
						if (dictionary != null && dictionary.TryGetValue("results", out var value) && value is object[])
						{
							object[] array = (object[])value;
							for (int i = 0; i < array.Length; i++)
							{
								Dictionary<string, object> dictionary2 = (Dictionary<string, object>)array[i];
								string text = ((!dictionary2.ContainsKey("name")) ? q : (dictionary2["name"] as string));
								List<string> list = new List<string> { text };
								if (dictionary2.ContainsKey("admin1") && dictionary2["admin1"] is string && (string)dictionary2["admin1"] != text)
								{
									list.Add((string)dictionary2["admin1"]);
								}
								if (dictionary2.ContainsKey("country") && dictionary2["country"] is string)
								{
									list.Add((string)dictionary2["country"]);
								}
								found.Add(Tuple.Create(text, string.Join(", ", list), Convert.ToDouble(dictionary2["latitude"]), Convert.ToDouble(dictionary2["longitude"])));
							}
						}
					}
					catch (Exception ex)
					{
						err = ex.Message;
						Log.Write("Sehir aramasi: " + ex.Message);
					}
					if (!base.IsDisposed)
					{
						BeginInvoke((Action)delegate
						{
							Action<Tuple<string, string, double, double>> pick = delegate(Tuple<string, string, double, double> f)
							{
								field.Text = f.Item1;
								info.Text = f.Item2 + "  ·  " + CoordText(f.Item3, f.Item4);
								Edit(delegate(AppConfig n)
								{
									n.WeatherCity = f.Item1;
									n.WeatherLatitude = Math.Round(f.Item3, 4);
									n.WeatherLongitude = Math.Round(f.Item4, 4);
								});
							};
							if (err != null)
							{
								info.Text = T("Arama yapılamadı; internet bağlantısını kontrol edin.");
							}
							else if (found.Count == 0)
							{
								info.Text = T("Bu adla bir yer bulunamadı.");
							}
							else if (found.Count == 1)
							{
								pick(found[0]);
							}
							else
							{
								info.Text = F("{0} yer bulundu; birini seçin.", found.Count);
								ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
								foreach (Tuple<string, string, double, double> item in found)
								{
									Tuple<string, string, double, double> ff = item;
									contextMenuStrip.Items.Add(item.Item2, null, delegate
									{
										pick(ff);
									});
								}
								contextMenuStrip.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
								UiStyle.Menu(contextMenuStrip);
								contextMenuStrip.Show(field, new Point(0, field.Height + 4));
							}
						});
					}
				});
			}
		}

		private CheckBox Check(Control parent, string text, bool value, int x, int y, int w)
		{
			return Ui.Put(parent, new ToggleCheck
			{
				Text = text,
				Checked = value,
				Font = UiStyle.F(15f),
				AutoEllipsis = true
			}, x, y, w, 30);
		}

		/// <summary>R34: exe'ye gomulu ucuncu taraf lisans bildirimi.</summary>
		private void ShowLicenses()
		{
			string text = string.Empty;
			try
			{
				using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("Panelix.lisanslar.txt"))
				{
					using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
					{
						text = streamReader.ReadToEnd();
					}
				}
			}
			catch (Exception ex)
			{
				text = ex.Message;
			}
			PanelDialog f = new PanelDialog(T("Lisanslar"), null, 720);
			try
			{
				TextBox box = Ui.Put(f.Body, new TextBox
				{
					BackColor = UiStyle.Surface2,
					ForeColor = UiStyle.Fore,
					Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n"),
					Multiline = true,
					ReadOnly = true,
					ScrollBars = ScrollBars.Vertical,
					Font = UiStyle.F(12f),
					BorderStyle = BorderStyle.FixedSingle
				}, 0, 0, f.BodyWidth, 420);
				f.AddButton(T("Tamam"), "primary", delegate
				{
					f.Close();
				});
				f.Finish(422);
				f.Shown += delegate
				{
					box.SelectionStart = 0;
					box.SelectionLength = 0;
				};
				f.ShowDialog(this);
			}
			finally
			{
				((IDisposable)f).Dispose();
			}
		}

		private void CheckPawnIo()
		{
			if (_pawnAsked || !_admin || !_app.Config.AskPawnIo || !_app.Sensors.LhmReady)
			{
				return;
			}
			if (_app.Sensors.PawnIoInstalled || PawnIoInstaller.IsInstalled())
			{
				_pawnAsked = true;
				return;
			}
			_pawnAsked = true;
			if (base.Visible && base.WindowState != FormWindowState.Minimized)
			{
				BeginInvoke(new Action(ShowPawnIoDialog));
				return;
			}
			Balloon(T("PawnIO sürücüsü kurulu değil"), T("İşlemci sıcaklığı ve fanlar görünmüyor. Kurmak için tıklayın."), delegate
			{
				ShowWindow();
				ShowPawnIoDialog();
			});
		}

		private void ShowPawnIoDialog()
		{
			bool restartRequested;
			using (PawnIoDialog pawnIoDialog = new PawnIoDialog(_app))
			{
				pawnIoDialog.ShowDialog(this);
				restartRequested = pawnIoDialog.RestartRequested;
			}
			if (restartRequested)
			{
				RestartApp();
			}
		}

		private bool PawnIoCached()
		{
			if ((DateTime.Now - _pawnCheckAt).TotalSeconds > 10.0)
			{
				_pawnCheckAt = DateTime.Now;
				_pawnCached = PawnIoInstaller.IsInstalled();
			}
			return _pawnCached;
		}
	}
}
