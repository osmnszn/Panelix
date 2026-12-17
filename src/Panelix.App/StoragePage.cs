using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Panelix.Display;

namespace Panelix.App
{
	public sealed class StoragePage : Panel
	{
		private sealed class UsageBar : Control, IThemed
		{
			private long _total = -1L;

			private long _used;

			private long _free;

			private long _files = -1L;

			public UsageBar()
			{
				SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			}

			public void Restyle()
			{
				Invalidate();
			}

			public void Set(long totalMb, long usedMb, long freeMb, long filesMb = -1L)
			{
				_total = totalMb;
				_used = usedMb;
				_free = freeMb;
				_files = filesMb;
				Invalidate();
			}

			protected override void OnPaint(PaintEventArgs e)
			{
				Graphics graphics = e.Graphics;
				graphics.Clear(UiStyle.InheritBack(this));
				Ui.Smooth(graphics);
				double num = 0.0;
				string s = "—";
				string s2 = T("Ekran bağlanınca okunur.");
				if (_total == 0)
				{
					s2 = T("Algılanmadı");
				}
				else if (_total > 0)
				{
					num = Math.Max(0.0, Math.Min(1.0, (double)_used / (double)_total));
					s = Gb(_used) + " / " + Gb(_total);
					s2 = F("{0} boş.", Gb(_free));
					if (_files >= 0)
					{
						long kb = Math.Max(0L, _used - _files);
						s2 = F("{0} boş. Dosyalar {1}, ekranın kendi kullandığı alan {2}.", Gb(_free), Gb(_files), Gb(kb));
					}
				}
				Ui.Text(graphics, s, UiStyle.D(20f, 2), UiStyle.Fore, new Rectangle(0, -2, base.Width, 28), center: false, vcenter: true, wrap: false, alignEnd: true);
				RectangleF r = new RectangleF(0f, 32f, base.Width, 12f);
				Ui.Fill(graphics, (!UiStyle.Dark) ? UiStyle.Border : UiStyle.Back, r, 6f);
				if (num > 0.0)
				{
					float num2 = (float)((double)r.Width * num);
					Ui.Fill(graphics, (!(num > 0.9)) ? UiStyle.Ok : UiStyle.Bad, new RectangleF((!Ui.Rtl) ? 0f : (r.Right - num2), r.Y, num2, r.Height), 6f);
					if (_files > 0 && _total > 0)
					{
						float num3 = Math.Max(2f, (float)((double)r.Width * Math.Min(1.0, (double)_files / (double)_total)));
						Ui.Fill(graphics, UiStyle.Accent, new RectangleF((!Ui.Rtl) ? 0f : (r.Right - num3), r.Y, num3, r.Height), 6f);
					}
				}
				Ui.Text(graphics, s2, UiStyle.F(13f), UiStyle.Sub, new Rectangle(0, 48, base.Width, 30), center: false, vcenter: false, wrap: true);
			}
		}

		private readonly AppController _app;

		private readonly UsageBar _flashBar;

		private readonly Label _status;

		private readonly Label _sdState;

		private readonly Label _sdNote;

		private readonly ListView _files;

		private readonly Label _empty;

		private readonly KButton _refresh;

		private readonly KButton _delete;

		private readonly KButton _format;

		private readonly KButton _upload;

		private bool _sdPresent;

		private bool _busy;

		private StorageSnapshot _lastSnap;

		public StoragePage(AppController app)
		{
			_app = app;
			int num = 1144;
			int num2 = 860;
			Ui.Put(this, Ui.Lbl(T("Ekranın depolaması"), UiStyle.D(30f)), 32, 24, 560, 40);
			_status = Ui.Put(this, Ui.Lbl(T("Ekranın içindeki dosyalar."), UiStyle.F(15f), "sub"), 32, 64, 560, 24);
			_upload = new KButton(T("Video yükle"), "primary");
			_upload.Click += delegate
			{
				UploadVideo();
			};
			_refresh = new KButton(T("Yenile"));
			_refresh.Click += delegate
			{
				Refresh_();
			};
			int num3 = num - 32;
			KButton[] array = new KButton[2] { _upload, _refresh };
			foreach (KButton kButton in array)
			{
				int num4 = Math.Max(110, kButton.PreferredWidth);
				num3 -= num4;
				Ui.Put(this, kButton, num3, 34, num4, 40);
				num3 -= 8;
			}
			int num5 = (num - 64 - 16) / 2;
			Card parent = Ui.Put(this, new Card(), 32, 104, num5, 132);
			Ui.Put(parent, Ui.Lbl(T("İç bellek"), UiStyle.F(17f, 2)), 18, 14, num5 - 36, 26);
			_flashBar = Ui.Put(parent, new UsageBar(), 18, 44, num5 - 36, 76);
			Card parent2 = Ui.Put(this, new Card(), 32 + num5 + 16, 104, num5, 132);
			Ui.Put(parent2, Ui.Lbl(T("SD kart"), UiStyle.F(17f, 2)), 18, 14, num5 - 140, 26);
			_sdState = Ui.Put(parent2, Ui.Lbl(string.Empty, UiStyle.F(15f, 2), "sub", (!Lang.Rtl) ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft), num5 - 160, 14, 142, 26);
			_sdNote = Ui.Put(parent2, Ui.Lbl(T("Ekran SD kartı görmüyor. Kart tek bölüm, FAT32 olmalı; bilgisayara takıp buradan biçimlendirebilirsiniz."), UiStyle.F(13f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 18, 44, num5 - 36, 40);
			_format = Ui.Put(parent2, new KButton(T("SD kartı biçimlendir")), 18, 86, 200, 36);
			_format.Click += delegate
			{
				using (SdFormatDialog sdFormatDialog = new SdFormatDialog())
				{
					sdFormatDialog.ShowDialog(FindForm());
				}
			};
			Card parent3 = Ui.Put(this, new Card(), 32, 252, num - 64, num2 - 252 - 20);
			Ui.Put(parent3, Ui.Lbl(T("Dosyalar"), UiStyle.F(17f, 2)), 18, 14, 300, 26);
			_delete = Ui.Put(parent3, new KButton(T("Seçilenleri sil"), "danger"), num - 64 - 18 - 200, 8, 200, 38);
			_delete.Click += delegate
			{
				DeleteSelected();
			};
			_files = Ui.Put(parent3, new ListView
			{
				View = View.Details,
				FullRowSelect = true,
				MultiSelect = true,
				HideSelection = false,
				Font = UiStyle.F(14f),
				RightToLeftLayout = Lang.Rtl,
				RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No)
			}, 12, 56, num - 64 - 24, num2 - 252 - 20 - 56 - 46);
			_empty = Ui.Put(parent3, Ui.Lbl(string.Empty, UiStyle.F(15f), "sub", ContentAlignment.MiddleCenter), 12, 120, num - 64 - 24, 60);
			_empty.Visible = false;
			_files.Columns.Add(T("Dosya"), 400);
			_files.Columns.Add(T("Yer"), 180);
			_files.Columns.Add(T("Boyut"), 110, HorizontalAlignment.Right);
			_files.Columns.Add(T("Yükleyen"), 150);
			_files.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Delete)
				{
					DeleteSelected();
				}
			};
			_files.SelectedIndexChanged += delegate
			{
				UpdateDeleteText();
			};
			Ui.Put(parent3, Ui.Lbl(T("\"ep_\" ile başlayan dosyaları Panelix yükledi; silinirse gerektiğinde yeniden yüklenir. Ekranın sistem dosyalarına dokunulmaz."), UiStyle.F(13f), "sub"), 18, num2 - 252 - 20 - 40, num - 64 - 36, 32);
			base.VisibleChanged += delegate
			{
				if (base.Visible)
				{
					StorageSnapshot lastStorage = _app.Display.LastStorage;
					if (lastStorage != null && lastStorage.Error == null)
					{
						Show(lastStorage);
					}
					else if (!_app.Display.StorageBusy)
					{
						Refresh_();
					}
				}
			};
			_app.Display.StorageChanged += OnStorageChanged;
			base.Disposed += delegate
			{
				_app.Display.StorageChanged -= OnStorageChanged;
			};
			UpdateDeleteText();
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private static string F(string s, params object[] a)
		{
			return Lang.F(s, a);
		}

		private void UpdateDeleteText()
		{
			int num = _files.SelectedItems.Cast<ListViewItem>().Count((ListViewItem i) => i.Tag is string);
			_delete.Text = ((num <= 0) ? T("Seçilenleri sil") : F("Seçilenleri sil ({0})", num));
			_delete.Enabled = num > 0 && !_busy;
		}

		private void SetBusy(bool busy, string text)
		{
			_busy = busy;
			_refresh.Enabled = !busy;
			UpdateDeleteText();
			if (text != null)
			{
				_status.Text = text;
			}
		}

		private void Refresh_()
		{
			Refresh_(0);
		}

		private void Refresh_(int delayMs)
		{
			_refresh.Enabled = false;
			_refresh.Text = T("Okunuyor…");
			_status.Text = T("Ekran okunuyor…");
			_app.Display.RefreshStorage(delayMs);
		}

		private void OnStorageChanged()
		{
			BeginInvokeSafe(delegate
			{
				_refresh.Enabled = !_busy;
				_refresh.Text = T("Yenile");
				Show(_app.Display.LastStorage);
			});
		}

		private void Show(StorageSnapshot snap)
		{
			if (snap == null)
			{
				return;
			}
			_lastSnap = snap;
			DeviceStorage.StorageInfo info = snap.Info;
			string text = ((!(snap.At == DateTime.MinValue)) ? snap.At.ToString("HH:mm") : string.Empty);
			_status.Text = ((snap.Error == null) ? F("Ekranın içindeki dosyalar. Son okuma {0}.", text) : ((snap.Files.Count <= 0) ? (T("Okunamadı:") + " " + T(snap.Error)) : F("Son okuma başarısız oldu ({0}); {1} tarihli bilgiler gösteriliyor.", T(snap.Error), text)));
			_status.ForeColor = ((snap.Error == null) ? UiStyle.Sub : UiStyle.WarnFore);
			if (info != null && info.Valid)
			{
				_flashBar.Set(info.FlashTotal, info.FlashUsed, info.FlashFree, snap.FilesBytes(sd: false) / 1024);
				// R17: iç bellek %85'ten doluysa eski videoları silmeyi öner (kendiliğinden hiçbir şey silinmez)
				if (snap.Error == null && info.FlashTotal > 0 && info.FlashUsed * 100 > info.FlashTotal * 85)
				{
					_status.Text = _status.Text + " " + T("İç bellek %85'ten dolu; ekran yavaşlayabilir. Kullanmadığınız eski videoları seçip silmeniz önerilir.");
					_status.ForeColor = UiStyle.WarnFore;
				}
				bool flag = info.SdTotal <= 0;
				_sdPresent = !flag;
				_sdState.Text = ((!flag) ? F("{0} / {1}", Gb(info.SdUsed), Gb(info.SdTotal)) : T("Görünmüyor"));
				_sdState.ForeColor = ((!flag) ? UiStyle.Ok : UiStyle.Bad);
				_sdNote.Text = ((!flag) ? F("{0} boş.", Gb(info.SdFree)) : T("Ekran SD kartı görmüyor. Kart tek bölüm, FAT32 olmalı; bilgisayara takıp buradan biçimlendirebilirsiniz."));
			}
			HashSet<string> hashSet = new HashSet<string>(from ListViewItem i in _files.SelectedItems
				select i.Tag as string into x
				where x != null
				select x);
			_files.BeginUpdate();
			_files.Items.Clear();
			foreach (DeviceFileEntry file in snap.Files)
			{
				string text2 = ((!file.OnSd) ? T("İç bellek") : T("SD kart")) + ", " + ((!file.IsVideo) ? T("resim") : T("video"));
				string text3 = ((!file.Ours) ? T("Başka uygulama") : "Panelix");
				string text4 = ((!file.Ours || file.Source == null) ? file.Name : (Path.GetFileName(file.Source) + "  (" + file.Name + ")"));
				ListViewItem listViewItem = new ListViewItem(new string[4]
				{
					text4,
					text2,
					(file.Size < 0) ? "?" : FormatSize(file.Size),
					text3
				});
				listViewItem.Tag = file.Path;
				ListViewItem listViewItem2 = listViewItem;
				if (!file.Ours)
				{
					listViewItem2.ForeColor = UiStyle.WarnFore;
				}
				if (hashSet.Contains(file.Path))
				{
					listViewItem2.Selected = true;
				}
				_files.Items.Add(listViewItem2);
			}
			_empty.Text = ((snap.Error == null) ? T("Ekranda dosya yok. Video yükleyince burada görünür.") : T("Ekran bağlanınca dosyaları burada görünür."));
			_empty.Visible = snap.Files.Count == 0;
			if (_empty.Visible)
			{
				_empty.BringToFront();
			}
			_files.EndUpdate();
			UpdateDeleteText();
		}

		private static string Gb(long kb)
		{
			if (kb >= 1048576)
			{
				return ((double)kb / 1048576.0).ToString("0.0") + " GB";
			}
			if (kb >= 1024)
			{
				return ((double)kb / 1024.0).ToString("0.0") + " MB";
			}
			return kb + " KB";
		}

		private static string FormatSize(long b)
		{
			if (b >= 1048576)
			{
				return ((double)b / 1048576.0).ToString("0.0") + " MB";
			}
			if (b >= 1024)
			{
				return ((double)b / 1024.0).ToString("0") + " KB";
			}
			return b + " B";
		}

		private void DeleteSelected()
		{
			if (_busy)
			{
				return;
			}
			List<string> paths = (from ListViewItem i in _files.SelectedItems
				select i.Tag as string into p
				where p != null
				select p).ToList();
			if (paths.Count == 0)
			{
				return;
			}
			string text = ((paths.Count != 1) ? (F("{0} dosya ekrandan silinsin mi?", paths.Count) + "\n\n• " + string.Join("\n• ", paths.Take(10))) : F("\"{0}\" ekrandan silinsin mi?", paths[0]));
			int num = paths.Count((string p) => !Path.GetFileName(p).StartsWith("ep_"));
			if (num > 0)
			{
				text = text + "\n\n" + F("Dikkat: {0} dosyayı Panelix yüklemedi (ekranın üretici uygulaması ya da fabrika dosyası olabilir). Silinirse geri getirilemez.", num);
			}
			if (Dialogs.Ask(FindForm(), T("Ekrandan sil"), text + "\n\n" + T("Bu işlem geri alınamaz."), new string[2]
			{
				T("Sil"),
				T("Vazgeç")
			}, null, out var _, 1) != 0)
			{
				return;
			}
			List<string> list = ((_lastSnap != null) ? (from f in _lastSnap.Files
				where f.IsVideo
				select f.Path).ToList() : new List<string>());
			bool flag = paths.Contains(_app.Display.PlayingRemote ?? string.Empty) || (_app.Config.DisplayMode == "video" && list.Count > 0 && list.All(paths.Contains));
			if (flag)
			{
				_app.FallbackToStillTheme("Depolama sayfasindan silindi");
			}
			SetBusy(busy: true, T("Siliniyor…"));
			foreach (ListViewItem item in _files.Items)
			{
				if (paths.Contains(item.Tag as string))
				{
					item.ForeColor = UiStyle.Sub;
					if (item.SubItems.Count > 3)
					{
						item.SubItems[3].Text = T("Siliniyor…");
					}
				}
			}
			List<string> results = new List<string>();
			_app.Display.RunOnDevice(delegate(RevCDevice dev)
			{
				DeviceStorage deviceStorage = new DeviceStorage(dev);
				foreach (string item2 in paths)
				{
					if (!DeviceStorage.IsMediaFile(item2))
					{
						results.Add(item2 + ": atlandi (medya klasoru degil)");
					}
					else
					{
						string text2 = deviceStorage.DeleteFile(item2);
						if (string.IsNullOrEmpty(text2) || text2.IndexOf("success", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							DeviceVideoIndex.Remove(Path.GetFileName(item2));
						}
						results.Add(item2 + ": " + ((!string.IsNullOrEmpty(text2)) ? text2 : "tamam"));
						string pp = item2;
						BeginInvokeSafe(delegate
						{
							foreach (ListViewItem item3 in _files.Items)
							{
								if (item3.Tag as string== pp)
								{
									_files.Items.Remove(item3);
									break;
								}
							}
						});
					}
				}
				_app.Display.ForgetDeviceVideo();
			}, delegate(Exception err)
			{
				BeginInvokeSafe(delegate
				{
					SetBusy(busy: false, (err == null) ? null : (T("Silinemedi:") + " " + err.Message));
					Log.Write("Ekrandan silme: " + string.Join(" | ", results));
					_busy = false;
					Refresh_(700);
				});
			}, flag);
		}

		private void UploadVideo()
		{
			if (_busy)
			{
				return;
			}
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.Title = T("Ekrana yüklenecek video");
			openFileDialog.Filter = T("Videolar") + " (*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.gif)|*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.gif|*.*|*.*";
			string file;
			using (OpenFileDialog openFileDialog2 = openFileDialog)
			{
				if (openFileDialog2.ShowDialog(FindForm()) != DialogResult.OK)
				{
					return;
				}
				file = openFileDialog2.FileName;
			}
			string dir = "/root/video/";
			if (_sdPresent)
			{
				bool isChecked;
				int num = Dialogs.Ask(FindForm(), T("Nereye yüklensin?"), Path.GetFileName(file), new string[3]
				{
					T("İç bellek"),
					T("SD kart"),
					T("Vazgeç")
				}, null, out isChecked);
				if (num < 0)
				{
					return;
				}
				switch (num)
				{
				case 2:
					return;
				case 1:
					dir = "/mnt/SDCARD/video/";
					break;
				}
			}
			DeviceVideoPrep prep = DeviceVideoCache.Prepare(new DeviceVideoJob
			{
				Source = file,
				Rotate = 0
			});
			double upProg = 0.0;
			bool uploading = false;
			bool finished = false;
			string error = null;
			SetBusy(busy: true, T("Video hazırlanıyor…"));
			ProgressPopup.Run(FindForm(), T("Ekrana video yükleniyor"), delegate
			{
				if (error != null)
				{
					return ProgressPopup.State.Fail(error);
				}
				if (finished)
				{
					return ProgressPopup.State.Ok(F("Yüklendi: {0}", Path.GetFileName(file)));
				}
				if (prep.Error != null)
				{
					error = T("Video çevrilemedi:") + " " + prep.Error;
					BeginInvokeSafe(delegate
					{
						SetBusy(busy: false, error);
					});
					return ProgressPopup.State.Fail(error);
				}
				if (!prep.Ready)
				{
					return ProgressPopup.State.Busy(F("Video ekran için hazırlanıyor… %{0:0}", prep.Progress * 100.0), prep.Progress);
				}
				if (!uploading)
				{
					uploading = true;
					string remote = dir + "ep_" + prep.Key + ".mp4";
					_app.Display.RunOnDevice(delegate(RevCDevice dev)
					{
						if (!_app.Display.UploadFileForUser(dev, prep.LocalPath, remote, delegate(double v)
						{
							upProg = v;
						}))
						{
							throw new Exception(T("Ekran dosyayı kabul etmedi."));
						}
						DeviceVideoIndex.Record("ep_" + prep.Key + ".mp4", file);
					}, delegate(Exception err)
					{
						BeginInvokeSafe(delegate
						{
							if (err != null)
							{
								error = T("Yüklenemedi:") + " " + err.Message;
							}
							else
							{
								finished = true;
							}
							SetBusy(busy: false, (err == null) ? null : error);
							Refresh_();
						});
					});
				}
				return ProgressPopup.State.Busy(F("Ekrana yükleniyor… %{0:0}", upProg * 100.0), upProg);
			}, 600, delegate
			{
				_app.Display.CancelTransfer();
				finished = true;
				BeginInvokeSafe(delegate
				{
					SetBusy(busy: false, T("Yükleme iptal edildi."));
				});
			});
		}

		private void BeginInvokeSafe(Action a)
		{
			try
			{
				if (base.IsHandleCreated && !base.IsDisposed)
				{
					BeginInvoke(a);
				}
			}
			catch
			{
			}
		}
	}
}
