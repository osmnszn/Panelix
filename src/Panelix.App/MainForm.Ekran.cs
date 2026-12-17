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
	// MainForm: Ekran sayfasi, onizleme, uyari seridi, saniyelik arayuz guncellemesi (R57: 5 700 satirlik tek dosya sayfalara bolundu; davranis ayni)
	public partial class MainForm
	{
		private Panel BuildScreenPage()
		{
			Panel panel = new Panel();
			_pauseBtn = Btn((!_app.Display.Paused) ? T("Ekranı kapat") : T("Ekranı aç"), TogglePause);
			_screenSub = Header(panel, T("Ekranda şu an"), string.Empty, Btn(T("Tema değiştir"), delegate
			{
				SelectPage(1);
			}, "primary"), _pauseBtn);
			_warnCard = Ui.Put(panel, new Card
			{
				Kind = "warn"
			}, 32, 100, 1080, 48);
			_warnText = Ui.Put(_warnCard, Ui.Lbl(string.Empty, UiStyle.F(14f, 1), "warn"), 16, 0, 840, 48);
			_warnAction = Ui.Put(_warnCard, Btn(string.Empty, delegate
			{
				if (_warnHandler != null)
				{
					_warnHandler();
				}
			}, "primary"), 868, 6, 200, 36);
			_warnCard.Visible = false;
			_preview = new Bezel();
			_chipMode = new Chip
			{
				Dot = true,
				Tone = "ok"
			};
			_chipOrient = new Chip();
			_chipRate = new Chip();
			_screenLinks = new Panel();
			_modeCard = new Card();
			SectionTitle(_modeCard, T("Ne gösterilsin?"), 18, 14, 276);
			_modeSeg = Ui.Put(_modeCard, new Segmented
			{
				Items = new string[2]
				{
					T("Tema"),
					T("Video")
				}
			}, 18, 46, 276, 44);
			_modeSeg.Changed += delegate
			{
				SwitchMode((_modeSeg.SelectedIndex != 1) ? "tema" : "video");
			};
			_modeThumb = Ui.Put(_modeCard, new PictureBox
			{
				SizeMode = PictureBoxSizeMode.Zoom,
				BackColor = Color.FromArgb(14, 19, 27)
			}, 18, 104, 96, 58);
			_modeName = Ui.Put(_modeCard, Ui.Lbl(string.Empty, UiStyle.F(15f, 2)), 126, 106, 168, 24);
			_modeDesc = Ui.Put(_modeCard, Ui.Lbl(string.Empty, UiStyle.F(13f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 126, 130, 168, 36);
			_brightCard = new Card();
			Ui.Put(_brightCard, Ui.Lbl(T("Parlaklık"), UiStyle.F(17f, 2)), 18, 14, 180, 26);
			_brightVal = Ui.Put(_brightCard, Ui.Lbl(string.Empty, UiStyle.D(20f, 2), null, (!Lang.Rtl) ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft), 200, 12, 94, 30);
			_bright = Ui.Put(_brightCard, new Slider
			{
				Value = _app.Config.Brightness
			}, 14, 48, 284, 28);
			_brightVal.Text = _app.Config.Brightness + "%";
			_bright.Changed += delegate
			{
				_brightVal.Text = _bright.Value + "%";
				_app.Display.SetBrightness(_bright.Value);
			};
			_bright.Committed += delegate
			{
				Change(delegate(AppConfig n)
				{
					n.Brightness = _bright.Value;
				});
			};
			_liveCard = new Card();
			SectionTitle(_liveCard, T("Canlı değerler"), 18, 14, 276);
			string[] array = new string[4]
			{
				T("İşlemci"),
				T("Ekran kartı"),
				T("Bellek"),
				T("SSD")
			};
			_liveNames = new Label[4];
			_liveVals = new Label[4];
			for (int i = 0; i < 4; i++)
			{
				_liveNames[i] = Ui.Put(_liveCard, Ui.Lbl(array[i], UiStyle.F(15f), "sub"), 18, 48 + i * 30, 170, 26);
				_liveVals[i] = Ui.Put(_liveCard, Ui.Lbl("—", UiStyle.D(18f, 2), null, (!Lang.Rtl) ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft), 188, 48 + i * 30, 106, 26);
			}
			Ui.Put(_liveCard, Btn(T("Sensörleri gör"), delegate
			{
				SelectPage(5);
			}), 18, 168, 276, 36);
			_musicCard = new Card();
			Ui.Put(_musicCard, Ui.Lbl(T("Şimdi çalıyor"), UiStyle.F(13f, 2), "accent"), 18, 12, 180, 20);
			_musicTitle = Ui.Put(_musicCard, Ui.Lbl(string.Empty, UiStyle.F(15f, 2)), 18, 34, 180, 24);
			_musicTitle.AutoEllipsis = true;
			_musicArtist = Ui.Put(_musicCard, Ui.Lbl(string.Empty, UiStyle.F(13f), "sub"), 18, 58, 180, 22);
			_musicArtist.AutoEllipsis = true;
			Ui.Put(_musicCard, new SpectrumView(), 208, 18, 88, 60);
			KButton bTrouble = null;
			Action doRefresh = delegate
			{
				RunWithFeedback(bTrouble, T("Yenileniyor…"), delegate
				{
					DateTime t = DateTime.Now;
					_app.Display.Redraw();
					return delegate
					{
						if (_app.Display.LastFullAt > t)
						{
							return "ok:" + F("Ekran yenilendi, {0}", DateTime.Now.ToString("HH:mm"));
						}
						return (!_app.Display.Connected) ? ("bad:" + T("Ekran bağlı değil.")) : ((!((DateTime.Now - t).TotalSeconds > 12.0)) ? null : ("bad:" + T("Ekran yanıt vermedi. Yeniden bağlanmayı deneyin.")));
					};
				});
			};
			Action doReconnect = delegate
			{
				RunWithFeedback(bTrouble, T("Bağlanılıyor…"), delegate
				{
					DateTime t0 = DateTime.Now;
					bool dropped = false;
					_app.Display.Reconnect();
					return delegate
					{
						if (!_app.Display.Connected)
						{
							dropped = true;
						}
						return ((dropped || (DateTime.Now - t0).TotalSeconds > 3.0) && _app.Display.Connected) ? ("ok:" + F("Yeniden bağlandı, {0}", _app.Display.PortName ?? string.Empty)) : ((!((DateTime.Now - t0).TotalSeconds > 20.0)) ? null : ("bad:" + T("Ekran bulunamadı. USB kablosunu kontrol edin.")));
					};
				});
			};
			ContextMenuStrip troubleMenu = new ContextMenuStrip();
			troubleMenu.Items.Add(T("Tam yenile"), null, delegate
			{
				doRefresh();
			});
			troubleMenu.Items.Add(T("Yeniden bağlan"), null, delegate
			{
				doReconnect();
			});
			troubleMenu.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			UiStyle.Menu(troubleMenu);
			bTrouble = Btn(T("Sorun giderme") + "  ▾", delegate
			{
				troubleMenu.Show(bTrouble, new Point(0, bTrouble.Height + 4));
			});
			int num = 0;
			bTrouble.Font = UiStyle.F(14f, 1);
			int num2 = Math.Max(150, bTrouble.PreferredWidth);
			Ui.Put(_screenLinks, bTrouble, num, 0, num2, 36);
			num += num2 + 8;
			_linkResult = Ui.Put(_screenLinks, Ui.Lbl(string.Empty, UiStyle.F(14f, 1), "ok"), num + 6, 0, 600 - num - 6, 36);
			_cancelScreenBtn = Btn(T("Yüklemeyi iptal et"), CancelTransferUi);
			_cancelScreenBtn.Visible = false;
			panel.Controls.Add(_preview);
			panel.Controls.Add(_chipMode);
			panel.Controls.Add(_chipOrient);
			panel.Controls.Add(_chipRate);
			panel.Controls.Add(_screenLinks);
			panel.Controls.Add(_modeCard);
			panel.Controls.Add(_brightCard);
			panel.Controls.Add(_liveCard);
			panel.Controls.Add(_cancelScreenBtn);
			panel.Controls.Add(_musicCard);
			LayoutScreen(warn: false);
			return panel;
		}

		private void RunWithFeedback(KButton btn, string busyText, Func<Func<string>> start)
		{
			if (btn == null || !btn.Enabled)
			{
				return;
			}
			string oldText = btn.Text;
			btn.Enabled = false;
			btn.Text = busyText;
			_linkResult.Text = string.Empty;
			Func<string> check = start();
			if (_feedbackTimer != null)
			{
				_feedbackTimer.Dispose();
			}
			System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer
			{
				Interval = 250
			};
			_feedbackTimer = tm;
			tm.Tick += delegate
			{
				string text = check();
				if (text != null)
				{
					tm.Stop();
					tm.Dispose();
					if (_feedbackTimer == tm)
					{
						_feedbackTimer = null;
					}
					if (!btn.IsDisposed)
					{
						btn.Enabled = true;
						btn.Text = oldText;
						bool flag = text.StartsWith("ok:");
						_linkResult.Text = ((!flag) ? string.Empty : "✓ ") + text.Substring(text.IndexOf(':') + 1);
						_linkResult.ForeColor = ((!flag) ? UiStyle.Bad : UiStyle.Ok);
						System.Windows.Forms.Timer clear = new System.Windows.Forms.Timer
						{
							Interval = 6000
						};
						clear.Tick += delegate
						{
							clear.Stop();
							clear.Dispose();
							if (!_linkResult.IsDisposed)
							{
								_linkResult.Text = string.Empty;
							}
						};
						clear.Start();
					}
				}
			};
			tm.Start();
		}

		private void LayoutScreen(bool warn)
		{
			_screenWarn = warn;
			Control parent = _preview.Parent;
			int num = ((!warn) ? 108 : 164);
			int num2 = 744;
			int num3 = num2 * 368 / 600;
			int x = 32 + num2 + 24;
			Ui.Put(parent, _preview, 32, num, num2, num3);
			int num4 = num + num3 + 12;
			int num5 = 32;
			Chip[] array = new Chip[3] { _chipMode, _chipOrient, _chipRate };
			foreach (Chip chip in array)
			{
				if (string.IsNullOrEmpty(chip.Text))
				{
					chip.Visible = false;
					continue;
				}
				chip.Visible = true;
				int num6 = Math.Min(chip.PreferredWidth, num2);
				if (num5 > 32 && num5 + num6 > 32 + num2)
				{
					num5 = 32;
					num4 += 38;
				}
				Ui.Put(parent, chip, num5, num4, num6, 30);
				num5 += num6 + 8;
			}
			Ui.Put(parent, _screenLinks, 32, num4 + 44, num2, 36);
			_linkResult.Width = Math.Max(0, num2 - _linkResult.Left);
			Ui.Put(parent, _cancelScreenBtn, 32, num4 + 92, 220, 40);
			Ui.Put(parent, _modeCard, x, num, 312, 178);
			Ui.Put(parent, _brightCard, x, num + 190, 312, 92);
			Ui.Put(parent, _liveCard, x, num + 294, 312, 214);
			Ui.Put(parent, _musicCard, x, num + 520, 312, 96);
			_musicCard.Visible = _app.Config.MusicEnabled && !warn;
		}

		private void UpdateDeviceInfo()
		{
			if (_devInfoVals == null || _devInfoVals[0].IsDisposed)
			{
				return;
			}
			DisplayService display = _app.Display;
			DeviceModel deviceModel = ((!display.Connected) ? null : display.Model);
			StorageSnapshot lastStorage = display.LastStorage;
			bool flag = deviceModel != null && lastStorage != null && lastStorage.Info != null && lastStorage.Info.Valid;
			string[] array = new string[6]
			{
				(deviceModel != null) ? (F("{0} inç", deviceModel.InchText) + ((!deviceModel.Supported) ? (", " + T("henüz denenmedi")) : string.Empty)) : T("Ekran bağlı değil"),
				(deviceModel != null) ? deviceModel.Resolution : "—",
				(deviceModel != null) ? (deviceModel.RomText + ((!string.IsNullOrEmpty(deviceModel.Hardware)) ? (" (" + deviceModel.Hardware + ")") : string.Empty)) : "—",
				(deviceModel != null) ? ((display.PortName ?? "—") + ", USB 1D6B:0106") : "—",
				flag ? StorageText(lastStorage.Info.FlashTotal) : ((deviceModel == null) ? "—" : T("Okunuyor…")),
				flag ? ((lastStorage.Info.SdTotal <= 0) ? T("Görünmüyor") : StorageText(lastStorage.Info.SdTotal)) : ((deviceModel == null) ? "—" : T("Okunuyor…"))
			};
			for (int i = 0; i < array.Length; i++)
			{
				if (_devInfoVals[i].Text != array[i])
				{
					_devInfoVals[i].Text = array[i];
				}
			}
			string text = ((deviceModel != null) ? (T("Ekranın kimliği:") + " " + deviceModel.Id) : string.Empty);
			if (_devInfoId.Text != text)
			{
				_devInfoId.Text = text;
			}
		}

		private static string StorageText(long kb)
		{
			if (kb >= 1048576)
			{
				return ((double)kb / 1048576.0).ToString("0.0", Lang.Culture) + " GB";
			}
			if (kb >= 1024)
			{
				return ((double)kb / 1024.0).ToString("0.0", Lang.Culture) + " MB";
			}
			return kb + " KB";
		}

		private void SetWarning(string text, string action, Action handler)
		{
			bool flag = !string.IsNullOrEmpty(text);
			if (_warnText.Text != (text ?? string.Empty))
			{
				_warnText.Text = text ?? string.Empty;
			}
			_warnAction.Visible = flag && action != null;
			if (action != null && _warnAction.Text != action)
			{
				_warnAction.Text = action;
			}
			_warnText.Width = ((!_warnAction.Visible) ? 1048 : 840);
			_warnHandler = handler;
			if (_warnCard.Visible != flag)
			{
				_warnCard.Visible = flag;
				LayoutScreen(flag);
			}
		}

		private void SwitchMode(string mode)
		{
			if (mode == _app.Config.DisplayMode)
			{
				return;
			}
			if (mode == "video" && string.IsNullOrEmpty(_app.Config.VideoFile))
			{
				if (_modeSeg != null)
				{
					_modeSeg.SelectedIndex = 0;
				}
				SelectPage(2);
				return;
			}
			if (mode == "video")
			{
				UseVideo(_app.Config.VideoFile);
			}
			else
			{
				AppConfig before = _app.Config.Clone();
				_app.SetMode("tema");
				ShowProgress(T("Tema yükleniyor"), ThemeTitle(_app.Config.Theme), before);
			}
			SyncVideoUi();
		}

		private void TogglePause()
		{
			_app.Display.Paused = !_app.Display.Paused;
			if (_pauseBtn != null)
			{
				_pauseBtn.Text = ((!_app.Display.Paused) ? T("Ekranı kapat") : T("Ekranı aç"));
			}
		}

		private void UpdateModeCard()
		{
			if (_modeName == null)
			{
				return;
			}
			AppConfig config = _app.Config;
			bool flag = config.DisplayMode == "video";
			if (_modeSeg.SelectedIndex != (flag ? 1 : 0))
			{
				_modeSeg.SelectedIndex = (flag ? 1 : 0);
			}
			string text = ((!flag) ? "t" : "v") + ((!flag) ? config.Theme : config.VideoFile) + "|" + config.VideoOverlayTheme + "|" + Lang.Code;
			Bitmap bitmap = ((!flag || string.IsNullOrEmpty(config.VideoFile)) ? null : VideoThumb(config.VideoFile));
			if (!(text == _lastModeKey) || (flag && bitmap != null && _modeThumb.Image != bitmap))
			{
				_lastModeKey = text;
				if (flag)
				{
					_modeName.Text = ((!string.IsNullOrEmpty(config.VideoFile)) ? Path.GetFileName(config.VideoFile) : T("Video seçilmedi"));
					_modeDesc.Text = ((!string.IsNullOrEmpty(config.VideoOverlayTheme)) ? F("Üstünde: {0}", config.VideoOverlayTheme) : T("Üstünde tema yok"));
					_modeThumb.Image = bitmap;
				}
				else
				{
					Theme t = LoadThemeCached(config.Theme ?? string.Empty);
					_modeName.Text = ThemeTitle(config.Theme ?? string.Empty);
					_modeDesc.Text = ThemeKindText(t);
					_modeThumb.Image = ThemeThumb(config.Theme ?? string.Empty);
				}
			}
		}

		/// <summary>
		/// Saniyede bir: pencere gorunurken arayuzu gunceller; tepsideyken yalnizca tepsi ipucunu (R49).
		/// Sensor okuyucusuna da pencerenin gorunup gorunmedigini bildirir (R44).
		/// </summary>
		private void UiTick()
		{
			bool vis = Visible && WindowState != FormWindowState.Minimized;
			_app.UiVisible = vis;
			_app.PreviewWanted = vis && _page == 0;
			bool editorOpen = false;
			foreach (Form f in Application.OpenForms)
			{
				if (f is ThemeEditorForm)
				{
					editorOpen = true;
					break;
				}
			}
			_app.FullSensorsWanted = editorOpen || (_sensorWin != null && !_sensorWin.IsDisposed && _sensorWin.Visible);
			if (vis)
			{
				_wasVisible = true;
				RefreshUi();
				RefreshEarlyThumbs();
				return;
			}
			if (_wasVisible)
			{
				// Tepsiye inildi: kullanilmayan bellegi bir kez geri ver
				_wasVisible = false;
				try
				{
					GC.Collect();
					GC.WaitForPendingFinalizers();
					EmptyWorkingSet(Process.GetCurrentProcess().Handle);
				}
				catch
				{
				}
			}
			try
			{
				DisplayService display = _app.Display;
				string text3 = "Panelix - " + (display.Connected ? T("Ekran bağlı") : T("Ekran bağlı değil"));
				if (display.Connected && _app.DisplayTheme != null)
				{
					text3 = text3 + "\n" + ((!(_app.Config.DisplayMode == "video")) ? ThemeTitle(_app.Config.Theme) : T("Video"));
				}
				if (display.Connected && _app.NightActive(DateTime.Now))
				{
					text3 = text3 + " · " + T("gece kısma");
				}
				text3 = Truncate(text3, 63);
				if (_tray.Text != text3)
				{
					_tray.Text = text3;
				}
			}
			catch
			{
			}
		}

		private void RefreshUi()
		{
			if (_connTitle == null)
			{
				return;
			}
			DisplayService display = _app.Display;
			AppConfig config = _app.Config;
			string text;
			string text2;
			if (display.Connected)
			{
				text = T("Ekran bağlı");
				text2 = F("{0} inç, {1}. Sensörler okunuyor.", (display.Model == null || !(display.Model.Inch > 0.0)) ? "?" : display.Model.InchText, (display.DeviceInfo == null || !display.DeviceInfo.Contains("@")) ? "USB" : display.DeviceInfo.Substring(display.DeviceInfo.IndexOf('@') + 1).Trim());
			}
			else if (display.BlockedByOtherApp)
			{
				text = T("Ekran başka uygulamada");
				text2 = T("Üretici uygulaması ekranı kullanıyor.");
			}
			else if (display.DeviceFrozen)
			{
				text = T("Ekran yanıt vermiyor");
				text2 = T("Yeniden başlatılıyor…");
			}
			else
			{
				text = T("Ekran bağlı değil");
				text2 = T("Ekran aranıyor…");
			}
			if (_connTitle.Text != text)
			{
				_connTitle.Text = text;
			}
			if (_connSub.Text != text2)
			{
				_connSub.Text = text2;
			}
			_connDot.Invalidate();
			Theme displayTheme = _app.DisplayTheme;
			string text3 = "Panelix - " + text;
			if (display.Connected && displayTheme != null)
			{
				text3 = text3 + "\n" + ((!(config.DisplayMode == "video")) ? ThemeTitle(config.Theme) : T("Video"));
			}
			if (display.Connected && _app.NightActive(DateTime.Now))
			{
				text3 = text3 + " · " + T("gece kısma");
			}
			text3 = Truncate(text3, 63);
			if (_tray.Text != text3)
			{
				_tray.Text = text3;
			}
			if (display.BlockedByOtherApp || (!display.Connected && DisplayService.OtherAppRunning()))
			{
				SetWarning(T("Ekranın üretici uygulaması açık ve ekranı kullanıyor. İkisi aynı anda çalışamaz."), T("Uygulamayı kapat"), delegate
				{
					CloseOtherApp(showErrors: true);
				});
			}
			else if (AppController.AutoStartBroken)
			{
				SetWarning(T("Windows ile başlatma bozuk: kayıtlı görev Panelix'in eski bir konumunu açıyor. Panelix'i bir kez yönetici olarak açınca kendiliğinden düzelir."), null, null);
			}
			else if (_app.ThemeError != null)
			{
				SetWarning(F("\"{0}\" teması okunamadı (dosya bozuk). Önceki ya da varsayılan tema gösteriliyor.", ThemeTitle(_app.ThemeError)), T("Temalar"), delegate
				{
					SelectPage(1);
				});
			}
			else if (display.DeviceFrozen)
			{
				SetWarning(T("Ekran komutlara yanıt vermiyor. Program ekranı yeniden başlatmayı deniyor; olmazsa USB kablosunu çıkarıp takın."), T("Ekranı yeniden başlat"), delegate
				{
					_app.Display.RequestUsbRestart();
				});
			}
			else if (!_admin)
			{
				SetWarning(T("Program yönetici olarak çalışmıyor: bazı sensörler okunamaz."), null, null);
			}
			else if (display.Connected && display.Model != null && !display.Model.Supported)
			{
				SetWarning(F("Bu ekran ({0} inç, {1}) henüz denenmedi. Görüntü 800 × 480 olarak gönderiliyor; düzgün görünmeyebilir.", display.Model.InchText, display.Model.Resolution), null, null);
			}
			else if (_app.Sensors.LhmReady && !_app.Sensors.PawnIoInstalled && !PawnIoCached())
			{
				SetWarning(T("PawnIO sürücüsü kurulu değil: işlemci sıcaklığı ve anakart fanları görünmüyor."), T("PawnIO'yu kur"), ShowPawnIoDialog);
			}
			else
			{
				VideoPlayer video = _app.Video;
				if (video != null && video.Error != null)
				{
					SetWarning(T("Video oynatılamıyor:") + " " + video.Error, T("Video sayfası"), delegate
					{
						SelectPage(2);
					});
				}
				else
				{
					SetWarning(null, null, null);
				}
			}
			CheckPawnIo();
			bool transferActive = display.TransferActive;
			bool flag = DateTime.Now < _cancelShownUntil;
			if (_cancelScreenBtn.Visible != transferActive)
			{
				_cancelScreenBtn.Visible = transferActive;
			}
			bool flag2 = false;
			if (_xferCard.Visible != flag2)
			{
				_xferCard.Visible = flag2;
				LayoutVideo(flag2);
			}
			if (flag2)
			{
				string fileName = Path.GetFileName(config.VideoFile ?? string.Empty);
				if (flag && !transferActive)
				{
					_xferTitle.Text = T("Yükleme iptal edildi. Önceki seçime dönüldü.");
					_xferDetail.Text = string.Empty;
					_xferPct.Text = string.Empty;
					_xferBar.Visible = false;
					_xferCancel.Visible = false;
				}
				else
				{
					_xferBar.Visible = true;
					_xferCancel.Visible = true;
					DisplayService.VideoPhases videoPhase = display.VideoPhase;
					Label xferTitle = _xferTitle;
					string text4;
					switch (videoPhase)
					{
					case DisplayService.VideoPhases.Uploading:
						text4 = F("{0} ekrana yükleniyor", fileName);
						break;
					case DisplayService.VideoPhases.Preparing:
						text4 = F("{0} hazırlanıyor", fileName);
						break;
					default:
						text4 = F("{0} başlatılıyor", fileName);
						break;
					}
					xferTitle.Text = text4;
					double num = ((videoPhase != DisplayService.VideoPhases.Uploading && videoPhase != DisplayService.VideoPhases.Preparing) ? (-1.0) : display.VideoProgress);
					_xferBar.Value = num;
					_xferPct.Text = ((!(num >= 0.0)) ? string.Empty : ("%" + Math.Round(num * 100.0)));
					Label xferDetail = _xferDetail;
					string text5;
					switch (videoPhase)
					{
					case DisplayService.VideoPhases.Preparing:
						text5 = T("Video ekran için 800 × 480 boyutuna çevriliyor.");
						break;
					case DisplayService.VideoPhases.Uploading:
						text5 = T("Ekranda da ilerleme gösteriliyor. Bu sırada ekran güncellenmez.");
						break;
					default:
						text5 = string.Empty;
						break;
					}
					xferDetail.Text = text5;
				}
				Bitmap bitmap = ((!string.IsNullOrEmpty(config.VideoFile)) ? VideoThumb(config.VideoFile) : null);
				if (_xferThumb.Image != bitmap)
				{
					_xferThumb.Image = bitmap;
				}
			}
			if (!base.Visible || base.WindowState == FormWindowState.Minimized)
			{
				return;
			}
			if (_page == 0)
			{
				bool flag3 = config.DisplayMode == "video";
				bool flag4 = !flag3 && HasRealVideo(_app.CurrentTheme);
				bool flag5 = flag3 && !string.IsNullOrEmpty(config.VideoOverlayTheme);
				string text6 = (flag3 ? ((!flag5) ? F("{0} oynuyor.", Path.GetFileName(config.VideoFile ?? string.Empty)) : F("{0} oynuyor, üstünde {1} teması.", Path.GetFileName(config.VideoFile ?? string.Empty), ThemeTitle(config.VideoOverlayTheme))) : ((!flag4) ? F("{0} teması.", ThemeTitle(config.Theme)) : F("{0} teması, kendi videosuyla.", ThemeTitle(config.Theme))));
				if (_screenSub.Text != text6)
				{
					_screenSub.Text = text6;
				}
				UpdateModeCard();
				string text7 = ((!display.Connected) ? T("Ekran bağlı değil") : (flag4 ? T("Videolu tema") : ((!flag3) ? T("Tema") : ((!flag5) ? T("Yalnızca video") : T("Sensörler videonun üstünde")))));
				if (display.Connected && (flag4 || flag3) && !display.DeviceVideoPlaying && _app.Video != null)
				{
					text7 = text7 + ", " + F("bilgisayardan {0:0.0} kare/sn", display.Fps);
				}
				bool flag6 = display.Connected && display.DeviceVideoPlaying && AppController.IsCarrierVideo((_app.DisplayTheme == null) ? null : _app.DisplayTheme.BackgroundVideo);
				if (flag6)
				{
					text7 = T("Hareketli tema");
				}
				else if (display.Connected && display.DeviceVideoPlaying && display.OverlayRate > 0.5)
				{
					text7 = text7 + ", " + F("katman {0:0.0} kez/sn", display.OverlayRate);
				}
				_chipMode.Tone = ((!display.Connected) ? "bad" : "ok");
				Panelix.Display.Orientation orientation = _app.EffectiveOrientation();
				string text8 = ((orientation != Panelix.Display.Orientation.Dikey && orientation != Panelix.Display.Orientation.DikeyTers) ? T("Yatay, 800 × 480") : T("Dikey, 480 × 800"));
				string text9 = ((!flag6 || !(display.DeviceRenderRate > 1.0)) ? F("Her {0:0.#} saniyede güncelleniyor", (double)Math.Max(250, config.RefreshMs) / 1000.0) : F("Ekran {0:0.0} kare/sn", display.DeviceRenderRate));
				if (_chipMode.Text != text7 || _chipOrient.Text != text8 || _chipRate.Text != text9)
				{
					_chipMode.Text = text7;
					_chipOrient.Text = text8;
					_chipRate.Text = text9;
					LayoutScreen(_screenWarn);
				}
				Snapshot current = _app.Sensors.Current;
				string[] array = new string[4] { "cpu.temp", "gpu.temp", "ram.load", "disk.temp" };
				for (int i = 0; i < 4; i++)
				{
					Reading reading = current.Get(array[i]);
					string text10 = ((reading != null) ? reading.Display() : "—");
					if (_liveVals[i].Text != text10)
					{
						_liveVals[i].Text = text10;
					}
				}
				bool flag7 = config.MusicEnabled && !_screenWarn;
				if (_musicCard.Visible != flag7)
				{
					_musicCard.Visible = flag7;
				}
				if (flag7)
				{
					string text11 = ((!MusicSource.Playing) ? T("Çalan bir şey yok") : MusicSource.Title);
					string text12 = ((!MusicSource.Playing) ? T("Spotify, YouTube, VLC, foobar2000, AIMP ve MusicBee tanınır.") : ((!string.IsNullOrEmpty(MusicSource.Artist)) ? MusicSource.Artist : MusicSource.Player));
					if (_musicTitle.Text != (text11 ?? string.Empty))
					{
						_musicTitle.Text = text11 ?? string.Empty;
					}
					if (_musicArtist.Text != (text12 ?? string.Empty))
					{
						_musicArtist.Text = text12 ?? string.Empty;
					}
				}
				if (_pauseBtn.Text != ((!display.Paused) ? T("Ekranı kapat") : T("Ekranı aç")))
				{
					_pauseBtn.Text = ((!display.Paused) ? T("Ekranı kapat") : T("Ekranı aç"));
				}
			}
			if (_page == 2)
			{
				bool flag8 = config.DisplayMode == "video";
				string text13 = ((!flag8 && HasRealVideo(_app.CurrentTheme)) ? F("{0} temasının videosu oynuyor; bu sayfadan seçilen bir video değil. Bir video seçince video moduna geçilir.", ThemeTitle(config.Theme)) : (flag8 ? (PhaseText(display) ?? ((_app.Video == null) ? string.Empty : F("Bilgisayardan, {0:0.0} kare/sn", display.Fps))) : F("Tema modundasınız ({0}). Bir video seçince video moduna geçilir.", ThemeTitle(config.Theme))));
				if (_videoNow.Text != text13)
				{
					_videoNow.Text = text13;
				}
				UpdateOverlayPreview();
				string pr = display.PlayingRemote;
				if (pr != _lastPlayingRemote)
				{
					_lastPlayingRemote = pr;
					if (_videoTab == 0 && pr != null && _deviceVideos != null && !_deviceVideos.Any((DeviceVideoFile v) => v.Remote == pr))
					{
						NoteUploadedVideo();
					}
					if (_videoTab == 0 && pr != null && _deviceVideos == null)
					{
						RefreshDeviceVideos(force: true);
					}
					else
					{
						FillVideos();
					}
				}
				_backToTheme.Visible = flag8;
				UpdatePendingVideo();
			}
			if (_page == 1)
			{
				UpdatePendingTheme();
			}
			if (_page == 4)
			{
				UpdateDeviceInfo();
			}
			if (_page == 5)
			{
				RefreshDataList(_app.Sensors.Current);
			}
		}

		private void PreviewTick()
		{
			VideoPlayer video = _app.Video;
			bool flag = Renderer.IsAnimated(_app.DisplayTheme) || (_app.Config.MusicEnabled && AppController.HasSpectrum(_app.DisplayTheme));
			int num = ((video != null) ? Math.Max(33, Math.Min(100, video.FrameMs)) : ((!flag) ? 1000 : 66));
			if (!base.ContainsFocus && num < 250)
			{
				num = 250;
			}
			num = Math.Max(num, Math.Min(1000, _previewCostMs * 3));
			if (_previewTimer.Interval != num)
			{
				_previewTimer.Interval = num;
			}
			if (!base.Visible || base.WindowState == FormWindowState.Minimized || _page != 0 || _preview == null)
			{
				return;
			}
			try
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				// R31: ekrana az once gonderilen kare varsa o gosterilir; tema ikinci kez cizilmez.
				// Video modunda ekrana yalnizca ust katman gidiyor, onizleme videoyla birlikte ayrica cizilir.
				Bitmap image = (_app.Config.DisplayMode == "video") ? null : _app.LastDisplayFrameCopy(Math.Max(1500, num * 2));
				if (image == null)
				{
					image = _app.RenderFrame(_previewRenderer);
				}
				_previewCostMs = (int)stopwatch.ElapsedMilliseconds;
				_preview.Image = image;
			}
			catch (Exception ex)
			{
				Log.Write("Onizleme cizilemedi: " + ex.Message);
			}
		}
	}
}
