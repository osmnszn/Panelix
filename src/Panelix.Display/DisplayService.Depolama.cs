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
	// DisplayService: ekran bellegi ve SD kart okuma, yer secimi (R18: tek dosya bolundu; davranis ayni)
	public partial class DisplayService
	{
		/// <summary>
		/// R17: yukleme sonrasi bos kalmasi gereken yer (KB): toplamin %10'u, en az 300 KB, en fazla 1 GB.
		/// Dolu bellekte ekranin dosya sistemi yavasliyor. Esik cihazda olculmedi (dogrulanmali).
		/// </summary>
		public static long MinFreeFor(long totalKb)
		{
			return Math.Max(300L, Math.Min(totalKb / 10, 1048576L));
		}

		public void RefreshStorage(int delayMs = 0, Action<StorageSnapshot> done = null)
		{
			lock (_storLock)
			{
				if (done != null)
				{
					_storWaiters.Add(done);
				}
				if (_storBusy)
				{
					return;
				}
				_storBusy = true;
			}
			Action<StorageSnapshot> finish = delegate(StorageSnapshot snap)
			{
				List<Action<StorageSnapshot>> list;
				lock (_storLock)
				{
					_storBusy = false;
					list = new List<Action<StorageSnapshot>>(_storWaiters);
					_storWaiters.Clear();
				}
				foreach (Action<StorageSnapshot> item in list)
				{
					try
					{
						item(snap);
					}
					catch (Exception __e12)
					{
						Log.Debug("DisplayService:1315", __e12);
					}
				}
				Action storageChanged = this.StorageChanged;
				if (storageChanged != null)
				{
					try
					{
						storageChanged();
					}
					catch (Exception __e13)
					{
						Log.Debug("DisplayService:1326", __e13);
					}
				}
			};
			if (!Connected)
			{
				StorageSnapshot storageSnapshot = LastStorage ?? new StorageSnapshot();
				StorageSnapshot storageSnapshot2 = new StorageSnapshot();
				storageSnapshot2.Info = storageSnapshot.Info;
				storageSnapshot2.Files = storageSnapshot.Files;
				storageSnapshot2.At = storageSnapshot.At;
				storageSnapshot2.Error = "Ekran bağlı değil.";
				StorageSnapshot obj = (LastStorage = storageSnapshot2);
				finish(obj);
				return;
			}
			RunOnDevice(delegate(RevCDevice dev)
			{
				if (delayMs > 0)
				{
					Thread.Sleep(delayMs);
				}
				StorageSnapshot lastStorage = ReadStorage(dev);
				LastStorage = lastStorage;
			}, delegate(Exception err)
			{
				if (err != null)
				{
					StorageSnapshot storageSnapshot4 = LastStorage ?? new StorageSnapshot();
					LastStorage = new StorageSnapshot
					{
						Info = storageSnapshot4.Info,
						Files = storageSnapshot4.Files,
						At = storageSnapshot4.At,
						Error = err.Message
					};
				}
				finish(LastStorage);
			});
		}

		/// <summary>Ekran is parcacigindan, zaten acik baglantida depolamayi okur ve arayuze bildirir.</summary>
		private void ReadStorageNow(RevCDevice dev)
		{
			try
			{
				dev.DrainInput(200);
				LastStorage = ReadStorage(dev);
			}
			catch (Exception ex)
			{
				Log.Write("Yukleme sonrasi depolama okunamadi: " + ex.Message);
				return;
			}
			try
			{
				this.StorageChanged?.Invoke();
			}
			catch (Exception e)
			{
				Log.Debug("ReadStorageNow", e);
			}
		}

		/// <summary>
		/// Depolama komutlarindan sonra baglanti tazelenmeli mi: yalnizca bilgisayardan kare gonderilecekse.
		/// Ekranin kendi oynaticisiyla video baslatilacaksa gerek yok (yukleme de ayni baglantida oynatiyor).
		/// </summary>
		private bool NeedsFreshLinkAfterStorage()
		{
			if (_playingRemote != null || _paused)
			{
				return false;
			}
			try
			{
				return DeviceVideoRequest == null || DeviceVideoRequest() == null;
			}
			catch
			{
				return true;
			}
		}

		private bool ReadStorageAtConnect(RevCDevice dev)
		{
			StorageSnapshot lastStorage = LastStorage;
			if (_paused || (lastStorage != null && lastStorage.Error == null && (DateTime.Now - lastStorage.At).TotalMinutes < 10.0))
			{
				return false;
			}
			if ((DateTime.Now - _connectReadAt).TotalMinutes < 10.0)
			{
				return false;
			}
			lock (_storLock)
			{
				if (_storBusy)
				{
					return false;
				}
				_storBusy = true;
			}
			_connectReadAt = DateTime.Now;
			DateTime now = DateTime.Now;
			try
			{
				dev.DrainInput(200);
				LastStorage = ReadStorage(dev);
				Log.Write($"Acilista ekrandaki dosyalar okundu ({LastStorage.Files.Count} dosya, {(DateTime.Now - now).TotalSeconds:0.0} sn)");
			}
			catch (Exception ex)
			{
				StorageSnapshot storageSnapshot = LastStorage ?? new StorageSnapshot();
				LastStorage = new StorageSnapshot
				{
					Info = storageSnapshot.Info,
					Files = storageSnapshot.Files,
					At = storageSnapshot.At,
					Error = ex.Message
				};
				Log.Write("Acilista ekran dosyalari okunamadi: " + ex.Message);
			}
			finally
			{
				List<Action<StorageSnapshot>> list;
				lock (_storLock)
				{
					_storBusy = false;
					list = new List<Action<StorageSnapshot>>(_storWaiters);
					_storWaiters.Clear();
				}
				foreach (Action<StorageSnapshot> item in list)
				{
					try
					{
						item(LastStorage);
					}
					catch (Exception __e14)
					{
						Log.Debug("DisplayService:1422", __e14);
					}
				}
				Action storageChanged = this.StorageChanged;
				if (storageChanged != null)
				{
					try
					{
						storageChanged();
					}
					catch (Exception __e15)
					{
						Log.Debug("DisplayService:1433", __e15);
					}
				}
				_lastSent = null;
				_forceFull = true;
				try
				{
					dev.DrainInput(200);
				}
				catch (Exception __e16)
				{
					Log.Debug("DisplayService:1443", __e16);
				}
			}
			return true;
		}

		private StorageSnapshot ReadStorage(RevCDevice dev)
		{
			DeviceStorage deviceStorage = new DeviceStorage(dev);
			StorageSnapshot storageSnapshot = new StorageSnapshot();
			storageSnapshot.At = DateTime.Now;
			storageSnapshot.Info = deviceStorage.GetStorage();
			StorageSnapshot storageSnapshot2 = storageSnapshot;
			List<string> list = new List<string>();
			list.Add("/root/video/");
			list.Add("/root/img/");
			List<string> list2 = list;
			if (storageSnapshot2.Info.SdTotal > 0)
			{
				list2.Add("/mnt/SDCARD/video/");
				list2.Add("/mnt/SDCARD/img/");
			}
			foreach (string d in list2)
			{
				if (!deviceStorage.ListDir(d, out var _, out var files))
				{
					continue;
				}
				foreach (string f in files)
				{
					long num = -1L;
					DeviceFileEntry deviceFileEntry = ((LastStorage == null) ? null : LastStorage.Files.FirstOrDefault((DeviceFileEntry x) => x.Path == d + f && x.Size > 0));
					num = ((deviceFileEntry == null || !(d + f != _playingRemote)) ? deviceStorage.FileSize(d + f) : deviceFileEntry.Size);
					bool flag = Array.IndexOf(VideoExts, Path.GetExtension(f).ToLowerInvariant()) >= 0;
					if (num == 0 && flag && f.StartsWith("ep_") && d + f != _playingRemote)
					{
						try
						{
							deviceStorage.DeleteFile(d + f);
							DeviceVideoIndex.Remove(f);
							Log.Write("Yarim kalmis dosya temizlendi: " + d + f);
						}
						catch (Exception __e17)
						{
							Log.Debug("DisplayService:1486", __e17);
						}
					}
					else
					{
						storageSnapshot2.Files.Add(new DeviceFileEntry
						{
							Dir = d,
							Name = f,
							Size = num,
							OnSd = d.StartsWith("/mnt/SDCARD"),
							IsVideo = flag
						});
					}
				}
			}
			try
			{
				IEnumerable<string> enumerable = ((CandidateSources == null) ? null : CandidateSources());
				if (enumerable != null)
				{
					DeviceVideoIndex.Resolve(storageSnapshot2.Files.Select((DeviceFileEntry x) => x.Name), enumerable);
				}
			}
			catch (Exception __e18)
			{
				Log.Debug("DisplayService:1511", __e18);
			}
			HashSet<string> hashSet = new HashSet<string>(_config().FavoriteVideos ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
			foreach (DeviceFileEntry file in storageSnapshot2.Files)
			{
				DeviceVideoIndex.Entry entry = DeviceVideoIndex.Get(file.Name);
				if (entry != null)
				{
					file.Source = entry.Source;
					file.Uploaded = entry.Uploaded;
				}
				file.Favorite = file.Source != null && hashSet.Contains(file.Source);
			}
			if (storageSnapshot2.Info.Valid)
			{
				Log.Write($"Depolama: ic {storageSnapshot2.Info.FlashUsed}/{storageSnapshot2.Info.FlashTotal} KB dolu (bos {storageSnapshot2.Info.FlashFree} KB), dosyalar {(double)storageSnapshot2.FilesBytes(sd: false) / 1024.0:0} KB, {storageSnapshot2.Files.Count} dosya");
			}
			return storageSnapshot2;
		}

		private DeviceStorage.StorageInfo LogStorageDiag(RevCDevice dev, string when)
		{
			DeviceStorage.StorageInfo storageInfo = null;
			try
			{
				DeviceStorage deviceStorage = new DeviceStorage(dev);
				storageInfo = deviceStorage.GetStorage();
				Log.Write($"Depolama ({when}): ic {storageInfo.FlashUsed}/{storageInfo.FlashTotal} KB dolu, bos {storageInfo.FlashFree} KB");
				return storageInfo;
			}
			catch (Exception ex)
			{
				Log.Write("Depolama teshisi basarisiz: " + ex.Message);
				return storageInfo;
			}
		}

		public List<DeviceVideoFile> ListDeviceVideos(RevCDevice dev, bool includeSd = true)
		{
			DeviceStorage deviceStorage = new DeviceStorage(dev);
			List<DeviceVideoFile> list = new List<DeviceVideoFile>();
			List<string> list2 = new List<string>();
			list2.Add("/root/video/");
			List<string> list3 = list2;
			if (includeSd)
			{
				DeviceStorage.StorageInfo storage = deviceStorage.GetStorage();
				if (storage.SdTotal > 0)
				{
					list3.Add("/mnt/SDCARD/video/");
				}
			}
			HashSet<string> hashSet = new HashSet<string>(_config().FavoriteVideos ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
			foreach (string item in list3)
			{
				if (!deviceStorage.ListDir(item, out var _, out var files))
				{
					continue;
				}
				foreach (string item2 in files)
				{
					string value = Path.GetExtension(item2).ToLowerInvariant();
					if (Array.IndexOf(VideoExts, value) < 0)
					{
						continue;
					}
					DeviceVideoIndex.Entry entry = DeviceVideoIndex.Get(item2);
					long num = deviceStorage.FileSize(item + item2);
					if (num == 0 && item2.StartsWith("ep_") && item + item2 != _playingRemote)
					{
						try
						{
							deviceStorage.DeleteFile(item + item2);
							DeviceVideoIndex.Remove(item2);
							Log.Write("Yarim kalmis dosya temizlendi: " + item + item2);
						}
						catch (Exception __e19)
						{
							Log.Debug("DisplayService:1588", __e19);
						}
						continue;
					}
					DeviceVideoFile deviceVideoFile = new DeviceVideoFile();
					deviceVideoFile.Remote = item + item2;
					deviceVideoFile.Name = item2;
					deviceVideoFile.OnSd = item == "/mnt/SDCARD/video/";
					deviceVideoFile.Bytes = Math.Max(0L, num);
					DeviceVideoFile deviceVideoFile2 = deviceVideoFile;
					deviceVideoFile2.EstKb = DeviceSpaceModel.EstimateKb(deviceVideoFile2.Bytes);
					if (entry != null)
					{
						deviceVideoFile2.Source = entry.Source;
						deviceVideoFile2.Uploaded = entry.Uploaded;
					}
					deviceVideoFile2.Favorite = deviceVideoFile2.Source != null && hashSet.Contains(deviceVideoFile2.Source);
					list.Add(deviceVideoFile2);
				}
			}
			return list;
		}
	}
}
