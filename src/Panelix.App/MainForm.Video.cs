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
	// MainForm: Video sayfasi, ekrana yukleme durumu, ust katman (R57: 5 700 satirlik tek dosya sayfalara bolundu; davranis ayni)
	public partial class MainForm
	{
		private Panel BuildVideoPage()
		{
			Panel panel = new Panel();
			Header(panel, T("Video"), T("Bir video seçin; ekrana uygun hale getirilip yüklenir ve oynar."), Btn(T("Video seç"), PickVideo, "primary"));
			_xferCard = Ui.Put(panel, new Card(), 32, 104, 1080, 96);
			_xferThumb = Ui.Put(_xferCard, new PictureBox
			{
				SizeMode = PictureBoxSizeMode.Zoom,
				BackColor = Color.FromArgb(14, 19, 27)
			}, 16, 14, 112, 67);
			_xferTitle = Ui.Put(_xferCard, Ui.Lbl(string.Empty, UiStyle.F(15f, 2)), 144, 12, 500, 24);
			_xferPct = Ui.Put(_xferCard, Ui.Lbl(string.Empty, UiStyle.D(20f, 2), null, (!Lang.Rtl) ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft), 644, 10, 80, 28);
			_xferBar = Ui.Put(_xferCard, new ProgressLine(), 144, 42, 580, 8);
			_xferDetail = Ui.Put(_xferCard, Ui.Lbl(string.Empty, UiStyle.F(13f), "sub"), 144, 56, 580, 24);
			_xferCancel = Ui.Put(_xferCard, Btn(T("Yüklemeyi iptal et"), CancelTransferUi), 884, 28, 180, 40);
			_xferCard.Visible = false;
			_videoLeft = new Card
			{
				Kind = "back"
			};
			Panel drop = Ui.Put(_videoLeft, new Panel(), 0, 0, 752, 64);
			drop.Cursor = Cursors.Hand;
			drop.Click += delegate
			{
				PickVideo();
			};
			drop.Paint += delegate(object s, PaintEventArgs e)
			{
				Graphics graphics = e.Graphics;
				Ui.Smooth(graphics);
				graphics.Clear(UiStyle.Back);
				using (Pen pen = new Pen(UiStyle.Border, 2f)
				{
					DashStyle = DashStyle.Dash
				})
				{
					using (GraphicsPath path = Ui.Round(new RectangleF(1f, 1f, drop.Width - 2, drop.Height - 2), UiStyle.CardRadius))
					{
						graphics.DrawPath(pen, path);
					}
				}
				float x = ((!Lang.Rtl) ? 22 : (drop.Width - 22 - 26));
				Icons.Draw(graphics, "upload", new RectangleF(x, 19f, 26f, 26f), UiStyle.AccentLine, 2f);
				Ui.Text(graphics, T("Video dosyasını buraya sürükleyin ya da tıklayın. mp4, mov, mkv, avi, wmv ve gif açılır."), UiStyle.F(14f), UiStyle.Sub, new Rectangle((!Lang.Rtl) ? 62 : 16, 0, drop.Width - 80, drop.Height), center: false, vcenter: true, wrap: true);
			};
			_videoTabs = Ui.Put(_videoLeft, new Segmented
			{
				Items = new string[3]
				{
					T("Ekrandaki videolar"),
					T("Favoriler"),
					T("Videolarım")
				},
				Font = UiStyle.F(14f, 2)
			}, 0, 74, 480, 42);
			_videoTabs.SelectedIndex = _videoTab;
			_videoTabs.Changed += delegate
			{
				_videoTab = _videoTabs.SelectedIndex;
				_videoGrid.Selected.Clear();
				if (_videoTab == 0)
				{
					RefreshDeviceVideos(force: false);
				}
				FillVideos();
			};
			_videoHint = Ui.Put(_videoLeft, Ui.Lbl(VideoTabHint(), UiStyle.F(13f), "sub"), 2, 124, 748, 40);
			_videoRemove = Btn(T("Ekrandan sil"), RemoveSelectedVideos, "danger");
			_videoPlay = Btn(T("Ekranda oynat"), PlaySelectedVideo, "primary");
			Ui.Put(_videoLeft, _videoRemove, 632, 124, 120, 38);
			Ui.Put(_videoLeft, _videoPlay, 484, 124, 140, 38);
			_videoGrid = Ui.Put(_videoLeft, new CardGrid
			{
				CardW = 236,
				ImageH = 134,
				Contain = false
			}, 0, 174, 752, 300);
			_videoGrid.SelectionChanged += UpdateVideoActions;
			_videoGrid.Activated += delegate(CardGrid.Item it)
			{
				string text4 = PlayablePath(it);
				if (text4 != null)
				{
					UseVideo(text4);
				}
			};
			_videoGrid.StarClicked += delegate(CardGrid.Item it)
			{
				ToggleFavorite(it.Source ?? ((_videoTab != 1) ? null : it.Key));
			};
			_videoGrid.CancelClicked += delegate(CardGrid.Item it)
			{
				if (it.Key == "\u0001hazirlaniyor")
				{
					CancelTransferUi();
				}
			};
			_videoGrid.CancelText = T("Yüklemeyi iptal et");
			_videoGrid.DeleteClicked += delegate(CardGrid.Item it)
			{
				RemoveVideos(new List<CardGrid.Item> { it }, quick: true);
			};
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			ToolStripItem miPlay = contextMenuStrip.Items.Add(T("Ekranda oynat"), null, delegate
			{
				PlaySelectedVideo();
			});
			ToolStripItem miFav = contextMenuStrip.Items.Add(T("Favorilere ekle"), null, delegate
			{
				CardGrid.Item item3 = SelectedVideoItems().FirstOrDefault();
				if (item3 != null)
				{
					ToggleFavorite(item3.Source ?? ((_videoTab != 1) ? null : item3.Key));
				}
			});
			ToolStripItem miShow = contextMenuStrip.Items.Add(T("Dosyanın yerini göster"), null, delegate
			{
				CardGrid.Item item2 = SelectedVideoItems().FirstOrDefault();
				string text3 = ((item2 != null) ? PlayablePath(item2) : null);
				if (text3 != null)
				{
					try
					{
						Process.Start("explorer.exe", "/select,\"" + text3 + "\"");
					}
					catch
					{
					}
				}
			});
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			ToolStripItem miRemove = contextMenuStrip.Items.Add(T("Ekrandan sil"), null, delegate
			{
				RemoveSelectedVideos();
			});
			miRemove.Tag = "danger";
			contextMenuStrip.Opening += delegate(object s, CancelEventArgs e)
			{
				List<CardGrid.Item> list = SelectedVideoItems();
				if (list.Count == 0)
				{
					e.Cancel = true;
				}
				else
				{
					CardGrid.Item item = list[0];
					string text2 = item.Source ?? ((_videoTab != 1) ? null : item.Key);
					miPlay.Visible = list.Count == 1 && PlayablePath(item) != null;
					miShow.Visible = list.Count == 1 && PlayablePath(item) != null;
					miFav.Visible = list.Count == 1 && text2 != null;
					miFav.Text = ((text2 == null || !IsFavorite(text2)) ? T("Favorilere ekle") : T("Favorilerden çıkar"));
					miRemove.Text = ((_videoTab == 1) ? T("Favorilerden çıkar") : ((list.Count != 1) ? F("{0} videoyu ekrandan sil", list.Count) : T("Ekrandan sil")));
					miRemove.Visible = _videoTab != 2;
				}
			};
			contextMenuStrip.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			UiStyle.Menu(contextMenuStrip);
			_videoGrid.ContextMenuStrip = contextMenuStrip;
			UpdateVideoActions();
			_videoRight = new Card
			{
				Kind = "back"
			};
			Card parent = Ui.Put(_videoRight, new Card(), 0, 0, 312, 346);
			SectionTitle(parent, T("Videonun üstündeki tema"), 18, 14, 276);
			_overlayThumb = Ui.Put(parent, new PictureBox
			{
				SizeMode = PictureBoxSizeMode.Zoom,
				BackColor = Color.FromArgb(14, 19, 27)
			}, 18, 48, 276, 166);
			_overlayCombo = Ui.Put(parent, new KSelect
			{
				Font = UiStyle.F(15f),
				MaxDropDownItems = 14
			}, 18, 226, 276, 36);
			_overlayCombo.SelectedIndexChanged += delegate
			{
				if (!_videoUiBusy)
				{
					ThemeChoice themeChoice = _overlayCombo.SelectedItem as ThemeChoice;
					string text = ((_overlayCombo.SelectedIndex > 0 && themeChoice != null) ? themeChoice.File : string.Empty);
					_pendingOverlay = ((!(text == (_app.Config.VideoOverlayTheme ?? string.Empty))) ? text : null);
					UpdateOverlayPreview(force: true);
					UpdateOverlayButtons();
				}
			};
			_ovCancel = Ui.Put(parent, Btn(T("Vazgeç"), delegate
			{
				_pendingOverlay = null;
				SyncVideoUi();
				UpdateOverlayButtons();
			}), 18, 268, 130, 36);
			_ovApply = Ui.Put(parent, Btn(T("Uygula"), ApplyOverlayTheme, "primary"), 156, 268, 138, 36);
			Ui.Put(parent, Ui.Lbl(T("Sensörler bu temadan alınır. Uygulayana kadar ekran değişmez."), UiStyle.F(13f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 18, 308, 276, 36);
			UpdateOverlayButtons();
			Card parent2 = Ui.Put(_videoRight, new Card(), 0, 358, 312, 166);
			SectionTitle(parent2, T("Şu an"), 18, 14, 276);
			_videoNow = Ui.Put(parent2, Ui.Lbl(string.Empty, UiStyle.F(14f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 18, 44, 276, 64);
			_backToTheme = Ui.Put(parent2, Btn(T("Temaya dön"), delegate
			{
				SwitchMode("tema");
			}), 18, 112, 276, 40);
			panel.Controls.Add(_videoLeft);
			panel.Controls.Add(_videoRight);
			LayoutVideo(xfer: false);
			return panel;
		}

		private void LayoutVideo(bool xfer)
		{
			Control parent = _videoLeft.Parent;
			int num = ((!xfer) ? 104 : 212);
			Ui.Put(parent, _videoLeft, 32, num, 752, 860 - num - 16);
			_videoGrid.Height = _videoLeft.Height - 174;
			Ui.Put(parent, _videoRight, 800, num, 312, 528);
		}

		private void UpdateOverlayPreview(bool force = false)
		{
			if (_overlayThumb == null || _overlayThumb.IsDisposed || (!force && (DateTime.Now - _ovPrevAt).TotalSeconds < 2.0))
			{
				return;
			}
			_ovPrevAt = DateTime.Now;
			AppConfig config = _app.Config;
			string text = _pendingOverlay ?? config.VideoOverlayTheme ?? string.Empty;
			if (text != _ovThemeName)
			{
				_ovThemeName = text;
				Theme theme = ((!string.IsNullOrEmpty(text)) ? LoadThemeCached(text) : null);
				_ovTheme = ((theme != null) ? AppController.MakeOverlayTheme(theme) : null);
				_overlayPrevRenderer.ClearCache();
			}
			string videoFile = config.VideoFile;
			Bitmap bitmap = null;
			if (!string.IsNullOrEmpty(videoFile) && File.Exists(videoFile))
			{
				bitmap = VideoThumb(videoFile);
			}
			int num = ((_ovTheme == null) ? 800 : _ovTheme.Width);
			int num2 = ((_ovTheme == null) ? 480 : _ovTheme.Height);
			Bitmap image = new Bitmap(num, num2, PixelFormat.Format32bppArgb);
			try
			{
				using (Graphics graphics = Graphics.FromImage(image))
				{
					graphics.Clear(Color.FromArgb(14, 19, 27));
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					if (bitmap != null)
					{
						float num3 = Math.Max((float)num / (float)bitmap.Width, (float)num2 / (float)bitmap.Height);
						float num4 = (float)bitmap.Width * num3;
						float num5 = (float)bitmap.Height * num3;
						graphics.DrawImage(bitmap, ((float)num - num4) / 2f, ((float)num2 - num5) / 2f, num4, num5);
					}
					else
					{
						using (LinearGradientBrush brush = new LinearGradientBrush(new Rectangle(0, 0, num, num2), Color.FromArgb(34, 36, 42), Color.FromArgb(18, 19, 23), LinearGradientMode.Vertical))
						{
							graphics.FillRectangle(brush, 0, 0, num, num2);
						}
						Font font = UiStyle.F(Math.Max(24, num / 22), 2);
						string text2 = T("Video seçilmedi");
						Size size = TextRenderer.MeasureText(text2, font);
						Rectangle rectangle = new Rectangle(num - size.Width - 40, 16, size.Width + 24, size.Height + 12);
						using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(210, 0, 0, 0)))
						{
							using (GraphicsPath path = Ui.Round(rectangle, (float)rectangle.Height / 2f))
							{
								graphics.FillPath(brush2, path);
							}
						}
						TextRenderer.DrawText(graphics, text2, font, rectangle, Color.FromArgb(220, 220, 225), TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
					}
					if (_ovTheme != null)
					{
						using (Bitmap image2 = _overlayPrevRenderer.Render(_ovTheme, _app.Sensors.Current, null))
						{
							graphics.DrawImage(image2, 0, 0, num, num2);
						}
					}
					if (_pendingOverlay != null)
					{
						Font font2 = UiStyle.F(Math.Max(20, num / 34), 2);
						string text3 = T("Önizleme, henüz uygulanmadı");
						Size size2 = TextRenderer.MeasureText(text3, font2);
						Rectangle rectangle2 = new Rectangle(16, num2 - size2.Height - 28, size2.Width + 24, size2.Height + 12);
						using (SolidBrush brush3 = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
						{
							using (GraphicsPath path2 = Ui.Round(rectangle2, (float)rectangle2.Height / 2f))
							{
								graphics.FillPath(brush3, path2);
							}
						}
						TextRenderer.DrawText(graphics, text3, font2, rectangle2, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("Katman onizlemesi cizilemedi: " + ex.Message);
			}
			Image image3 = _overlayThumb.Image;
			_overlayThumb.Image = image;
			image3?.Dispose();
		}

		private void UpdateOverlayButtons()
		{
			if (_ovApply != null)
			{
				bool flag = _pendingOverlay != null;
				KButton ovApply = _ovApply;
				bool visible = flag;
				_ovCancel.Visible = visible;
				ovApply.Visible = visible;
			}
		}

		private void ApplyOverlayTheme()
		{
			if (_pendingOverlay == null)
			{
				return;
			}
			string v = _pendingOverlay;
			_pendingOverlay = null;
			Change(delegate(AppConfig n)
			{
				n.VideoOverlayTheme = v;
			});
			if (_app.Config.DisplayMode == "video")
			{
				if (string.IsNullOrEmpty(v))
				{
					_app.Display.RestartDeviceVideo();
				}
				else
				{
					_app.Display.Redraw();
				}
			}
			UpdateOverlayButtons();
			UpdateOverlayPreview(force: true);
		}

		private void PickVideo()
		{
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.InitialDirectory = AppPaths.MyVideos;
			openFileDialog.Title = T("Video seç");
			openFileDialog.Filter = T("Videolar") + " (*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.gif)|*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.gif|*.*|*.*";
			using (OpenFileDialog openFileDialog2 = openFileDialog)
			{
				if (openFileDialog2.ShowDialog(this) == DialogResult.OK)
				{
					UseVideo(openFileDialog2.FileName);
				}
			}
		}

		private void SyncVideoUi()
		{
			if (_overlayCombo == null)
			{
				return;
			}
			_videoUiBusy = true;
			try
			{
				AppConfig c = _app.Config;
				_overlayCombo.Items.Clear();
				_overlayCombo.Items.Add(T("Yok, yalnızca video"));
				foreach (string item in Theme.ListNames())
				{
					_overlayCombo.Items.Add(new ThemeChoice
					{
						File = item,
						Title = ThemeTitle(item)
					});
				}
				int num = ((!string.IsNullOrEmpty(c.VideoOverlayTheme)) ? _overlayCombo.Items.FindIndex((object o) => o is ThemeChoice && ((ThemeChoice)o).File == c.VideoOverlayTheme) : 0);
				_overlayCombo.SelectedIndex = ((num >= 0) ? num : 0);
				UpdateOverlayPreview(force: true);
				if (_modeSeg != null)
				{
					_modeSeg.SelectedIndex = ((c.DisplayMode == "video") ? 1 : 0);
				}
			}
			finally
			{
				_videoUiBusy = false;
			}
		}

		private Bitmap VideoThumb(string path)
		{
			lock (_videoThumbs)
			{
				if (_videoThumbs.TryGetValue(path, out var value))
				{
					return value;
				}
				if (_videoThumbPending.Contains(path))
				{
					return null;
				}
				_videoThumbPending.Add(path);
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				Bitmap value2 = StatusScreen.VideoThumb(path);
				lock (_videoThumbs)
				{
					_videoThumbs[path] = value2;
					_videoThumbPending.Remove(path);
				}
				try
				{
					if (base.IsHandleCreated && !base.IsDisposed)
					{
						BeginInvoke((Action)delegate
						{
							if (_page == 2)
							{
								FillVideos();
								UpdateOverlayPreview(force: true);
							}
							if (_page == 0)
							{
								UpdateModeCard();
							}
						});
					}
				}
				catch
				{
				}
			});
			return null;
		}

		private List<Bitmap> VideoLoopFrames(string path)
		{
			lock (_videoLoops)
			{
				if (_videoLoops.TryGetValue(path, out var value))
				{
					return value;
				}
				if (!_loopQueue.Contains(path))
				{
					_loopQueue.Enqueue(path);
				}
				if (_loopWorker)
				{
					return null;
				}
				_loopWorker = true;
			}
			Thread thread = new Thread((ThreadStart)delegate
			{
				while (true)
				{
					string text;
					lock (_videoLoops)
					{
						if (_loopQueue.Count == 0)
						{
							_loopWorker = false;
							break;
						}
						text = _loopQueue.Dequeue();
					}
					List<Bitmap> list = ((!File.Exists(text)) ? null : StatusScreen.VideoLoop(text));
					lock (_videoLoops)
					{
						_videoLoops[text] = list ?? new List<Bitmap>();
					}
				}
			});
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.BelowNormal;
			thread.Name = "Video dongusu";
			Thread thread2 = thread;
			thread2.Start();
			return null;
		}

		private void AnimateVideoThumbs()
		{
			if (_videoGrid == null || _page != 2 || !base.Visible || base.WindowState == FormWindowState.Minimized)
			{
				return;
			}
			_loopTick++;
			bool flag = false;
			foreach (CardGrid.Item item in _videoGrid.Items)
			{
				if (item.Source == null)
				{
					continue;
				}
				List<Bitmap> list = VideoLoopFrames(item.Source);
				if (list != null && list.Count != 0)
				{
					Bitmap bitmap = list[_loopTick % list.Count];
					if (!object.ReferenceEquals(item.Image, bitmap))
					{
						item.Image = bitmap;
						flag = true;
					}
				}
			}
			if (flag)
			{
				_videoGrid.Invalidate();
			}
		}

		private List<string> AskSpace(SpaceRequest req)
		{
			List<string> result = null;
			ManualResetEventSlim done = new ManualResetEventSlim(initialState: false);
			try
			{
				BeginInvoke((Action)delegate
				{
					try
					{
						if (!base.Visible || base.WindowState == FormWindowState.Minimized)
						{
							Balloon("Panelix", T("Ekranda yer az. Silinecek videoyu seçmeniz bekleniyor."), ShowWindow);
						}
						using (SpaceDialog spaceDialog = new SpaceDialog(req, (string p) => VideoThumb(p)))
						{
							spaceDialog.ShowDialog((!base.Visible) ? null : this);
							result = spaceDialog.Result;
						}
					}
					catch (Exception ex)
					{
						Log.Write("Yer secimi penceresi acilamadi: " + ex.Message);
						result = null;
					}
					finally
					{
						done.Set();
					}
					if (result == null)
					{
						BeginInvoke(new Action(CancelTransferUi));
					}
					else
					{
						BeginInvoke((Action)delegate
						{
							_deviceVideos = null;
							if (_page == 2)
							{
								RefreshDeviceVideos(force: true);
							}
						});
					}
				});
			}
			catch
			{
				return null;
			}
			while (!done.Wait(500))
			{
				if (base.IsDisposed)
				{
					return null;
				}
			}
			return result;
		}

		private static List<string> FolderVideos()
		{
			List<string> list = new List<string>();
			try
			{
				string[] array = new string[2]
				{
					AppPaths.BuiltinVideos,
					AppPaths.Videos
				};
				foreach (string text in array)
				{
					if (!Directory.Exists(text))
					{
						continue;
					}
					foreach (string item in Directory.GetFiles(text, "*", (text == AppPaths.Videos) ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly).OrderBy((string x) => x, StringComparer.CurrentCultureIgnoreCase))
					{
						if (VideoExts.Contains(Path.GetExtension(item).ToLowerInvariant()) && !list.Contains(item, StringComparer.OrdinalIgnoreCase))
						{
							list.Add(item);
						}
					}
				}
				return list;
			}
			catch
			{
				return list;
			}
		}

		private List<CardGrid.Item> SelectedVideoItems()
		{
			return (_videoGrid != null) ? _videoGrid.Items.Where((CardGrid.Item i) => _videoGrid.Selected.Contains(i.Key) && !Busy(i)).ToList() : new List<CardGrid.Item>();
		}

		private string PlayablePath(CardGrid.Item it)
		{
			string text = ((_videoTab < 1) ? it.Source : it.Key);
			return (string.IsNullOrEmpty(text) || !File.Exists(text)) ? null : text;
		}

		private bool IsFavorite(string path)
		{
			return path != null && (_app.Config.FavoriteVideos ?? new List<string>()).Any((string f) => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
		}

		private void ToggleFavorite(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return;
			}
			bool fav = IsFavorite(path);
			Change(delegate(AppConfig n)
			{
				if (n.FavoriteVideos == null)
				{
					n.FavoriteVideos = new List<string>();
				}
				n.FavoriteVideos.RemoveAll((string f) => string.Equals(f, path, StringComparison.OrdinalIgnoreCase));
				if (!fav)
				{
					n.FavoriteVideos.Insert(0, path);
				}
			});
			if (_deviceVideos != null)
			{
				foreach (DeviceVideoFile deviceVideo in _deviceVideos)
				{
					if (string.Equals(deviceVideo.Source, path, StringComparison.OrdinalIgnoreCase))
					{
						deviceVideo.Favorite = !fav;
					}
				}
			}
			FillVideos();
		}

		private void RefreshDeviceVideos(bool force)
		{
			StorageSnapshot lastStorage = _app.Display.LastStorage;
			if (!force && lastStorage != null && lastStorage.Error == null)
			{
				ApplyStorage(lastStorage);
			}
			else if (!force && _app.Display.StorageBusy)
			{
				_deviceLoading = true;
				_deviceError = null;
				FillVideos();
			}
			else if (!_app.Display.Connected)
			{
				_deviceError = T("Ekran bağlı değil; bağlanınca ekrandaki videolar burada görünür.");
				FillVideos();
			}
			else
			{
				_deviceLoading = true;
				_deviceError = null;
				FillVideos();
				_app.Display.RefreshStorage();
			}
		}

		private IEnumerable<string> CandidateVideoSources()
		{
			AppConfig config = _app.Config;
			List<string> list = new List<string>();
			list.AddRange(config.FavoriteVideos ?? new List<string>());
			list.AddRange(config.RecentVideos ?? new List<string>());
			if (!string.IsNullOrEmpty(config.VideoFile))
			{
				list.Add(config.VideoFile);
			}
			try
			{
				string[] directories = Directory.GetDirectories(AppPaths.Themes, "*.files", SearchOption.AllDirectories);
				foreach (string path in directories)
				{
					list.AddRange(Directory.GetFiles(path, "*.mp4"));
				}
				return list;
			}
			catch
			{
				return list;
			}
		}

		private void ApplyStorage(StorageSnapshot snap)
		{
			_deviceLoading = false;
			if (snap == null)
			{
				return;
			}
			_deviceError = ((snap.Error == null) ? null : (T("Ekran okunamadı:") + " " + snap.Error));
			if (snap.Error == null && snap.At > _removedAt)
			{
				_removingVideos.Clear();
			}
			if (snap.Error == null || _deviceVideos == null)
			{
				_deviceVideos = (from f in snap.Files
					where f.IsVideo && !_removingVideos.Contains(f.Path)
					select new DeviceVideoFile
					{
						Remote = f.Path,
						Name = f.Name,
						Bytes = Math.Max(0L, f.Size),
						OnSd = f.OnSd,
						Source = f.Source,
						Uploaded = f.Uploaded,
						Favorite = f.Favorite
					}).ToList();
			}
			foreach (KeyValuePair<string, KeyValuePair<DateTime, DeviceVideoFile>> kv in _justUploaded.ToList())
			{
				DeviceVideoFile deviceVideoFile = _deviceVideos.FirstOrDefault((DeviceVideoFile v) => v.Remote == kv.Key);
				if (deviceVideoFile != null)
				{
					if (deviceVideoFile.Source == null)
					{
						deviceVideoFile.Source = kv.Value.Value.Source;
					}
					_justUploaded.Remove(kv.Key);
				}
				else if (snap.Error == null && snap.At > kv.Value.Key.AddSeconds(20.0))
				{
					_justUploaded.Remove(kv.Key);
				}
				else
				{
					_deviceVideos.Add(kv.Value.Value);
				}
			}
			if (_page == 2)
			{
				FillVideos();
			}
		}

		private string VideoTabHint()
		{
			switch (_videoTab)
			{
			case 1:
				return T("Yıldızladığın videolar. Ekranda yoksa çift tıklayınca yüklenip oynar.");
			case 2:
				return T("Panelix klasöründeki Videolar klasörünün videoları. Klasöre koyduğun video burada görünür.");
			default:
				return T("Ekranın belleğine yüklenmiş videolar. Çift tıklayınca ekranda oynar; çöp kutusuyla ekrandan silinir.");
			}
		}

		private void UpdateVideoActions()
		{
			if (_videoGrid != null)
			{
				List<CardGrid.Item> list = SelectedVideoItems();
				bool flag = list.Count > 0;
				bool visible = list.Count == 1 && PlayablePath(list[0]) != null && (!(_app.Config.DisplayMode == "video") || !string.Equals(PlayablePath(list[0]), _app.Config.VideoFile, StringComparison.OrdinalIgnoreCase));
				_videoHint.Text = VideoTabHint();
				_videoHint.Visible = !flag;
				_videoRemove.Visible = flag && _videoTab != 2;
				_videoRemove.Text = ((_videoTab == 1) ? T("Favorilerden çıkar") : ((list.Count <= 1) ? T("Ekrandan sil") : F("{0} videoyu ekrandan sil", list.Count)));
				string text = ((_videoTab != 1) ? "danger" : "secondary");
				if (_videoRemove.Style != text)
				{
					_videoRemove.Style = text;
					_videoRemove.Invalidate();
				}
				int num = Math.Max(120, _videoRemove.PreferredWidth);
				Ui.Put(_videoLeft, _videoRemove, 752 - num, 124, num, 38);
				_videoPlay.Visible = visible;
				int num2 = Math.Max(120, _videoPlay.PreferredWidth);
				Ui.Put(_videoLeft, _videoPlay, 752 - num - 8 - num2, 124, num2, 38);
			}
		}

		private void PlaySelectedVideo()
		{
			List<CardGrid.Item> list = SelectedVideoItems();
			if (list.Count == 1)
			{
				string text = PlayablePath(list[0]);
				if (text != null)
				{
					UseVideo(text);
				}
			}
		}

		private void RemoveSelectedVideos()
		{
			RemoveVideos(SelectedVideoItems(), quick: false);
		}

		private void RemoveVideos(List<CardGrid.Item> sel, bool quick)
		{
			if (sel.Count == 0 || _videoTab == 2)
			{
				return;
			}
			if (_videoTab == 1)
			{
				foreach (CardGrid.Item item2 in sel)
				{
					if (IsFavorite(item2.Key))
					{
						ToggleFavorite(item2.Key);
					}
				}
				_videoGrid.Selected.Clear();
				FillVideos();
				return;
			}
			List<string> remotes = sel.Select((CardGrid.Item i) => i.Key).ToList();
			string curVideo = _app.Config.VideoFile ?? string.Empty;
			Func<CardGrid.Item, string> srcOf = (CardGrid.Item it) => (it.Source != null) ? it.Source : DeviceVideoIndex.Get(Path.GetFileName(it.Key))?.Source;
			bool flag = _app.Config.DisplayMode == "video" && (remotes.Contains(_app.Display.PlayingRemote ?? string.Empty) || sel.Any((CardGrid.Item i) => string.Equals(srcOf(i), curVideo, StringComparison.OrdinalIgnoreCase)));
			bool flag2 = _app.Config.DisplayMode != "video" && remotes.Contains(_app.Display.PlayingRemote ?? string.Empty);
			string text = ((sel.Count != 1) ? (F("{0} video ekrandan silinsin mi?", sel.Count) + "\n\n• " + string.Join("\n• ", from i in sel.Take(10)
				select i.Title) + ((sel.Count <= 10) ? string.Empty : "\n• …")) : F("\"{0}\" ekrandan silinsin mi?", sel[0].Title));
			text = text + "\n\n" + T("Bilgisayardaki asıl video dosyasına dokunulmaz; gerekirse yeniden yüklenir.");
			if (flag)
			{
				text = text + "\n\n" + T("Bu video şu an ekranda; silinince ekran temaya döner.");
			}
			if (flag2)
			{
				text = text + "\n\n" + T("Bu video seçili temanın videosu; silinince videosuz bir temaya geçilir.");
			}
			if ((!quick || flag || flag2) && Dialogs.Ask(this, T("Ekrandan sil"), text, new string[2]
			{
				T("Sil"),
				T("Vazgeç")
			}, null, out var _, 1) != 0)
			{
				return;
			}
			if (flag || flag2)
			{
				_app.FallbackToStillTheme("Video sayfasindan silindi");
				SyncVideoUi();
			}
			foreach (string item3 in remotes)
			{
				_videoGrid.SetProgress(item3, -1.0, T("Siliniyor…"));
			}
			_videoGrid.Selected.Clear();
			UpdateVideoActions();
			_app.Display.RunOnDevice(delegate(RevCDevice dev)
			{
				DeviceStorage deviceStorage = new DeviceStorage(dev);
				foreach (string r in remotes)
				{
					bool flag3 = true;
					try
					{
						deviceStorage.DeleteFile(r);
						DeviceVideoIndex.Remove(Path.GetFileName(r));
						Log.Write("Ekrandan silindi: " + r);
					}
					catch (Exception ex)
					{
						flag3 = false;
						Log.Write("Silinemedi: " + r + " " + ex.Message);
					}
					string rr = r;
					bool okk = flag3;
					string src = null;
					if (flag3)
					{
						CardGrid.Item item = sel.FirstOrDefault((CardGrid.Item x) => x.Key == r);
						if (item != null)
						{
							src = srcOf(item);
						}
					}
					try
					{
						BeginInvoke((Action)delegate
						{
							if (okk)
							{
								_removingVideos.Add(rr);
								_removedAt = DateTime.Now;
								_videoGrid.FadeOut(rr);
								if (_deviceVideos != null)
								{
									_deviceVideos.RemoveAll((DeviceVideoFile v) => v.Remote == rr);
								}
								_justUploaded.Remove(rr);
								if (src != null && IsFavorite(src))
								{
									ToggleFavorite(src);
								}
							}
							else
							{
								_videoGrid.SetProgress(rr, 0.0, T("Silinemedi"), failed: true);
							}
						});
					}
					catch
					{
					}
				}
				_app.Display.ForgetDeviceVideo();
			}, delegate
			{
				try
				{
					BeginInvoke((Action)delegate
					{
						System.Windows.Forms.Timer t = new System.Windows.Forms.Timer
						{
							Interval = 700
						};
						t.Tick += delegate
						{
							t.Stop();
							t.Dispose();
							RefreshDeviceVideos(force: true);
						};
						t.Start();
					});
				}
				catch
				{
				}
			}, flag || flag2);
		}

		private void NoteUploadedVideo()
		{
			string pr = _app.Display.PlayingRemote;
			string activeVideoPath = _app.ActiveVideoPath;
			if (pr == null || _deviceVideos == null)
			{
				return;
			}
			DeviceVideoFile deviceVideoFile = _deviceVideos.FirstOrDefault((DeviceVideoFile v) => v.Remote == pr);
			if (deviceVideoFile != null)
			{
				if (deviceVideoFile.Source == null && activeVideoPath != null)
				{
					deviceVideoFile.Source = activeVideoPath;
				}
				return;
			}
			long bytes = 0L;
			try
			{
				if (activeVideoPath != null && File.Exists(activeVideoPath))
				{
					bytes = new FileInfo(activeVideoPath).Length;
				}
			}
			catch
			{
			}
			DeviceVideoFile deviceVideoFile2 = new DeviceVideoFile();
			deviceVideoFile2.Remote = pr;
			deviceVideoFile2.Name = Path.GetFileName(pr);
			deviceVideoFile2.Bytes = bytes;
			deviceVideoFile2.Source = activeVideoPath;
			deviceVideoFile2.Uploaded = DateTime.UtcNow.Ticks;
			DeviceVideoFile deviceVideoFile3 = deviceVideoFile2;
			_deviceVideos.Add(deviceVideoFile3);
			_justUploaded[pr] = new KeyValuePair<DateTime, DeviceVideoFile>(DateTime.Now, deviceVideoFile3);
		}

		private CardGrid.Item PendingVideo()
		{
			DisplayService d = _app.Display;
			DisplayService.VideoPhases videoPhase = d.VideoPhase;
			bool flag = videoPhase == DisplayService.VideoPhases.Preparing || videoPhase == DisplayService.VideoPhases.Uploading || videoPhase == DisplayService.VideoPhases.Starting;
			bool flag2 = videoPhase == DisplayService.VideoPhases.Failed && DateTime.Now < _pendingFailUntil;
			if (!flag && !flag2)
			{
				return null;
			}
			string src = _app.ActiveVideoPath;
			if (src == null)
			{
				return null;
			}
			if (flag && _deviceVideos != null && _deviceVideos.Any((DeviceVideoFile v) => string.Equals(v.Source, src, StringComparison.OrdinalIgnoreCase) && v.Remote == d.PlayingRemote))
			{
				return null;
			}
			AppConfig config = _app.Config;
			string title = ((!(config.DisplayMode == "video")) ? F("{0} teması", ThemeTitle(config.Theme)) : Path.GetFileName(src));
			double num = ((videoPhase != DisplayService.VideoPhases.Starting) ? d.VideoProgress : (-1.0));
			string text;
			if (flag2)
			{
				text = T("Yüklenemedi");
			}
			else
			{
				switch (videoPhase)
				{
				case DisplayService.VideoPhases.Preparing:
					text = F("Hazırlanıyor {0}%", Math.Round(Math.Max(0.0, num) * 100.0));
					break;
				case DisplayService.VideoPhases.Uploading:
					text = F("Yükleniyor {0}%", Math.Round(Math.Max(0.0, num) * 100.0));
					break;
				default:
					text = T("Başlatılıyor…");
					break;
				}
			}
			string phase = text;
			CardGrid.Item item = new CardGrid.Item();
			item.Key = "\u0001hazirlaniyor";
			item.Title = title;
			item.Image = ((!File.Exists(src)) ? null : VideoThumb(src));
			item.Progress = ((!flag2) ? new double?(num) : new double?(0.0));
			item.Phase = phase;
			item.Failed = flag2;
			item.Cancelable = flag && videoPhase != DisplayService.VideoPhases.Starting;
			return item;
		}

		private void UpdatePendingVideo()
		{
			if (_videoGrid == null || _videoTab != 0)
			{
				return;
			}
			DisplayService display = _app.Display;
			if (display.VideoPhase == DisplayService.VideoPhases.Failed && _pendingSig != null && !_pendingSig.StartsWith("F"))
			{
				_pendingFailUntil = DateTime.Now.AddSeconds(3.0);
			}
			CardGrid.Item item = PendingVideo();
			string text = ((item != null) ? (((!item.Failed) ? "A" : "F") + item.Title + item.Cancelable) : null);
			if (text != _pendingSig)
			{
				bool flag = _pendingSig != null;
				_pendingSig = text;
				if (item == null && flag)
				{
					NoteUploadedVideo();
					FillVideos();
				}
				else
				{
					FillVideos();
				}
			}
			else if (item != null)
			{
				_videoGrid.SetProgress("\u0001hazirlaniyor", item.Progress, item.Phase, item.Failed);
			}
		}

		private void FillVideos()
		{
			if (_videoGrid == null)
			{
				return;
			}
			AppConfig config = _app.Config;
			string playingRemote = _app.Display.PlayingRemote;
			_videoGrid.Items.Clear();
			if (_videoTab == 0)
			{
				_videoGrid.Skeleton = ((_deviceVideos == null && (_deviceLoading || _app.Display.StorageBusy)) ? 3 : 0);
				if (_deviceLoading && _deviceVideos == null)
				{
					_videoGrid.EmptyText = string.Empty;
				}
				else if (_deviceError != null && _deviceVideos == null)
				{
					_videoGrid.EmptyText = _deviceError;
				}
				else
				{
					_videoGrid.EmptyText = T("Ekranda video yok. Bir video seçin; ekrana yüklenip burada görünür.");
				}
				CardGrid.Item item = PendingVideo();
				if (item != null)
				{
					_videoGrid.Items.Add(item);
				}
				string text = ((item == null) ? null : _app.ActiveVideoPath);
				foreach (DeviceVideoFile item2 in from v in _deviceVideos ?? new List<DeviceVideoFile>()
					orderby v.Remote == playingRemote descending, v.Uploaded descending
					select v)
				{
					if (!_removingVideos.Contains(item2.Remote) && (text == null || item2.Source == null || !string.Equals(item2.Source, text, StringComparison.OrdinalIgnoreCase)))
					{
						bool flag = item2.Source != null && File.Exists(item2.Source);
						string text2 = ((!item2.OnSd) ? T("İç bellek") : T("SD kart"));
						_videoGrid.Items.Add(new CardGrid.Item
						{
							Key = item2.Remote,
							Title = item2.Title,
							Source = ((!flag) ? null : item2.Source),
							Sub = F("{0:0.0} MB, {1}", (double)item2.Bytes / 1048576.0, text2) + ((!flag && item2.Source != null) ? (", " + T("bilgisayarda bulunamadı")) : string.Empty),
							Badge = ((!(item2.Remote == playingRemote)) ? null : T("Ekranda")),
							Star = ((item2.Source == null) ? null : new bool?(IsFavorite(item2.Source))),
							Deletable = true,
							Dim = !flag,
							Image = ((!flag) ? null : VideoThumb(item2.Source))
						});
					}
				}
			}
			else if (_videoTab == 2)
			{
				_videoGrid.Skeleton = 0;
				_videoGrid.EmptyText = T("Videos klasörüne koyduğunuz videolar burada görünür.");
				HashSet<string> hashSet = new HashSet<string>(from v in _deviceVideos ?? new List<DeviceVideoFile>()
					where v.Source != null
					select v.Source, StringComparer.OrdinalIgnoreCase);
				foreach (string item3 in FolderVideos())
				{
					long num = 0L;
					try
					{
						num = new FileInfo(item3).Length;
					}
					catch
					{
					}
					bool flag2 = config.DisplayMode == "video" && string.Equals(item3, config.VideoFile, StringComparison.OrdinalIgnoreCase);
					bool flag3 = item3.StartsWith(AppPaths.BuiltinVideos, StringComparison.OrdinalIgnoreCase);
					_videoGrid.Items.Add(new CardGrid.Item
					{
						Key = item3,
						Title = Path.GetFileNameWithoutExtension(item3),
						Source = item3,
						Star = IsFavorite(item3),
						Sub = F("{0:0.0} MB, {1}", (double)num / 1048576.0, (!flag3) ? ((!hashSet.Contains(item3)) ? T("ekrana yüklenecek") : T("ekranda kayıtlı")) : T("Panelix ile gelen")),
						Badge = ((!flag2) ? null : T("Ekranda")),
						Image = VideoThumb(item3)
					});
				}
			}
			else
			{
				_videoGrid.Skeleton = 0;
				_videoGrid.EmptyText = T("Henüz favori yok. Bir videonun yıldızına tıklayın.");
				HashSet<string> hashSet2 = new HashSet<string>(from v in _deviceVideos ?? new List<DeviceVideoFile>()
					where v.Source != null
					select v.Source, StringComparer.OrdinalIgnoreCase);
				foreach (string item4 in config.FavoriteVideos ?? new List<string>())
				{
					bool flag4 = File.Exists(item4);
					long num2 = 0L;
					try
					{
						if (flag4)
						{
							num2 = new FileInfo(item4).Length;
						}
					}
					catch
					{
					}
					bool flag5 = config.DisplayMode == "video" && string.Equals(item4, config.VideoFile, StringComparison.OrdinalIgnoreCase);
					_videoGrid.Items.Add(new CardGrid.Item
					{
						Key = item4,
						Title = Path.GetFileName(item4),
						Source = ((!flag4) ? null : item4),
						Star = true,
						Dim = !flag4,
						Sub = (flag4 ? F("{0:0.0} MB, {1}", (double)num2 / 1048576.0, (!hashSet2.Contains(item4)) ? T("ekrana yüklenecek") : T("ekranda kayıtlı")) : T("Bilgisayarda bulunamadı")),
						Badge = ((!flag5) ? null : T("Ekranda")),
						Image = ((!flag4) ? null : VideoThumb(item4))
					});
				}
			}
			_videoGrid.Selected.RemoveWhere((string k) => !_videoGrid.Items.Any((CardGrid.Item i) => i.Key == k));
			_videoGrid.Reflow();
			UpdateVideoActions();
		}

		private void CancelTransferUi()
		{
			_app.Display.CancelTransfer();
			if (_beforeChange != null)
			{
				_app.ApplyConfig(_beforeChange);
				_beforeChange = null;
				Log.Write("Kullanici yuklemeyi iptal etti; onceki secime donuldu.");
			}
			_cancelShownUntil = DateTime.Now.AddSeconds(6.0);
			SyncVideoUi();
			_themesDirty = true;
			if (_page == 1)
			{
				FillThemes();
			}
			if (_page == 2)
			{
				FillVideos();
			}
			RefreshUi();
		}

		private string PhaseText(DisplayService d)
		{
			switch (d.VideoPhase)
			{
			case DisplayService.VideoPhases.Preparing:
				return F("Video ekran için hazırlanıyor… %{0:0}", d.VideoProgress * 100.0);
			case DisplayService.VideoPhases.Uploading:
				return F("Ekrana yükleniyor… %{0:0}", d.VideoProgress * 100.0);
			case DisplayService.VideoPhases.Starting:
				return T("Video başlatılıyor…");
			case DisplayService.VideoPhases.Playing:
				return F("{0} oynuyor.", Path.GetFileName(_app.Config.VideoFile ?? string.Empty));
			case DisplayService.VideoPhases.Failed:
				return (d.PlayingRemote == null) ? T("Video ekrana yüklenemedi; bilgisayardan gösteriliyor.") : T("Video ekrana yüklenemedi; ekranda önceki video oynuyor.");
			default:
				return null;
			}
		}

		private void ShowProgress(string title, string firstText, AppConfig before = null)
		{
			Action onCancel = null;
			if (before != null)
			{
				_beforeChange = before;
				onCancel = CancelTransferUi;
			}
			DisplayService d = _app.Display;
			long c0 = d.ShownCounter;
			DateTime t0 = DateTime.Now;
			ProgressPopup.Run(this, title, delegate
			{
				double totalSeconds = (DateTime.Now - t0).TotalSeconds;
				if (!d.Connected)
				{
					return (!(totalSeconds > 1.5)) ? ProgressPopup.State.Busy(T("Ekran bekleniyor…")) : ProgressPopup.State.Ok(T("Ekran şu an bağlı değil; bağlanınca gösterilecek."));
				}
				if (_app.DeviceVideoWanted)
				{
					switch (d.VideoPhase)
					{
					case DisplayService.VideoPhases.Playing:
						if (d.ShownCounter > c0 || totalSeconds > 2.0)
						{
							return ProgressPopup.State.Ok(T("Video ekranda oynuyor."));
						}
						break;
					case DisplayService.VideoPhases.Failed:
						if (totalSeconds > 1.0)
						{
							return ProgressPopup.State.Fail(PhaseText(d));
						}
						break;
					case DisplayService.VideoPhases.Preparing:
					case DisplayService.VideoPhases.Uploading:
						return ProgressPopup.State.Busy(PhaseText(d), d.VideoProgress);
					case DisplayService.VideoPhases.Starting:
						return ProgressPopup.State.Busy(PhaseText(d));
					}
					return ProgressPopup.State.Busy(firstText);
				}
				return (d.ShownCounter > c0) ? ProgressPopup.State.Ok(T("Ekranda.")) : ProgressPopup.State.Busy(firstText);
			}, 180, onCancel);
		}

		private void UseVideo(string f)
		{
			AppConfig before = _app.Config.Clone();
			_app.PlayVideo(f);
			SyncVideoUi();
			ShowProgress(T("Video açılıyor"), Path.GetFileName(f), before);
		}
	}
}
