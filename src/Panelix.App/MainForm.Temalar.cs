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
	// MainForm: Temalar sayfasi, ice aktarma (ayni ad sorusu), sik kullanilanlar (R57: 5 700 satirlik tek dosya sayfalara bolundu; davranis ayni)
	public partial class MainForm
	{
		private Panel BuildThemesPage()
		{
			Panel panel = new Panel();
			_themesSub = Header(panel, T("Temalar"), string.Empty, Btn(T("Yeni tema oluştur"), delegate
			{
				OpenEditor(null, fromTray: false);
			}), Btn(T("Tema ekle"), PickAndImport), Btn(T("Klasörden al"), ImportThemeFolder));
			_themeSearch = Ui.Put(panel, new TextBox
			{
				Font = UiStyle.F(15f),
				RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No)
			}, 32, 108, 172, 32);
			_themeSortBtn = Ui.Put(panel, new KButton(string.Empty)
			{
				IconKind = "sort"
			}, 210, 104, 40, 40);
			ContextMenuStrip sortMenu = new ContextMenuStrip
			{
				RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No)
			};
			string[][] array = new string[3][]
			{
				new string[2]
				{
					"az",
					T("A → Z")
				},
				new string[2]
				{
					"za",
					T("Z → A")
				},
				new string[2]
				{
					"new",
					T("Son eklenen")
				}
			};
			foreach (string[] array2 in array)
			{
				string code = array2[0];
				ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(array2[1]);
				toolStripMenuItem.Tag = code;
				toolStripMenuItem.ToolTipText = array2[1];
				ToolStripMenuItem toolStripMenuItem2 = toolStripMenuItem;
				toolStripMenuItem2.Click += delegate
				{
					SetThemeSort(code);
				};
				sortMenu.Items.Add(toolStripMenuItem2);
			}
			sortMenu.ShowItemToolTips = false;
			sortMenu.Opening += delegate
			{
				foreach (ToolStripMenuItem item in sortMenu.Items)
				{
					item.Text = ((!((string)item.Tag == ThemeSortCode)) ? "      " : "✓   ") + item.ToolTipText;
				}
				UiStyle.Menu(sortMenu);
			};
			UiStyle.Menu(sortMenu);
			_themeSortBtn.Click += delegate
			{
				sortMenu.Show(_themeSortBtn, new Point(0, _themeSortBtn.Height + 4));
			};
			UpdateSortTip();
			SetCue(_themeSearch, T("Tema ara"));
			_themeSearch.TextChanged += delegate
			{
				FillThemes();
			};
			_themeFilter = Ui.Put(panel, new Segmented
			{
				Items = new string[5]
				{
					T("Hepsi"),
					T("Favoriler"),
					T("Videolu"),
					T("Yatay"),
					T("Dikey")
				},
				Font = UiStyle.F(13f, 2)
			}, 256, 102, Math.Min(520, 528), 42);
			_themeFilter.Changed += delegate
			{
				FillThemes();
			};
			_themeGrid = Ui.Put(panel, new CardGrid
			{
				CardW = 236,
				ImageH = 142,
				EmptyText = T("Bu süzgece uyan tema yok.")
			}, 32, 156, 752, 688);
			_themeGrid.StarClicked += delegate(CardGrid.Item it)
			{
				ToggleFavoriteTheme(it.Key);
			};
			_themeGrid.CancelClicked += delegate
			{
				CancelTransferUi();
			};
			_themeGrid.DeleteClicked += delegate(CardGrid.Item it)
			{
				DeleteThemes(new List<string> { it.Key }, quick: true);
			};
			_themeGrid.CancelText = T("Yüklemeyi iptal et");
			_themeGrid.SelectionChanged += ShowSelectedTheme;
			_themeGrid.Activated += delegate
			{
				UseSelectedTheme();
			};
			ContextMenuStrip cm = new ContextMenuStrip();
			ToolStripItem miUse = cm.Items.Add(T("Ekranda kullan"), null, delegate
			{
				UseSelectedTheme();
			});
			ToolStripItem miEdit = cm.Items.Add(T("Düzenle"), null, delegate
			{
				string text4 = SelectedThemeName();
				if (text4 != null)
				{
					OpenEditor(text4, fromTray: false);
				}
			});
			ToolStripItem miCopy = cm.Items.Add(T("Kopyasını oluştur"), null, delegate
			{
				CopySelectedTheme();
			});
			ToolStripItem miFolder = cm.Items.Add(T("Dosyalarını göster"), null, delegate
			{
				string text3 = SelectedThemeName();
				if (text3 != null)
				{
					ShowThemeFiles(text3);
				}
			});
			cm.Items.Add(new ToolStripSeparator());
			ToolStripItem miDel = cm.Items.Add(T("Kaldır"), null, delegate
			{
				DeleteSelectedTheme();
			});
			miDel.Tag = "danger";
			cm.Opening += delegate(object s, CancelEventArgs e)
			{
				int count = _themeGrid.Selected.Count;
				if (count == 0)
				{
					e.Cancel = true;
				}
				else
				{
					ToolStripItem toolStripItem = miUse;
					bool flag = count == 1;
					miFolder.Enabled = flag;
					miCopy.Enabled = flag;
					miEdit.Enabled = flag;
					toolStripItem.Enabled = flag;
					miDel.Text = ((count <= 1) ? T("Kaldır") : F("{0} temayı kaldır", count));
					UiStyle.Menu(cm);
				}
			};
			cm.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			UiStyle.Menu(cm);
			_themeGrid.ContextMenuStrip = cm;
			Card parent = Ui.Put(panel, new Card(), 800, 102, 312, 742);
			_selPreview = Ui.Put(parent, new PictureBox
			{
				SizeMode = PictureBoxSizeMode.Zoom,
				BackColor = Color.FromArgb(14, 19, 27)
			}, 16, 16, 280, 168);
			_selName = Ui.Put(parent, Ui.Lbl(string.Empty, UiStyle.D(22f)), 16, 196, 280, 30);
			_selDesc = Ui.Put(parent, Ui.Lbl(string.Empty, UiStyle.F(14f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 16, 228, 280, 44);
			_useBtn = Ui.Put(parent, Btn(T("Ekranda kullan"), UseSelectedTheme, "primary"), 16, 280, 280, 46);
			_editBtn = Ui.Put(parent, Btn(T("Düzenle"), delegate
			{
				string text2 = SelectedThemeName();
				if (text2 != null)
				{
					OpenEditor(text2, fromTray: false);
				}
			}), 16, 336, 136, 40);
			_delBtn = Ui.Put(parent, Btn(T("Kaldır"), DeleteSelectedTheme, "danger"), 160, 336, 136, 40);
			Ui.Put(parent, Btn(T("Kopyasını oluştur"), CopySelectedTheme), 16, 384, 280, 40);
			Ui.Put(parent, Btn(T("Dosyalarını göster"), delegate
			{
				string text = SelectedThemeName();
				if (text != null)
				{
					ShowThemeFiles(text);
				}
			}), 16, 432, 280, 40);
			Ui.Put(parent, Ui.Lbl(T("Birden çok tema eklemek için dosyaları bu pencereye sürükleyin. Sonunda tek bir özet gösterilir. Seçili temayı Delete tuşuyla kaldırabilirsiniz."), UiStyle.F(13f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 16, 490, 280, 100);
			return panel;
		}

		private string ThemeTitle(string name)
		{
			if (string.IsNullOrEmpty(name))
			{
				return string.Empty;
			}
			Theme theme = LoadThemeCached(name);
			return (theme == null || string.IsNullOrWhiteSpace(theme.Name) || !(theme.Name != "Tema")) ? name : T(theme.Name);
		}

		private Theme LoadThemeCached(string name)
		{
			if (_themeCache.TryGetValue(name, out var value))
			{
				return value;
			}
			try
			{
				value = Theme.Load(name);
			}
			catch
			{
				value = null;
			}
			_themeCache[name] = value;
			return value;
		}

		private Bitmap ThemeThumb(string name)
		{
			if (_thumbCache.TryGetValue(name, out var value))
			{
				return value;
			}
			Theme theme = LoadThemeCached(name);
			try
			{
				string text = AppPaths.PreviewIn(ThemeStore.AssetDir(name));
				if (text != null)
				{
					value = LoadImage(text, 320, 192);
				}
				else if (theme != null)
				{
					Snapshot snap = _app.Sensors.Current;
					if (!SensorsReady(snap) || (UsesWeather(theme) && !WeatherReady(snap) && _app.Config.WeatherEnabled && _app.Config.NetworkEnabled && _thumbTries < 60))
					{
						// Acilista sensorler henuz okunmadan cizildi ("-" degerler); veri gelince yeniden cizilecek
						_thumbEarly.Add(name);
					}
					using (Renderer renderer = new Renderer())
					{
						using (Bitmap bitmap = renderer.Render(theme, snap, null))
						{
							value = Ui.Contain(bitmap, (bitmap.Width < bitmap.Height) ? 115 : 320, (bitmap.Width < bitmap.Height) ? 192 : 192, Color.FromArgb(14, 19, 27));
						}
					}
				}
			}
			catch
			{
			}
			_thumbCache[name] = value;
			return value;
		}

		private readonly HashSet<string> _thumbEarly = new HashSet<string>();

		// Hava verisi hic gelmezse (ag yok vb.) kucuk resimler en fazla ~1 dk yeniden denenir
		private int _thumbTries;

		private static bool UsesWeather(Theme t)
		{
			if (t == null)
			{
				return false;
			}
			SensorDemand d = new SensorDemand();
			d.AddTheme(t);
			return d.Weather;
		}

		private static bool WeatherReady(Snapshot snap)
		{
			Reading reading = (snap == null) ? null : snap.Get("weather.temp");
			return reading != null && reading.Value.HasValue;
		}

		private static bool SensorsReady(Snapshot snap)
		{
			if (snap == null)
			{
				return false;
			}
			Reading reading = snap.Get("cpu.load");
			return reading != null && reading.Value.HasValue;
		}

		/// <summary>
		/// Sensorler gelmeden cizilen kucuk resimleri veri gelince yeniler (saniyelik arayuz turundan cagrilir).
		/// Eskiden acilista "-" degerlerle cizilen resim program kapanana kadar oyle kaliyordu.
		/// </summary>
		private void RefreshEarlyThumbs()
		{
			if (_thumbEarly.Count == 0 || !SensorsReady(_app.Sensors.Current))
			{
				return;
			}
			_thumbTries++;
			List<string> list = new List<string>(_thumbEarly);
			_thumbEarly.Clear();
			foreach (string item in list)
			{
				_thumbCache.Remove(item);
			}
			if (_themeGrid != null)
			{
				foreach (string item2 in list)
				{
					CardGrid.Item item3 = _themeGrid.Find(item2);
					if (item3 != null)
					{
						item3.Image = ThemeThumb(item2);
					}
				}
				_themeGrid.Invalidate();
			}
			string text = SelectedThemeName();
			if (_selPreview != null && text != null && list.Contains(text))
			{
				_selPreview.Image = ThemeThumb(text);
			}
			string text2 = _app.Config.Theme;
			if (_modeThumb != null && text2 != null && list.Contains(text2))
			{
				_modeThumb.Image = ThemeThumb(text2);
			}
		}

		private static Bitmap LoadImage(string path, int maxW, int maxH)
		{
			using (MemoryStream stream = new MemoryStream(File.ReadAllBytes(path)))
			{
				using (Image image = Image.FromStream(stream))
				{
					float num = Math.Min(1f, Math.Min((float)maxW / (float)image.Width, (float)maxH / (float)image.Height));
					Bitmap bitmap = new Bitmap(Math.Max(1, (int)((float)image.Width * num)), Math.Max(1, (int)((float)image.Height * num)));
					using (Graphics graphics = Graphics.FromImage(bitmap))
					{
						Ui.Smooth(graphics);
						graphics.DrawImage(image, 0, 0, bitmap.Width, bitmap.Height);
					}
					return bitmap;
				}
			}
		}

		private string ThemeKindText(Theme t)
		{
			if (t == null)
			{
				return T("Okunamadı");
			}
			string text = (HasRealVideo(t) ? T("Videolu") : ((!AppController.IsCarrierVideo(t.BackgroundVideo)) ? T("Resimli") : T("Hareketli")));
			return text + ", " + ((t.Height <= t.Width) ? T("yatay") : T("dikey"));
		}

		private void ScreenSize(out int w, out int h)
		{
			DeviceModel model = _app.Display.Model;
			if (model != null && model.Width > 0)
			{
				w = model.Width;
				h = model.Height;
				if (_app.Config.ScreenWidth != w || _app.Config.ScreenHeight != h)
				{
					int ww = w;
					int hh = h;
					Change(delegate(AppConfig n)
					{
						n.ScreenWidth = ww;
						n.ScreenHeight = hh;
					});
				}
			}
			else
			{
				w = ((_app.Config.ScreenWidth <= 0) ? 800 : _app.Config.ScreenWidth);
				h = ((_app.Config.ScreenHeight <= 0) ? 480 : _app.Config.ScreenHeight);
			}
		}

		private void SetThemeSort(string code)
		{
			if (!(code == ThemeSortCode))
			{
				Change(delegate(AppConfig n)
				{
					n.ThemeSort = code;
				});
				UpdateSortTip();
				FillThemes();
			}
		}

		private void UpdateSortTip()
		{
			if (_themeSortBtn != null)
			{
				if (_sortTip == null)
				{
					_sortTip = new ToolTip();
				}
				string themeSortCode = ThemeSortCode;
				_sortTip.SetToolTip(_themeSortBtn, T("Sırala") + ": " + ((themeSortCode == "za") ? T("Z → A") : ((!(themeSortCode == "new")) ? T("A → Z") : T("Son eklenen"))));
			}
		}

		private DateTime ThemeAddedAt(string name)
		{
			try
			{
				return File.GetCreationTimeUtc(ThemeStore.JsonPath(name));
			}
			catch
			{
				return DateTime.MinValue;
			}
		}

		private Image LiveThemeFrame(string name)
		{
			Theme theme = LoadThemeCached(name);
			if (theme == null)
			{
				return null;
			}
			using (Bitmap bitmap = _liveRenderer.Render(theme, _app.Sensors.Current))
			{
				int num = 360;
				int height = Math.Max(1, num * bitmap.Height / Math.Max(1, bitmap.Width));
				Bitmap bitmap2 = new Bitmap(num, height);
				using (Graphics graphics = Graphics.FromImage(bitmap2))
				{
					graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
					graphics.DrawImage(bitmap, 0, 0, num, height);
				}
				return bitmap2;
			}
		}

		private void FillThemes()
		{
			if (_themeGrid == null)
			{
				return;
			}
			_themesDirty = false;
			string sel = SelectedThemeName() ?? _app.Config.Theme;
			List<string> source = Theme.ListNames().ToList();
			ScreenSize(out var sw, out var sh);
			source = source.Where(delegate(string n)
			{
				Theme theme2 = LoadThemeCached(n);
				return theme2 == null || !DefaultThemes.IsBuiltin(theme2) || DefaultThemes.Fits(theme2, sw, sh) || n == _app.Config.Theme;
			}).ToList();
			_themesSub.Text = F("{0} tema yüklü. Bir temaya tıklayın, sağda önizlemesini görün.", source.Count);
			StringComparer comparer = StringComparer.Create(Lang.Culture ?? CultureInfo.CurrentCulture, ignoreCase: true);
			switch (ThemeSortCode)
			{
			case "za":
				source = source.OrderByDescending((string n) => ThemeTitle(n), comparer).ToList();
				break;
			case "new":
				source = source.OrderByDescending((string n) => ThemeAddedAt(n)).ThenBy((string n) => ThemeTitle(n), comparer).ToList();
				break;
			default:
				source = source.OrderBy((string n) => ThemeTitle(n), comparer).ToList();
				break;
			}
			string text = (_themeSearch.Text ?? string.Empty).Trim().ToLowerInvariant();
			int selectedIndex = _themeFilter.SelectedIndex;
			_themeGrid.Items.Clear();
			List<KeyValuePair<string, List<CardGrid.Item>>> groups = new List<KeyValuePair<string, List<CardGrid.Item>>>();
			Func<string, List<CardGrid.Item>> func = delegate(string title)
			{
				foreach (KeyValuePair<string, List<CardGrid.Item>> item4 in groups)
				{
					if (item4.Key == title)
					{
						return item4.Value;
					}
				}
				List<CardGrid.Item> list = new List<CardGrid.Item>();
				groups.Add(new KeyValuePair<string, List<CardGrid.Item>>(title, list));
				return list;
			};
			func(T("Yerleşik temalar"));
			func(T("Benim temalarım"));
			func(T("İçe aktarılanlar"));
			foreach (string item5 in source)
			{
				Theme theme = LoadThemeCached(item5);
				string text2 = ThemeTitle(item5);
				if (text.Length > 0 && !item5.ToLowerInvariant().Contains(text) && !text2.ToLowerInvariant().Contains(text))
				{
					continue;
				}
				bool flag = HasRealVideo(theme);
				bool flag2 = theme != null && theme.Height > theme.Width;
				bool flag3 = IsFavoriteTheme(item5);
				if ((selectedIndex == 1 && !flag3) || (selectedIndex == 2 && !flag) || (selectedIndex == 3 && flag2) || (selectedIndex == 4 && !flag2))
				{
					continue;
				}
				bool flag4 = item5 == _app.Config.Theme && _app.Config.DisplayMode != "video";
				CardGrid.Item item = new CardGrid.Item();
				item.Key = item5;
				item.Title = text2;
				item.Sub = ThemeKindText(theme);
				item.Badge = ((!flag4) ? null : T("Ekranda"));
				item.Image = ThemeThumb(item5);
				item.Star = flag3;
				item.Deletable = true;
				CardGrid.Item item2 = item;
				if (theme != null && Renderer.IsAnimated(theme))
				{
					string tn = item5;
					item2.Live = () => LiveThemeFrame(tn);
				}
				string arg = ((theme != null && DefaultThemes.IsBuiltin(theme)) ? T("Yerleşik temalar") : ((theme == null || !(theme.Source == "ithal")) ? T("Benim temalarım") : T("İçe aktarılanlar")));
				func(arg).Add(item2);
			}
			foreach (KeyValuePair<string, List<CardGrid.Item>> item6 in groups)
			{
				if (item6.Value.Count != 0)
				{
					_themeGrid.Items.Add(new CardGrid.Item
					{
						Key = "\u0001h:" + item6.Key,
						Title = item6.Key,
						Sub = item6.Value.Count.ToString(),
						Header = true
					});
					_themeGrid.Items.AddRange(item6.Value);
				}
			}
			for (int num = _importing.Count - 1; num >= 0; num--)
			{
				_themeGrid.Items.Insert(0, new CardGrid.Item
				{
					Key = "\u0001ekle:" + _importing[num],
					Title = Path.GetFileNameWithoutExtension(_importing[num]),
					Progress = -1.0,
					Phase = T("Ekleniyor…")
				});
			}
			_pendingThemeSig = null;
			_themeGrid.Reflow();
			if (_themeGrid.Items.Any((CardGrid.Item i) => i.Key == sel))
			{
				_themeGrid.SelectOnly(sel);
			}
			else
			{
				CardGrid.Item item3 = _themeGrid.Items.FirstOrDefault((CardGrid.Item i) => !i.Header);
				if (item3 != null)
				{
					_themeGrid.SelectOnly(item3.Key);
				}
			}
			ShowSelectedTheme();
		}

		private void UpdatePendingTheme()
		{
			if (_themeGrid == null)
			{
				return;
			}
			AppConfig config = _app.Config;
			DisplayService display = _app.Display;
			DisplayService.VideoPhases videoPhase = display.VideoPhase;
			bool flag = config.DisplayMode != "video" && (videoPhase == DisplayService.VideoPhases.Preparing || videoPhase == DisplayService.VideoPhases.Uploading || videoPhase == DisplayService.VideoPhases.Starting);
			string theme = config.Theme;
			if (!flag)
			{
				if (_pendingThemeSig != null)
				{
					CardGrid.Item item = _themeGrid.Find(_pendingThemeSig.Split('|')[0]);
					if (item != null)
					{
						item.Cancelable = false;
						_themeGrid.SetProgress(item.Key, null, null);
					}
				}
				_pendingThemeSig = null;
				return;
			}
			double num = ((videoPhase != DisplayService.VideoPhases.Starting) ? display.VideoProgress : (-1.0));
			string text;
			switch (videoPhase)
			{
			case DisplayService.VideoPhases.Preparing:
				text = F("Video hazırlanıyor {0}%", Math.Round(Math.Max(0.0, num) * 100.0));
				break;
			case DisplayService.VideoPhases.Uploading:
				text = F("Video yükleniyor {0}%", Math.Round(Math.Max(0.0, num) * 100.0));
				break;
			default:
				text = T("Başlatılıyor…");
				break;
			}
			string phase = text;
			CardGrid.Item item2 = _themeGrid.Find(theme);
			if (item2 != null)
			{
				item2.Cancelable = videoPhase != DisplayService.VideoPhases.Starting;
			}
			_themeGrid.SetProgress(theme, num, phase);
			_pendingThemeSig = theme + "|" + videoPhase;
		}

		private void ShowSelectedTheme()
		{
			string text = SelectedThemeName();
			bool flag = text != null;
			KButton useBtn = _useBtn;
			bool flag2 = flag;
			_delBtn.Enabled = flag2;
			_editBtn.Enabled = flag2;
			useBtn.Enabled = flag2;
			if (!flag)
			{
				_selName.Text = string.Empty;
				_selDesc.Text = string.Empty;
				_selPreview.Image = null;
				return;
			}
			int count = _themeGrid.Selected.Count;
			Theme t = LoadThemeCached(text);
			_selName.Text = ((count <= 1) ? ThemeTitle(text) : F("{0} tema seçili", count));
			bool flag3 = text == _app.Config.Theme && _app.Config.DisplayMode != "video";
			_selDesc.Text = ((count <= 1) ? (((!flag3) ? string.Empty : (T("Şu an ekranda.") + " ")) + ThemeKindText(t) + ".") : T("Seçili temaları birlikte kaldırabilirsiniz."));
			_selPreview.Image = ThemeThumb(text);
			_delBtn.Text = ((count <= 1) ? T("Kaldır") : F("{0} temayı kaldır", count));
		}

		private static bool Busy(CardGrid.Item i)
		{
			return i.Key.StartsWith("\u0001") || i.Progress.HasValue;
		}

		private string SelectedThemeName()
		{
			return SelectedThemeNames().FirstOrDefault();
		}

		private List<string> SelectedThemeNames()
		{
			return (_themeGrid != null) ? (from i in _themeGrid.Items
				where _themeGrid.Selected.Contains(i.Key) && !i.Key.StartsWith("\u0001")
				select i.Key).ToList() : new List<string>();
		}

		private void UseSelectedTheme()
		{
			string text = SelectedThemeName();
			if (text == null)
			{
				return;
			}
			if (ThemeAlreadyOnScreen(text))
			{
				ProgressPopup.Run(this, ThemeTitle(text), () => ProgressPopup.State.Ok(T("Bu tema zaten ekranda.")));
				return;
			}
			AppConfig before = _app.Config.Clone();
			_app.UseTheme(text);
			SyncVideoUi();
			FillThemes();
			ShowProgress(T("Tema yükleniyor"), text, before);
		}

		private bool ThemeAlreadyOnScreen(string name)
		{
			DisplayService display = _app.Display;
			if (_app.Config.DisplayMode != "tema" || !string.Equals(_app.Config.Theme, name, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			if (!display.Connected || display.Paused)
			{
				return false;
			}
			if (!_app.DeviceVideoWanted)
			{
				return display.ShownCounter > 0;
			}
			return display.VideoPhase == DisplayService.VideoPhases.Playing;
		}

		private void PickAndImport()
		{
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.Title = T("Tema ekle");
			openFileDialog.Filter = T("Temalar") + " (*.turtheme;*.json)|*.turtheme;*.json";
			openFileDialog.Multiselect = true;
			using (OpenFileDialog openFileDialog2 = openFileDialog)
			{
				if (openFileDialog2.ShowDialog(this) == DialogResult.OK)
				{
					OpenFiles(openFileDialog2.FileNames);
				}
			}
		}

		private void ImportThemeFolder()
		{
			FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
			folderBrowserDialog.Description = T("İçinde .turtheme dosyaları bulunan klasörü seçin (alt klasörler de taranır)");
			folderBrowserDialog.ShowNewFolderButton = false;
			string selectedPath;
			using (FolderBrowserDialog folderBrowserDialog2 = folderBrowserDialog)
			{
				if (folderBrowserDialog2.ShowDialog(this) != DialogResult.OK)
				{
					return;
				}
				selectedPath = folderBrowserDialog2.SelectedPath;
			}
			List<string> list = new List<string>();
			try
			{
				string text = Path.Combine(selectedPath, "theme");
				string path = ((!Directory.Exists(text)) ? selectedPath : text);
				list.AddRange(Directory.GetFiles(path, "*.turtheme", SearchOption.AllDirectories));
			}
			catch (Exception ex)
			{
				Dialogs.Info(this, T("Temalar"), ex.Message);
				return;
			}
			if (list.Count == 0)
			{
				Dialogs.Info(this, T("Temalar"), T("Bu klasörde .turtheme dosyası bulunamadı."));
			}
			else
			{
				ImportThemeFiles(list);
			}
		}

		private void CopySelectedTheme()
		{
			string text = SelectedThemeName();
			if (text == null)
			{
				return;
			}
			string text2 = Dialogs.Input(this, T("Kopyasını oluştur"), T("Yeni tema adı:"), text + " 2");
			if (text2 == null)
			{
				return;
			}
			text2 = Theme.SafeName(text2);
			try
			{
				Theme theme = Theme.Load(text);
				theme.Name = text2;
				theme.Builtin = null;
				theme.BuiltinVersion = 0;
				theme.Save(text2);
				FillThemes();
			}
			catch (Exception ex)
			{
				Dialogs.Info(this, T("Kopyalanamadı"), ex.Message);
			}
		}

		private void ShowThemeFiles(string name)
		{
			string text = ThemeStore.AssetDir(name);
			string text2 = ThemeStore.JsonPath(name);
			try
			{
				Process.Start("explorer.exe", (!Directory.Exists(text)) ? ("/select,\"" + text2 + "\"") : ("\"" + text + "\""));
			}
			catch
			{
			}
		}

		private void DeleteSelectedTheme()
		{
			DeleteThemes(SelectedThemeNames(), quick: false);
		}

		private void DeleteThemes(List<string> names, bool quick)
		{
			if (names.Count == 0)
			{
				return;
			}
			bool flag = _app.Config.DisplayMode != "video" && names.Any((string n) => string.Equals(n, _app.Config.Theme, StringComparison.OrdinalIgnoreCase));
			string text = ((names.Count != 1) ? (F("{0} tema programdan kaldırılsın mı?", names.Count) + "\n\n• " + string.Join("\n• ", names.Take(10).Select(ThemeTitle)) + ((names.Count <= 10) ? string.Empty : "\n• …") + "\n\n" + T("Temanın dosyaları (resimler, video) geri dönüşüm kutusuna taşınır.")) : (F("\"{0}\" teması programdan kaldırılsın mı?", ThemeTitle(names[0])) + "\n\n" + T("Temanın dosyaları (resimler, video) geri dönüşüm kutusuna taşınır.")));
			if (flag)
			{
				text = text + "\n\n" + T("Bu tema şu an ekranda; kaldırılınca başka bir temaya geçilir.");
			}
			if ((!quick || flag) && Dialogs.Ask(this, T("Temayı kaldır"), text, new string[2]
			{
				T("Kaldır"),
				T("Vazgeç")
			}, null, out var _, 1) != 0)
			{
				return;
			}
			List<string> errors = new List<string>();
			foreach (string name in names)
			{
				_themeGrid.SetProgress(name, -1.0, T("Kaldırılıyor…"));
			}
			_themeGrid.Selected.Clear();
			int idx = 0;
			System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer
			{
				Interval = 260
			};
			timer.Tick += delegate
			{
				if (idx < names.Count)
				{
					string i = names[idx++];
					try
					{
						_app.DeleteTheme(i);
						_thumbCache.Remove(i);
						_themeCache.Remove(i);
						_themeGrid.FadeOut(i);
						if (IsFavoriteTheme(i))
						{
							Change(delegate(AppConfig c)
							{
								c.FavoriteThemes.RemoveAll((string f) => string.Equals(f, i, StringComparison.OrdinalIgnoreCase));
							});
						}
						return;
					}
					catch (Exception ex)
					{
						errors.Add(i + ": " + ex.Message);
						_themeGrid.SetProgress(i, 0.0, T("Kaldırılamadı"), failed: true);
						return;
					}
				}
				timer.Stop();
				timer.Dispose();
				FillThemes();
				if (errors.Count > 0)
				{
					Dialogs.Info(this, T("Kaldırılamayanlar"), string.Join("\n", errors));
				}
			};
			timer.Start();
		}

		private void OpenEditor(string theme, bool fromTray)
		{
			if (fromTray)
			{
				ShowWindow();
			}
			ThemeEditorForm themeEditorForm = new ThemeEditorForm(_app, theme);
			themeEditorForm.FormClosed += delegate
			{
				_themesDirty = true;
				_ovThemeName = null;
				_thumbCache.Clear();
				_themeCache.Clear();
				if (_page == 1)
				{
					FillThemes();
				}
			};
			themeEditorForm.Show(this);
		}

		private bool IsFavoriteTheme(string name)
		{
			return name != null && (_app.Config.FavoriteThemes ?? new List<string>()).Any((string f) => string.Equals(f, name, StringComparison.OrdinalIgnoreCase));
		}

		private void ToggleFavoriteTheme(string name)
		{
			if (string.IsNullOrEmpty(name) || name.StartsWith("\u0001"))
			{
				return;
			}
			bool fav = IsFavoriteTheme(name);
			Change(delegate(AppConfig n)
			{
				if (n.FavoriteThemes == null)
				{
					n.FavoriteThemes = new List<string>();
				}
				n.FavoriteThemes.RemoveAll((string f) => string.Equals(f, name, StringComparison.OrdinalIgnoreCase));
				if (!fav)
				{
					n.FavoriteThemes.Insert(0, name);
				}
			});
			CardGrid.Item item = _themeGrid.Find(name);
			if (item != null)
			{
				item.Star = !fav;
				_themeGrid.Invalidate();
			}
			if (_themeFilter.SelectedIndex == 1)
			{
				FillThemes();
			}
		}

		private static bool IsThemeFile(string f)
		{
			string text = (Path.GetExtension(f) ?? string.Empty).ToLowerInvariant();
			return text == ".turtheme" || text == ".json";
		}

		public void OpenFiles(IEnumerable<string> files)
		{
			List<string> source = files.Where((string f) => !string.IsNullOrWhiteSpace(f) && File.Exists(f)).ToList();
			List<string> list = source.Where(IsThemeFile).ToList();
			if (list.Count > 0)
			{
				ImportThemeFiles(list);
			}
			string text = source.LastOrDefault((string f) => !IsThemeFile(f) && VideoPlayer.IsSupported(f));
			if (text != null)
			{
				UseVideo(text);
			}
		}

		private void ImportThemeFiles(IList<string> files)
		{
			List<string> added = new List<string>();
			List<string> errors = new List<string>();
			List<string> notes = new List<string>();
			// R51: ayni adli (yerlesik olmayan) tema varsa sor: uzerine yaz / ikisini de tut / vazgec
			Dictionary<string, string> targets = new Dictionary<string, string>();
			List<string> chosen = new List<string>();
			foreach (string f0 in files)
			{
				string name = null;
				try
				{
					name = AppController.ImportName(f0);
				}
				catch
				{
				}
				if (name != null && ThemeStore.Exists(name) && !AppController.IsBuiltinTheme(name))
				{
					int num = Dialogs.Ask(this, T("Aynı adda tema var"), F("\"{0}\" adında bir tema zaten var. Ne yapılsın?", name), new string[3]
					{
						T("Üzerine yaz"),
						T("İkisini de tut"),
						T("Vazgeç")
					}, null, out var _, 1);
					if (num == 1)
					{
						targets[f0] = AppController.UniqueThemeName(name, targets.Values);
					}
					else if (num != 0)
					{
						continue;
					}
				}
				chosen.Add(f0);
			}
			files = chosen;
			if (files.Count == 0)
			{
				return;
			}
			foreach (string file in files)
			{
				_importing.Add(file);
			}
			if (_page != 1)
			{
				SelectPage(1);
			}
			else
			{
				FillThemes();
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				foreach (string file2 in files)
				{
					string text = null;
					try
					{
						string target;
						targets.TryGetValue(file2, out target);
						TurthemeImporter.Result result = _app.ImportTheme(file2, apply: false, target);
						lock (added)
						{
							added.Add(result.Name);
							foreach (string item in result.Notes.Distinct().Take(3))
							{
								notes.Add(result.Name + ": " + item);
							}
						}
					}
					catch (Exception ex)
					{
						Log.Write("Tema eklenemedi (" + file2 + "): " + ex);
						text = Path.GetFileName(file2) + ": " + ex.Message;
						lock (errors)
						{
							errors.Add(text);
						}
					}
					string ff = file2;
					string ee = text;
					try
					{
						BeginInvoke((Action)delegate
						{
							_importing.Remove(ff);
							if (ee != null)
							{
								_themeGrid.SetProgress("\u0001ekle:" + ff, 0.0, T("Eklenemedi"), failed: true);
								System.Windows.Forms.Timer t = new System.Windows.Forms.Timer
								{
									Interval = 3000
								};
								t.Tick += delegate
								{
									t.Stop();
									t.Dispose();
									_themeGrid.FadeOut("\u0001ekle:" + ff);
								};
								t.Start();
							}
						});
					}
					catch
					{
					}
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						ImportFinished(added, errors, notes);
					});
				}
				catch
				{
				}
			});
		}

		private void ImportFinished(List<string> added, List<string> errors, List<string> notes)
		{
			_themesDirty = true;
			foreach (string item in added)
			{
				_thumbCache.Remove(item);
				_themeCache.Remove(item);
			}
			if (_page == 1)
			{
				FillThemes();
				if (added.Count > 0)
				{
					_themeGrid.SelectOnly(added[added.Count - 1]);
					ShowSelectedTheme();
				}
			}
			string text = ((added.Count != 1 || errors.Count != 0) ? F("{0} tema eklendi.", added.Count) : F("\"{0}\" teması eklendi. Ekranda göstermek için \"Ekranda kullan\"a basın.", ThemeTitle(added[0])));
			if (errors.Count > 0)
			{
				string text2 = text;
				text = text2 + "\n\n" + T("Eklenemeyenler:") + "\n• " + string.Join("\n• ", errors.Take(8)) + ((errors.Count <= 8) ? string.Empty : "\n• …");
			}
			if (notes.Count > 0)
			{
				string text2 = text;
				text = text2 + "\n\n" + T("Notlar:") + "\n• " + string.Join("\n• ", notes.Take(6)) + ((notes.Count <= 6) ? string.Empty : "\n• …");
			}
			if (base.Visible)
			{
				Dialogs.Info(this, (added.Count <= 0) ? T("Tema eklenemedi") : T("Tema eklendi"), text);
				return;
			}
			Balloon(F("{0} tema eklendi.", added.Count), (added.Count <= 0) ? string.Empty : added[added.Count - 1], ShowWindow);
		}
	}
}
