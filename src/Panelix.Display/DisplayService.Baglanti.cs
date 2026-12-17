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
	// DisplayService: baglanti dongusu, canli tutma, donma kurtarma, uretici uygulamasi denetimi (R18: tek dosya bolundu; davranis ayni)
	public partial class DisplayService
	{
		private void Loop()
		{
			int num = 0;
			while (!_stop)
			{
				RevCDevice revCDevice = null;
				_forceReconnect = false;
				try
				{
					if (_usbRestartRequested)
					{
						_usbRestartRequested = false;
						if (TryUsbRestart("istek"))
						{
							Sleep(4000);
						}
					}
					revCDevice = Connect();
					if (revCDevice == null)
					{
						Sleep((num++ >= 5) ? 5000 : 2000);
						continue;
					}
					num = 0;
					_writeTimeouts = 0;
					DeviceFrozen = false;
					NoteRecovered();
					_lastSent = null;
					_forceReconnect = false;
					RunConnected(revCDevice);
				}
				catch (UploadCancelledException ex)
				{
					if (revCDevice != null)
					{
						try
						{
							revCDevice.Dispose();
						}
						catch (Exception __e3)
						{
							Log.Debug("DisplayService:617", __e3);
						}
						revCDevice = null;
					}
					_pendingDelete = ex.Remote;
					_skipKey = _currentKey;
					_cancel = false;
					Log.Write("Yukleme kullanici tarafindan iptal edildi: " + ex.Remote);
					SetVideo(VideoPhases.None, 0.0, null);
					_lastUsbRestart = DateTime.MinValue;
					if (TryUsbRestart("yükleme iptal edildi"))
					{
						Sleep(4000);
					}
					else
					{
						Sleep(1500);
					}
				}
				catch (Exception ex2)
				{
					if (revCDevice != null)
					{
						try
						{
							revCDevice.Dispose();
						}
						catch (Exception __e4)
						{
							Log.Debug("DisplayService:645", __e4);
						}
						revCDevice = null;
					}
					if (_paused || (DateTime.UtcNow - _pauseChangedAt).TotalSeconds < 20.0)
					{
						SetStatus((!_paused) ? "Ekran açılıyor…" : "Ekran kapalı.", connected: false);
						Sleep(1500);
						continue;
					}
					if (!IsTimeout(ex2))
					{
						goto IL_029a;
					}
					_writeTimeouts++;
					if (_recFirstErr == DateTime.MinValue)
					{
						_recFirstErr = DateTime.UtcNow;
					}
					if (!OverlaySuspended && (DateTime.Now - _lastOverlayAt).TotalSeconds < 120.0)
					{
						_overlaySuspendedUntil = DateTime.UtcNow.AddMinutes(5.0);
						Log.Write("Ekran yanit vermeyi kesmeden hemen once video ustu katman gonderiliyordu; katman 5 dakika durduruldu (video ekranin oynaticisinda devam ediyor).");
					}
					if (_writeTimeouts >= 2 && TryUsbRestart("ekran yanıt vermiyor"))
					{
						Sleep(4000);
						continue;
					}
					if (_writeTimeouts < 2)
					{
						goto IL_029a;
					}
					DeviceFrozen = true;
					SetStatus("Ekran yanıt vermiyor (donmuş). Ekranın USB kablosunu çıkarıp 5 saniye sonra yeniden takın; program kendiliğinden bağlanır.", connected: false);
					Sleep(5000);
					goto end_IL_0143;
					IL_029a:
					SetStatus("Bağlantı hatası: " + ex2.Message + " - yeniden bağlanılıyor", connected: false);
					Sleep(2000);
					end_IL_0143:;
				}
				finally
				{
					revCDevice?.Dispose();
					Connected = false;
				}
			}
		}

		private RevCDevice Connect()
		{
			AppConfig appConfig = _config();
			if (OtherAppRunning())
			{
				BlockedByOtherApp = true;
				SetStatus("Ekranın üretici uygulaması açık ve ekranı kullanıyor. Ekran sayfasındaki düğmeyle kapatabilirsiniz.", connected: false);
				return null;
			}
			BlockedByOtherApp = false;
			string text = appConfig.ComPort;
			if (string.IsNullOrEmpty(text) || text == "AUTO")
			{
				ComPortInfo comPortInfo = PortFinder.FindAwake();
				if (comPortInfo == null)
				{
					ComPortInfo comPortInfo2 = PortFinder.FindSleeping();
					if (comPortInfo2 != null && _paused)
					{
						SetStatus("Ekran kapalı.", connected: false);
						return null;
					}
					if (comPortInfo2 != null)
					{
						SetStatus("Ekran uyku modunda, uyandırılıyor (" + comPortInfo2.Port + ")", connected: false);
						for (int i = 0; i < 15; i++)
						{
							if (comPortInfo != null)
							{
								break;
							}
							if (_stop)
							{
								break;
							}
							RevCDevice.TryWake(comPortInfo2.Port);
							Thread.Sleep(1000);
							comPortInfo = PortFinder.FindAwake();
						}
					}
				}
				if (comPortInfo == null)
				{
					SetStatus("Ekran bulunamadı. USB kablosunu kontrol edin.", connected: false);
					return null;
				}
				text = comPortInfo.Port;
			}
			_lastPort = text;
			SetStatus("Bağlanılıyor: " + text, connected: false);
			RevCDevice revCDevice;
			try
			{
				revCDevice = new RevCDevice(text);
			}
			catch (UnauthorizedAccessException)
			{
				SetStatus(text + " başka bir program tarafından kullanılıyor (ekranın üretici uygulaması açık olabilir).", connected: false);
				return null;
			}
			try
			{
				revCDevice.Initialize(CurBrightness());
				DeviceInfo = revCDevice.DeviceId + " @ " + text;
				Model = DeviceModel.FromId(revCDevice.DeviceId, revCDevice.RomVersion);
				if (!Model.Supported)
				{
					Log.Write("Dikkat: bu ekran modeli henuz denenmedi (" + revCDevice.DeviceId + ", " + Model.Resolution + "); goruntu 800 x 480 gonderiliyor");
				}
				SetStatus("Bağlı: " + DeviceInfo, connected: true);
				return revCDevice;
			}
			catch
			{
				revCDevice.Dispose();
				throw;
			}
		}

		private void RunConnected(RevCDevice dev)
		{
			_playingRemote = null;
			_fullFramesOnly = false;
			if (_pendingDelete != null)
			{
				string pendingDelete = _pendingDelete;
				_pendingDelete = null;
				try
				{
					dev.DrainInput(200);
					string text = new DeviceStorage(dev).DeleteFile(pendingDelete);
					Log.Write("Iptal edilen yarim dosya silindi: " + pendingDelete + " " + text);
				}
				catch (Exception ex)
				{
					Log.Write("Yarim dosya silinemedi: " + ex.Message);
				}
				ForgetDeviceVideo();
				try
				{
					dev.ScreenOn();
				}
				catch (Exception __e5)
				{
					Log.Debug("DisplayService:798", __e5);
				}
				SendStatusScreen(dev, StatusKind.Done, T("Tamam"), T("Yükleme iptal edildi"), T("Önceki seçime dönülüyor."), -1.0, null, T("Yarım kalan dosya ekrandan silindi."), null, force: true);
				Sleep(1500);
			}
			if (ReadStorageAtConnect(dev) && NeedsFreshLinkAfterStorage())
			{
				Log.Write("Depolama okundu; baglanti tazeleniyor");
				_forceReconnect = true;
				return;
			}
			while (!_stop && !_forceReconnect)
			{
				DateTime utcNow = DateTime.UtcNow;
				Action<RevCDevice> result;
				while (_commands.TryDequeue(out result))
				{
					result(dev);
				}
				if (_goodbye)
				{
					Sleep(200);
					continue;
				}
				if (_testUntil != DateTime.MinValue)
				{
					TimeSpan timeSpan = _testUntil - DateTime.UtcNow;
					if (timeSpan > TimeSpan.Zero)
					{
						int num = (int)Math.Ceiling(timeSpan.TotalSeconds);
						if (num != _testShown)
						{
							if (_testShown < 0 && _playingRemote != null)
							{
								StopDeviceVideo(dev);
							}
							_testShown = num;
							Orientation orientation = _orientation();
							try
							{
								using (Bitmap logical = StatusScreen.RenderTest(orientation == Orientation.Dikey || orientation == Orientation.DikeyTers, num))
								{
									dev.SendFull(ToPhysical(logical, orientation));
								}
							}
							catch (Exception ex2)
							{
								Log.Write("Ekran testi gonderilemedi: " + ex2.Message);
							}
						}
						Sleep(100);
						continue;
					}
					_testUntil = DateTime.MinValue;
					_testShown = -1;
					_lastSent = null;
					_forceFull = true;
					_overlayRedraw = true;
					Log.Write("Ekran testi bitti");
				}
				string noticeTitle = _noticeTitle;
				if (noticeTitle != null && !_paused)
				{
					string noticeSub = _noticeSub;
					string noticeImage = _noticeImage;
					string noticeTag = _noticeTag;
					_noticeTitle = null;
					if (_playingRemote != null)
					{
						StopDeviceVideo(dev);
					}
					using (Bitmap thumb = StatusScreen.LoadCopy(noticeImage))
					{
						SendStatusScreen(dev, StatusKind.Working, noticeTag ?? T("Hazırlanıyor"), noticeTitle, noticeSub, -1.0, null, T("Birkaç saniye sürer. Ardından burada görünecek."), thumb, force: true);
					}
					Sleep(500);
				}
				if (DateTime.UtcNow >= _diagAt)
				{
					_diagAt = DateTime.MaxValue;
					LogStorageDiag(dev, _diagWhen);
					if (NeedsFreshLinkAfterStorage())
					{
						_forceReconnect = true;
						_lastSent = null;
						continue;
					}
				}
				if (!_paused && HandleDeviceVideo(dev))
				{
					NoteState();
					Fps = 0.0;
					PushOverlay(dev);
					if (OverlayIsFast)
					{
						FineTimer(on: true);
						int val = (int)(_ovLastStart + (double)_ovInterval - _ovClock.Elapsed.TotalMilliseconds);
						Sleep(Math.Max(1, val));
					}
					else
					{
						FineTimer(on: false);
						Sleep(Math.Max(250, _config().RefreshMs));
					}
					continue;
				}
				FineTimer(on: false);
				bool flag = _intervalMs() < 250;
				object frameKey = null;
				try
				{
					frameKey = (FrameKey != null) ? FrameKey() : null;
				}
				catch (Exception __e6)
				{
					Log.Debug("DisplayService:911", __e6);
				}
				bool same = frameKey != null && _lastSent != null && !_forceFull && object.Equals(frameKey, _lastFrameKey);
				_lastFrameKey = frameKey;
				// R47 sayaci: yalnizca ayrintili gunlukte (03.12 testinde pencere kapaliyken cizimlerin ~%68'i atlandi)
				if (!_paused && frameKey != null && Log.DebugOn)
				{
					if (same)
					{
						_stillSkipped++;
					}
					else
					{
						_stillDrawn++;
					}
				}
				if ((DateTime.UtcNow - _stillCountAt).TotalSeconds >= 60.0)
				{
					if (_stillDrawn + _stillSkipped > 0)
					{
						Log.Write("Duragan tema (pencere kapali): son 1 dk'da " + _stillDrawn + " kare cizildi, " + _stillSkipped + " kare atlandi");
					}
					_stillDrawn = 0;
					_stillSkipped = 0;
					_stillCountAt = DateTime.UtcNow;
				}
				if (!_paused && !same)
				{
					DateTime utcNow2 = DateTime.UtcNow;
					int[] frame;
					using (Bitmap logical2 = _render())
					{
						frame = ToPhysical(logical2, _orientation());
					}
					_renderMs += (DateTime.UtcNow - utcNow2).TotalMilliseconds;
					Push(dev, frame, flag && _config().VideoFastTransfer, flag);
					_frames++;
				}
				DateTime utcNow3 = DateTime.UtcNow;
				if (!flag && (utcNow3 - _stillLogAt).TotalSeconds >= 60.0)
				{
					long num2 = Interlocked.Read(ref _shown);
					Log.Write("Tema karesi: son 60 sn'de " + (num2 - _stillShown0) + " kare gonderildi (tam kare)");
					_stillShown0 = num2;
					_stillLogAt = utcNow3;
				}
				if (flag && (utcNow3 - _statStart).TotalSeconds >= 10.0)
				{
					RevCDevice.TransferStats stats = dev.Stats;
					double totalSeconds = (utcNow3 - _statStart).TotalSeconds;
					long num3 = Math.Max(1L, stats.Frames + stats.Partials);
					Log.Write(string.Format(CultureInfo.InvariantCulture, "Video aktarimi: {0:0.0} kare/sn ({1} tam, {2} kismi{3}); kare basina cizim {4:0} ms, yazma {5:0} ms ({6:0} KB), yanit bekleme {7:0} ms; {8} okuma, {9} bos, {10} bayt yanit", (double)_statFrames / totalSeconds, stats.Frames, stats.Partials, (!_config().VideoFastTransfer) ? string.Empty : ", hizli", _renderMs / (double)Math.Max(1, _statFrames), stats.WriteMs / (double)num3, (double)stats.BytesWritten / 1024.0 / (double)num3, stats.WaitMs / (double)num3, stats.Reads, stats.EmptyReads, stats.BytesRead));
					stats.Reset();
					_renderMs = 0.0;
					_statFrames = 0;
					_statStart = utcNow3;
				}
				else if (!flag)
				{
					_statStart = utcNow3;
					_statFrames = 0;
					_renderMs = 0.0;
				}
				if (!_paused)
				{
					_statFrames++;
				}
				if ((utcNow3 - _fpsStart).TotalMilliseconds >= 2000.0)
				{
					Fps = (double)_frames * 1000.0 / (utcNow3 - _fpsStart).TotalMilliseconds;
					_frames = 0;
					_fpsStart = utcNow3;
				}
				KeepAlive(dev);
				int num4 = Math.Max(20, _intervalMs());
				int num5 = (int)(DateTime.UtcNow - utcNow).TotalMilliseconds;
				Sleep(Math.Max(10, num4 - num5));
			}
		}

		/// <summary>
		/// R54: sabit temada ayni kare tekrar gonderilmez; ekran kapaliyken de komut gitmez. 2 sn'den uzun
		/// sessizlikte kisa bir durum sorgusu (0xCF) gonderilir ki ekranin programi bekleme durumunda kapanmasin.
		/// </summary>
		private DeviceStates _loggedState = DeviceStates.Baglaniyor;

		private int _stillDrawn;

		private int _stillSkipped;

		private DateTime _stillCountAt = DateTime.UtcNow;

		/// <summary>R25: durum degisince gunluge tek satir (bagli dongude ve baglanti degisiminde cagrilir).</summary>
		private void NoteState()
		{
			DeviceStates state = State;
			if (state != _loggedState)
			{
				Log.Write("Ekran durumu: " + _loggedState + " -> " + state);
				_loggedState = state;
			}
		}

		private void KeepAlive(RevCDevice dev)
		{
			NoteState();
			if ((DateTime.UtcNow - dev.LastWriteAt).TotalMilliseconds < 2000.0)
			{
				return;
			}
			dev.WriteRaw(RevCProtocol.QueryStatusMessage());
			dev.ReadRaw(1024, 300, 20);
		}

		private bool TryUsbRestart(string why)
		{
			if (string.IsNullOrEmpty(_lastPort) || (DateTime.Now - _lastUsbRestart).TotalSeconds < 60.0)
			{
				return false;
			}
			_lastUsbRestart = DateTime.Now;
			SetStatus("Ekran yeniden başlatılıyor (" + why + ")…", connected: false);
			string info;
			DateTime utcNow = DateTime.UtcNow;
			bool flag = UsbRestart.Restart(_lastPort, out info);
			Log.Write("USB yeniden baslatma (" + why + "): " + ((!flag) ? "olmadi, " : "tamam, ") + info);
			if (flag)
			{
				// R26: kurtarma bitince (yeniden baglaninca) tek ozet satiri yazilir
				_recWhy = why;
				_recDetect = (_recFirstErr != DateTime.MinValue) ? (utcNow - _recFirstErr).TotalSeconds : 0.0;
				_recUsb = (DateTime.UtcNow - utcNow).TotalSeconds;
				_recUsbDone = DateTime.UtcNow;
			}
			return flag;
		}

		private void NoteRecovered()
		{
			if (_recWhy != null)
			{
				Log.Write(string.Format(CultureInfo.InvariantCulture, "Kurtarma ({0}): algilama {1:0.0} sn, USB {2:0.0} sn, yeniden baglanma {3:0.0} sn", _recWhy, _recDetect, _recUsb, (DateTime.UtcNow - _recUsbDone).TotalSeconds));
				_recWhy = null;
			}
			_recFirstErr = DateTime.MinValue;
		}

		public void RequestUsbRestart()
		{
			_lastUsbRestart = DateTime.MinValue;
			_usbRestartRequested = true;
			_forceReconnect = true;
		}

		private static bool IsTimeout(Exception ex)
		{
			for (Exception ex2 = ex; ex2 != null; ex2 = ex2.InnerException)
			{
				if (ex2 is TimeoutException)
				{
					return true;
				}
				if (ex2 is IOException && (ex2.HResult & 0xFFFF) == 121)
				{
					return true;
				}
				if (ex2 is IOException && ex2.Message.IndexOf("zaman a", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
				if (ex2 is IOException && ex2.Message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
			return false;
		}

		private static IEnumerable<string> OtherAppNames()
		{
			string[] array = new string[3] { "XZRUT", "3V-XZRUT", "LrotinoMbsU" };
			foreach (string r in array)
			{
				char[] c = r.ToCharArray();
				Array.Reverse(c);
				yield return new string(c);
			}
		}

		public static bool OtherAppRunning()
		{
			try
			{
				foreach (string item in OtherAppNames())
				{
					Process[] processesByName = Process.GetProcessesByName(item);
					bool flag = processesByName.Length > 0;
					Process[] array = processesByName;
					foreach (Process process in array)
					{
						process.Dispose();
					}
					if (flag)
					{
						return true;
					}
				}
			}
			catch (Exception __e29)
			{
				Log.Debug("DisplayService:2451", __e29);
			}
			return false;
		}

		public static bool CloseOtherApp()
		{
			bool flag = true;
			foreach (string item in OtherAppNames())
			{
				try
				{
					Process[] processesByName = Process.GetProcessesByName(item);
					foreach (Process process in processesByName)
					{
						try
						{
							Log.Write("Uretici uygulamasi kapatiliyor (pid " + process.Id + ")");
							if (!process.CloseMainWindow() || !process.WaitForExit(1500))
							{
								process.Kill();
								process.WaitForExit(5000);
							}
						}
						catch (Exception ex)
						{
							flag = false;
							Log.Write("Uretici uygulamasi kapatilamadi: " + ex.Message);
						}
						finally
						{
							process.Dispose();
						}
					}
				}
				catch (Exception __e30)
				{
					Log.Debug("DisplayService:2487", __e30);
				}
			}
			return flag && !OtherAppRunning();
		}

		private void FineTimer(bool on)
		{
			if (on == _fineTimer)
			{
				return;
			}
			_fineTimer = on;
			try
			{
				if (on)
				{
					timeBeginPeriod(1u);
				}
				else
				{
					timeEndPeriod(1u);
				}
			}
			catch (Exception __e31)
			{
				Log.Debug("DisplayService:2684", __e31);
			}
		}

		private void Sleep(int ms)
		{
			int num;
			for (int i = 0; i < ms; i += num)
			{
				if (_stop)
				{
					break;
				}
				if (_forceReconnect)
				{
					break;
				}
				num = Math.Min(50, ms - i);
				Thread.Sleep(num);
			}
		}
	}
}
