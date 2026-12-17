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
	// DisplayService: ekranin kendi oynaticisiyla video: hazirlama, yukleme, yedek aktarim (R18: tek dosya bolundu; davranis ayni)
	public partial class DisplayService
	{
		private Bitmap ThumbFor(string source)
		{
			if (source == _thumbForPath)
			{
				return _thumbFor;
			}
			if (_thumbFor != null)
			{
				_thumbFor.Dispose();
			}
			_thumbForPath = source;
			_thumbFor = ((!string.IsNullOrEmpty(source)) ? StatusScreen.VideoThumb(source) : null);
			return _thumbFor;
		}

		public void ForgetDeviceVideo()
		{
			_playingRemote = null;
			_failedKey = null;
		}

		private void SetVideo(VideoPhases ph, double progress, string text)
		{
			// R29: yedek yola (bilgisayardan kare kare gonderim) gecis gunlukte her zaman tek satirla gorunsun
			if (text != null && text != VideoState && text.IndexOf("kare kare", StringComparison.Ordinal) >= 0)
			{
				Log.Write("Yedek aktarim devrede (video bilgisayardan kare kare): " + text);
			}
			VideoPhase = ph;
			VideoProgress = progress;
			VideoState = text;
			NoteState();
		}

		private bool HandleDeviceVideo(RevCDevice dev)
		{
			DeviceVideoJob deviceVideoJob = null;
			try
			{
				if (DeviceVideoRequest != null)
				{
					deviceVideoJob = DeviceVideoRequest();
				}
			}
			catch
			{
				deviceVideoJob = null;
			}
			if (deviceVideoJob == null)
			{
				_fallbackRemote = null;
				if (_playingRemote != null)
				{
					StopDeviceVideo(dev);
				}
				SetVideo(VideoPhases.None, 0.0, null);
				return false;
			}
			string jobKey = null;
			try
			{
				jobKey = DeviceVideoCache.KeyFor(deviceVideoJob);
			}
			catch (Exception __e7)
			{
				Log.Debug("DisplayService:1025", __e7);
			}
			if (jobKey != null && jobKey == _skipKey)
			{
				// Iptal edilen video: yeniden hazirlanmaz (Prepare cagrilmaz), bilgisayardan gosterilir
				if (PlayFallback(dev))
				{
					return true;
				}
				if (_playingRemote != null)
				{
					StopDeviceVideo(dev);
				}
				SetVideo(VideoPhases.None, 0.0, "Ekrana yükleme iptal edildi; video bilgisayardan kare kare gösteriliyor. Tekrar denemek için videoyu ya da temayı yeniden seçin.");
				return false;
			}
			DeviceVideoPrep deviceVideoPrep = DeviceVideoCache.Prepare(deviceVideoJob);
			if (deviceVideoPrep.Error != null)
			{
				SetVideo(VideoPhases.Failed, 0.0, "Video ekran için hazırlanamadı (" + deviceVideoPrep.Error + "); bilgisayardan kare kare gönderiliyor.");
				if (_playingRemote != null)
				{
					StopDeviceVideo(dev);
				}
				return false;
			}
			if (deviceVideoPrep.Key == _skipKey)
			{
				if (PlayFallback(dev))
				{
					return true;
				}
				if (_playingRemote != null)
				{
					StopDeviceVideo(dev);
				}
				SetVideo(VideoPhases.None, 0.0, "Ekrana yükleme iptal edildi; video bilgisayardan kare kare gösteriliyor. Tekrar denemek için videoyu ya da temayı yeniden seçin.");
				return false;
			}
			_currentKey = deviceVideoPrep.Key;
			if (!deviceVideoPrep.Ready)
			{
				SetVideo(VideoPhases.Preparing, deviceVideoPrep.Progress, $"Video ekran için hazırlanıyor… %{deviceVideoPrep.Progress * 100.0:0}");
				if (_playingRemote != null)
				{
					StopDeviceVideo(dev);
				}
				SendStatusScreen(dev, StatusKind.Working, F("Adım {0} / {1}", 1, 2), T("Video hazırlanıyor"), Path.GetFileName(deviceVideoJob.Source), deviceVideoPrep.Progress, T("Ekran için 800 × 480 boyutuna çevriliyor"), null, ThumbFor(deviceVideoJob.Source));
				return true;
			}
			if (_playingRemote != null && _playingKey == deviceVideoPrep.Key)
			{
				return true;
			}
			if (_failedKey == deviceVideoPrep.Key)
			{
				if (PlayFallback(dev))
				{
					return true;
				}
				return false;
			}
			try
			{
				dev.ScreenOn();
			}
			catch (Exception __e8)
			{
				Log.Debug("DisplayService:1092", __e8);
			}
			_playingRemote = null;
			_fullFramesOnly = true;
			Thread.Sleep(300);
			SetVideo(VideoPhases.Starting, 0.0, "Ekran hazırlanıyor…");
			DeviceStorage deviceStorage = new DeviceStorage(dev);
			long length = new FileInfo(deviceVideoPrep.LocalPath).Length;
			string text = "ep_" + deviceVideoPrep.Key + ".mp4";
			string text2 = null;
			if (deviceStorage.FileSize("/root/video/" + text) == length)
			{
				text2 = "/root/video/" + text;
			}
			else
			{
				DeviceStorage.StorageInfo storage = deviceStorage.GetStorage();
				if (storage.SdTotal > 0 && deviceStorage.FileSize("/mnt/SDCARD/video/" + text) == length)
				{
					text2 = "/mnt/SDCARD/video/" + text;
				}
				if (text2 != null)
				{
					DeviceVideoIndex.Record(text, deviceVideoJob.Source, onlyIfMissing: true);
				}
				if (text2 == null)
				{
					Log.Write($"Ekran depolama (KB): ic {storage.FlashUsed}/{storage.FlashTotal} bos {storage.FlashFree}, SD {storage.SdUsed}/{storage.SdTotal} bos {storage.SdFree}");
					if (_config().DeviceKeepOnlyCurrent)
					{
						CleanupOwnFiles(dev, deviceStorage, text);
					}
					text2 = ChooseTarget(dev, deviceStorage, storage, text, length, deviceVideoJob.Source, out var userCancelled);
					if (text2 == null && userCancelled)
					{
						_skipKey = deviceVideoPrep.Key;
						SetVideo(VideoPhases.None, 0.0, null);
						SendStatusScreen(dev, StatusKind.Done, T("Tamam"), T("Yükleme iptal edildi"), T("Önceki seçime dönülüyor."), -1.0, null, T("Ekrandan hiçbir şey silinmedi."), null, force: true);
						Sleep(1500);
						_forceFull = true;
						return false;
					}
					if (text2 == null)
					{
						_failedKey = deviceVideoPrep.Key;
						SetVideo(VideoPhases.Failed, 0.0, "Ekranda yer yok. Depolama sayfasından dosya silin ya da SD kart takın; bu arada bilgisayardan kare kare gönderiliyor.");
						SendStatusScreen(dev, StatusKind.Error, T("Yüklenemedi"), T("Ekranda yer kalmadı"), F("{0} yüklenemedi", Path.GetFileName(deviceVideoJob.Source)), -1.0, null, T("Bilgisayardaki Panelix'te Depolama sayfasından dosya silin ya da SD kart takın. Bu arada video bilgisayardan gösteriliyor."), null, force: true);
						Sleep(4000);
						Log.Write("Video icin ekranda yer yok: " + text + " (" + (double)length / 1048576.0 + " MB)");
						_forceFull = true;
						return false;
					}
					LogStorageDiag(dev, "yuklemeden once");
					double num = Math.Max(1.0, (double)length / 1048576.0 / 0.4);
					SendStatusScreen(dev, StatusKind.Working, F("Adım {0} / {1}", 2, 2), T("Video ekrana yükleniyor"), F("{0}, {1:0.0} MB", Path.GetFileName(deviceVideoJob.Source), (double)length / 1048576.0), -1.0, null, F("Yaklaşık {0:0} saniye sürer, {1} civarı biter. Bu sırada ekran güncellenmez; iptal etmek için bilgisayardaki programı kullanın.", num, DateTime.Now.AddSeconds(num).ToString("HH:mm")), ThumbFor(deviceVideoJob.Source), force: true);
					_cancel = false;
					bool flag = UploadWithRetry(dev, deviceStorage, File.ReadAllBytes(deviceVideoPrep.LocalPath), text2, length);
					if (!flag && _skipKey != deviceVideoPrep.Key)
					{
						try
						{
							Thread.Sleep(2000);
							dev.DrainInput(300);
							dev.Hello();
						}
						catch (Exception __e9)
						{
							Log.Debug("DisplayService:1158", __e9);
						}
						if (FullOnDevice(deviceStorage, text2, length))
						{
							Log.Write("Yukleme onayi gelmedi ama dosya ekranda tam boyutta; oynatiliyor");
							flag = true;
						}
					}
					if (!flag)
					{
						bool flag2 = _skipKey == deviceVideoPrep.Key;
						if (!flag2)
						{
							_failedKey = deviceVideoPrep.Key;
						}
						Log.Write((!flag2) ? ("Video ekrana yuklenemedi: " + text2) : ("Yukleme iptal edildi: " + text2));
						try
						{
							dev.DrainInput(200);
							deviceStorage.DeleteFile(text2);
							DeviceVideoIndex.Remove(Path.GetFileName(text2));
						}
						catch (Exception __e10)
						{
							Log.Debug("DisplayService:1181", __e10);
						}
						if (!flag2)
						{
							SetVideo(VideoPhases.Failed, 0.0, "Video ekrana yüklenemedi; önceki video oynatılıyor. Tekrar denemek için videoyu yeniden seçin.");
							SendStatusScreen(dev, StatusKind.Error, T("Yüklenemedi"), F("{0} yüklenemedi", Path.GetFileName(deviceVideoJob.Source)), T("Ekran dosyayı kabul etmedi."), -1.0, null, T("Önceki video oynatılıyor. Tekrar denemek için videoyu bilgisayardan yeniden seçin."), ThumbFor(deviceVideoJob.Source), force: true);
							Sleep(3000);
						}
						_forceFull = true;
						if (PlayFallback(dev))
						{
							return true;
						}
						return false;
					}
					DeviceVideoIndex.Record(text, deviceVideoJob.Source);
					LogStorageDiag(dev, "yukledikten hemen sonra, oynatmadan once");
					// Dosya listesi oynatmadan once, ayni baglantida okunur. Eskiden sira bekleyen bir okuma olarak oynatma ve
					// tam katmandan SONRA calisiyor, ardindan baglanti tazelenip katman bir kez daha (~7 sn) gonderiliyordu.
					ReadStorageNow(dev);
				}
			}
			SetVideo(VideoPhases.Starting, 1.0, "Video başlatılıyor…");
			if (OverlayOnCarrier)
			{
				SendStatusScreen(dev, StatusKind.Working, T("Hazırlanıyor"), T("Tema yükleniyor"), (ThemeName == null) ? string.Empty : ThemeName(), -1.0, null, T("Birkaç saniye sürer. Ardından burada görünecek."), null, force: true);
			}
			string text3 = string.Empty;
			for (int i = 1; i <= 2; i++)
			{
				text3 = deviceStorage.PlayVideo(text2, 0);
				if (text3.IndexOf("success", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					break;
				}
				Thread.Sleep(1000);
			}
			if (text3.IndexOf("success", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				_playingRemote = text2;
				_playingKey = deviceVideoPrep.Key;
				_fallbackRemote = text2;
				// Oynatma sirasindaki depolama teshisi yalnizca ayrintili gunlukte (oynarken depolama komutu ekrani yavaslatir)
				_diagAt = Log.DebugOn ? DateTime.UtcNow.AddSeconds(15.0) : DateTime.MaxValue;
				_diagWhen = "oynatmadan 15 sn sonra";
				_lastSent = null;
				_lastOverlay = null;
				SetVideo(VideoPhases.Playing, 1.0, "Video ekranın kendi oynatıcısında oynuyor" + ((!text2.StartsWith("/mnt/SDCARD/video/")) ? "." : " (SD karttan)."));
				Interlocked.Increment(ref _shown);
				Log.Write("Video ekranda oynatiliyor: " + text2 + " (kaynak: " + deviceVideoJob.Source + ")");
				return true;
			}
			_failedKey = deviceVideoPrep.Key;
			SetVideo(VideoPhases.Failed, 0.0, "Ekran videoyu oynatmadı; bilgisayardan kare kare gönderiliyor.");
			Log.Write("Ekran videoyu oynatmadi: " + text2 + " yanit: " + text3);
			_forceFull = true;
			return false;
		}

		private bool PlayFallback(RevCDevice dev)
		{
			string fallbackRemote = _fallbackRemote;
			if (fallbackRemote == null)
			{
				return false;
			}
			if (_playingRemote == fallbackRemote)
			{
				return true;
			}
			try
			{
				DeviceStorage deviceStorage = new DeviceStorage(dev);
				if (deviceStorage.FileSize(fallbackRemote) <= 0)
				{
					_fallbackRemote = null;
					return false;
				}
				try
				{
					dev.ScreenOn();
				}
				catch (Exception __e11)
				{
					Log.Debug("DisplayService:1262", __e11);
				}
				string text = deviceStorage.PlayVideo(fallbackRemote, 0);
				if (text.IndexOf("success", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					_playingRemote = fallbackRemote;
					_playingKey = null;
					_lastSent = null;
					_lastOverlay = null;
					SetVideo(VideoPhases.Playing, 1.0, "Önceki video oynatılıyor.");
					Interlocked.Increment(ref _shown);
					Log.Write("Onceki videoya donuldu: " + fallbackRemote);
					return true;
				}
			}
			catch (Exception ex)
			{
				Log.Write("Onceki video oynatilamadi: " + ex.Message);
			}
			_fallbackRemote = null;
			return false;
		}

		private string ChooseTarget(RevCDevice dev, DeviceStorage st, DeviceStorage.StorageInfo info, string name, long bytes, string source, out bool userCancelled)
		{
			userCancelled = false;
			long num = DeviceSpaceModel.EstimateKb(bytes);
			string text = _config().VideoStorage ?? "otomatik";
			bool flag = info.SdTotal > 0;
			List<string> list = new List<string>();
			if (text == "sd" && flag)
			{
				list.Add("/mnt/SDCARD/video/");
			}
			if (text == "ic")
			{
				list.Add("/root/video/");
			}
			if (text == "otomatik")
			{
				if (flag && info.SdFree > info.FlashFree)
				{
					list.Add("/mnt/SDCARD/video/");
				}
				list.Add("/root/video/");
				if (flag && !list.Contains("/mnt/SDCARD/video/"))
				{
					list.Add("/mnt/SDCARD/video/");
				}
			}
			if (list.Count == 0)
			{
				list.Add("/root/video/");
			}
			if (!info.Valid)
			{
				return list[0] + name;
			}
			foreach (string item in list)
			{
				long num2 = ((!(item == "/mnt/SDCARD/video/")) ? info.FlashFree : info.SdFree);
				if (num2 - num >= MinFreeFor((!(item == "/mnt/SDCARD/video/")) ? info.FlashTotal : info.SdTotal))
				{
					return item + name;
				}
			}
			string text2 = list[0];
			SpaceRequest spaceRequest = new SpaceRequest();
			spaceRequest.NewName = Path.GetFileName(source);
			spaceRequest.NewSource = source;
			spaceRequest.NewBytes = bytes;
			spaceRequest.NewEstKb = num;
			spaceRequest.OnSd = text2 == "/mnt/SDCARD/video/";
			spaceRequest.FreeKb = ((!(text2 == "/mnt/SDCARD/video/")) ? info.FlashFree : info.SdFree);
			spaceRequest.MinFreeKb = MinFreeFor(spaceRequest.OnSd ? info.SdTotal : info.FlashTotal);
			SpaceRequest spaceRequest2 = spaceRequest;
			foreach (DeviceVideoFile item2 in ListDeviceVideos(dev, flag))
			{
				if (item2.OnSd == spaceRequest2.OnSd && item2.Name != name)
				{
					spaceRequest2.Files.Add(item2);
				}
			}
			Log.Write($"Ekranda yer az ({spaceRequest2.FreeKb} KB bos, video {num} KB); kullanicidan silinecek video secmesi isteniyor");
			SetVideo(VideoPhases.Starting, 0.0, "Ekranda yer az; silinecek videonun seçilmesi bekleniyor…");
			SendStatusScreen(dev, StatusKind.Working, T("Bekleniyor"), T("Ekranda yer az"), T("Silinecek videoyu bilgisayardan seçin."), -1.0, null, T("Seçim yapılana kadar ekrandan hiçbir şey silinmez."), ThumbFor(source), force: true);
			List<string> list2 = SpaceChooser?.Invoke(spaceRequest2);
			if (list2 == null)
			{
				userCancelled = true;
				Log.Write("Kullanici yer acmaktan vazgecti");
				return null;
			}
			for (int i = 0; i < list2.Count; i++)
			{
				string text3 = list2[i];
				SendStatusScreen(dev, StatusKind.Working, T("Hazırlanıyor"), T("Ekranda yer açılıyor"), F("Siliniyor: {0}", Path.GetFileName(text3)), (double)i / (double)list2.Count, F("{0} / {1} dosya", i, list2.Count), null, null, force: true);
				try
				{
					st.DeleteFile(text3);
					DeviceVideoIndex.Remove(Path.GetFileName(text3));
					Log.Write("Kullanicinin secimiyle silindi: " + text3);
				}
				catch (Exception __e20)
				{
					Log.Debug("DisplayService:1692", __e20);
				}
				if (text3 == _playingRemote)
				{
					_playingRemote = null;
				}
			}
			DeviceStorage.StorageInfo storage = st.GetStorage();
			long num3 = ((!(text2 == "/mnt/SDCARD/video/")) ? storage.FlashFree : storage.SdFree);
			if (!storage.Valid || num3 >= num + 16)
			{
				return text2 + name;
			}
			return null;
		}

		private int CleanupOwnFiles(RevCDevice dev, DeviceStorage st, string keep)
		{
			int num = 0;
			List<string> list = new List<string>();
			string[] array = new string[3] { "/root/video/", "/root/img/", "/mnt/SDCARD/video/" };
			foreach (string text in array)
			{
				if (!st.ListDir(text, out var _, out var files))
				{
					continue;
				}
				foreach (string item in files)
				{
					if (item.StartsWith("ep_") && item != keep)
					{
						list.Add(text + item);
					}
				}
			}
			for (int j = 0; j < list.Count; j++)
			{
				SendStatusScreen(dev, StatusKind.Working, T("Hazırlanıyor"), T("Ekranda yer açılıyor"), F("Eski video siliniyor: {0}", Path.GetFileName(list[j])), (double)j / (double)list.Count, F("{0} / {1} dosya", j, list.Count), null, null, force: true);
				try
				{
					st.DeleteFile(list[j]);
					num++;
				}
				catch (Exception __e21)
				{
					Log.Debug("DisplayService:1736", __e21);
				}
			}
			if (list.Count > 0)
			{
				SendStatusScreen(dev, StatusKind.Working, T("Hazırlanıyor"), T("Ekranda yer açılıyor"), T("Eski videolar silindi."), 1.0, F("{0} / {1} dosya", list.Count, list.Count), null, null, force: true);
			}
			if (num > 0)
			{
				Log.Write("Ekrandan " + num + " eski dosya silindi (yalnizca guncel video tutuluyor)");
				Thread.Sleep(500);
			}
			return num;
		}

		private static bool FullOnDevice(DeviceStorage st, string remote, long localLen)
		{
			try
			{
				return st.FileSize(remote) == localLen;
			}
			catch
			{
				return false;
			}
		}

		private bool UploadWithRetry(RevCDevice dev, DeviceStorage st, byte[] data, string remote, long localLen)
		{
			Log.Write($"Video ekrana yükleniyor: {remote} ({(double)localLen / 1048576.0:0.0} MB)");
			List<string> trace = new List<string>();
			Action<string> trace2 = st.Trace;
			st.Trace = delegate(string s)
			{
				lock (trace)
				{
					trace.Add(DateTime.Now.ToString("HH:mm:ss") + " " + s);
					if (trace.Count > 30)
					{
						trace.RemoveAt(0);
					}
				}
			};
			try
			{
				return UploadAttempts(dev, st, data, remote, localLen, trace);
			}
			finally
			{
				st.Trace = trace2;
			}
		}

		private bool UploadAttempts(RevCDevice dev, DeviceStorage st, byte[] data, string remote, long localLen, List<string> trace)
		{
			for (int i = 1; i <= 3; i++)
			{
				if (_stop)
				{
					break;
				}
				if (_cancel || (_currentKey != null && _skipKey == _currentKey))
				{
					Log.Write("Yukleme iptal edildi; yeniden denenmeyecek");
					return false;
				}
				if (i > 1)
				{
					Log.Write("Yukleme yeniden deneniyor (" + i + "/3)");
					Thread.Sleep(1500);
					dev.DrainInput(200);
					string text = dev.Hello();
					if (!text.StartsWith("chs_"))
					{
						Thread.Sleep(2000);
						dev.DrainInput(300);
					}
					try
					{
						dev.ScreenOn();
					}
					catch (Exception __e22)
					{
						Log.Debug("DisplayService:1818", __e22);
					}
					Thread.Sleep(300);
					if (FullOnDevice(st, remote, localLen))
					{
						Log.Write("Onceki deneme tamamlanmis: dosya ekranda tam boyutta, yeniden gonderilmiyor");
						return true;
					}
				}
				int a = i;
				Func<double, string> txt = (double v) => $"Video ekrana yükleniyor… %{v * 100.0:0}" + ((a <= 1) ? string.Empty : (" (deneme " + a + ")"));
				SetVideo(VideoPhases.Uploading, 0.0, txt(0.0));
				string key = _currentKey;
				bool flag;
				try
				{
					flag = st.Upload(data, remote, delegate(double v)
					{
						SetVideo(VideoPhases.Uploading, v, txt(v));
					}, () => key != null && _skipKey == key);
				}
				catch (UploadCancelledException)
				{
					throw;
				}
				catch (Exception ex2)
				{
					flag = false;
					lock (trace)
					{
						trace.Add("hata: " + ex2.Message);
					}
				}
				if (flag)
				{
					return true;
				}
				lock (trace)
				{
					Log.Write("Yukleme denemesi " + i + " basarisiz; ekranin yanitlari:\n  " + string.Join("\n  ", trace.ToArray()));
				}
				lock (trace)
				{
					trace.Clear();
				}
				if (FullOnDevice(st, remote, localLen))
				{
					Log.Write("Yukleme onayi gelmedi ama dosya ekranda tam boyutta, devam ediliyor");
					return true;
				}
			}
			return false;
		}

		public bool UploadFileForUser(RevCDevice dev, string localPath, string remote, Action<double> progress)
		{
			try
			{
				dev.ScreenOn();
			}
			catch (Exception __e23)
			{
				Log.Debug("DisplayService:1879", __e23);
			}
			_playingRemote = null;
			_fullFramesOnly = true;
			Thread.Sleep(300);
			DeviceStorage deviceStorage = new DeviceStorage(dev);
			byte[] array = File.ReadAllBytes(localPath);
			_cancel = false;
			bool flag = deviceStorage.Upload(array, remote, progress, () => _cancel);
			if (!flag && deviceStorage.FileSize(remote) == array.Length)
			{
				flag = true;
			}
			return flag;
		}

		public void RestartDeviceVideo()
		{
			string why = "?";
			try
			{
				System.Reflection.MethodBase m = new StackTrace(1, false).GetFrame(0).GetMethod();
				why = m.DeclaringType.Name + "." + m.Name;
			}
			catch
			{
			}
			_commands.Enqueue(delegate(RevCDevice d)
			{
				_lastOverlay = null;
				_overlayLogs = 0;
				if (_playingRemote != null)
				{
					try
					{
						d.ScreenOn();
					}
					catch (Exception __e24)
					{
						Log.Debug("DisplayService:1908", __e24);
					}
					_playingRemote = null;
				}
				_failedKey = null;
				Log.Write("Video ayarlari degisti; ekrandaki video yeniden baslatiliyor (" + why + ")");
			});
		}

		public void CancelTransfer()
		{
			_cancel = true;
			string currentKey = _currentKey;
			if (currentKey != null && TransferActive)
			{
				_skipKey = currentKey;
				DeviceVideoCache.Cancel(currentKey);
				Log.Write("Video hazirlama/yukleme iptal istendi.");
			}
		}

		public void ClearCancel()
		{
			_skipKey = null;
			_cancel = false;
			_failedKey = null;
		}

		private void StopVideoAndShowFrame(RevCDevice dev)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			List<string> list = new List<string>();
			try
			{
				if (_playingRemote != null)
				{
					_lastOverlay = null;
					try
					{
						dev.ScreenOn();
					}
					catch (Exception __e26)
					{
						Log.Debug("DisplayService:2365", __e26);
					}
					_playingRemote = null;
					_fullFramesOnly = true;
					Thread.Sleep(350);
					try
					{
						dev.DrainInput(150);
					}
					catch (Exception __e27)
					{
						Log.Debug("DisplayService:2375", __e27);
					}
					list.Add("oynatici durdu " + stopwatch.ElapsedMilliseconds + " ms");
				}
				SetVideo(VideoPhases.None, 0.0, null);
				if (!_paused)
				{
					int[] frame;
					using (Bitmap logical = _render())
					{
						frame = ToPhysical(logical, _orientation());
					}
					_lastSent = null;
					Push(dev, frame, fast: false, video: false);
					list.Add("tema karesi " + stopwatch.ElapsedMilliseconds + " ms");
				}
			}
			catch (Exception ex)
			{
				list.Add("hata: " + ex.Message);
			}
			Log.Write("Video silinmeden once ekran temaya gecirildi (" + string.Join(", ", list) + ")");
		}

		private void StopDeviceVideo(RevCDevice dev)
		{
			_lastOverlay = null;
			_fullFramesOnly = true;
			try
			{
				dev.ScreenOn();
			}
			catch (Exception __e28)
			{
				Log.Debug("DisplayService:2408", __e28);
			}
			_playingRemote = null;
			_lastSent = null;
			_forceFull = true;
			Log.Write("Ekrandaki video durduruldu");
			// Baska bir video yuklenip oynatilacaksa baglanti tazelenmez: eskiden bu bayrak yukleme ve tam katman boyunca
			// bekleyip sonra baglantiyi kesiyor, katman bir kez daha (~7 sn) gonderiliyordu (03.12 test 4 gunlugu)
			if (NeedsFreshLinkAfterStorage())
			{
				_forceReconnect = true;
			}
		}
	}
}
