using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Panelix.Display
{
	public static class DeviceVideoCache
	{
		private static readonly object Lock = new object();

		private static readonly Dictionary<string, DeviceVideoPrep> Jobs = new Dictionary<string, DeviceVideoPrep>();

		private static string _memoId;

		private static string _memoKey;

		private static DateTime _memoAt;

		public static string KeyFor(DeviceVideoJob job)
		{
			string text = job.Source + "|" + job.Rotate + "|" + job.SrcRotate;
			lock (Lock)
			{
				if (text == _memoId && (DateTime.UtcNow - _memoAt).TotalSeconds < 2.0)
				{
					return _memoKey;
				}
			}
			string text2 = KeyForUncached(job);
			lock (Lock)
			{
				_memoId = text;
				_memoKey = text2;
				_memoAt = DateTime.UtcNow;
				return text2;
			}
		}

		private static string KeyForUncached(DeviceVideoJob job)
		{
			FileInfo fileInfo = new FileInfo(job.Source);
			string s = fileInfo.FullName.ToLowerInvariant() + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks + "|" + job.Rotate + ((job.SrcRotate == 0) ? string.Empty : ("|s" + job.SrcRotate)) + "|v1";
			using (SHA1 sHA = SHA1.Create())
			{
				byte[] array = sHA.ComputeHash(Encoding.UTF8.GetBytes(s));
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < 6; i++)
				{
					stringBuilder.Append(array[i].ToString("x2"));
				}
				return stringBuilder.ToString();
			}
		}

		public static List<string> AllKeys(string source)
		{
			List<string> list = new List<string>();
			int[] array = new int[4] { 0, 90, 180, 270 };
			foreach (int rotate in array)
			{
				int[] array2 = new int[4] { 0, 90, 180, 270 };
				foreach (int srcRotate in array2)
				{
					try
					{
						list.Add(KeyFor(new DeviceVideoJob
						{
							Source = source,
							Rotate = rotate,
							SrcRotate = srcRotate
						}));
					}
					catch (Exception __e1)
					{
						Log.Debug("DeviceVideoCache:77", __e1);
					}
				}
			}
			return list;
		}

		public static void Forget(string source)
		{
			foreach (string item in AllKeys(source))
			{
				lock (Lock)
				{
					if (Jobs.TryGetValue(item, out var value) && !value.Ready && value.Error == null)
					{
						continue;
					}
					Jobs.Remove(item);
					goto IL_0075;
				}
				IL_0075:
				try
				{
					string path = Path.Combine(AppPaths.Cache, "ep_" + item + ".mp4");
					if (File.Exists(path))
					{
						File.Delete(path);
					}
				}
				catch (Exception __e2)
				{
					Log.Debug("DeviceVideoCache:107", __e2);
				}
			}
		}

		public static DeviceVideoPrep Prepare(DeviceVideoJob job)
		{
			string text;
			try
			{
				text = KeyFor(job);
			}
			catch (Exception ex)
			{
				DeviceVideoPrep deviceVideoPrep = new DeviceVideoPrep();
				deviceVideoPrep.Error = ex.Message;
				return deviceVideoPrep;
			}
			lock (Lock)
			{
				if (Jobs.TryGetValue(text, out var p))
				{
					if (!p.Cancel)
					{
						return p;
					}
					// Iptal edilmis is: video yeniden secildiyse bastan baslar
					Jobs.Remove(text);
				}
				p = new DeviceVideoPrep
				{
					Key = text,
					LocalPath = Path.Combine(AppPaths.Cache, "ep_" + text + ".mp4"),
					RemotePath = "/root/video/ep_" + text + ".mp4"
				};
				Jobs[text] = p;
				if (File.Exists(p.LocalPath) && new FileInfo(p.LocalPath).Length > 0)
				{
					p.Progress = 1.0;
					p.Ready = true;
					return p;
				}
				Thread thread = new Thread((ThreadStart)delegate
				{
					try
					{
						Directory.CreateDirectory(AppPaths.Cache);
						Log.Write("Video ekran için hazırlanıyor: " + job.Source);
						Stopwatch stopwatch = Stopwatch.StartNew();
						VideoTranscoder.Convert(job.Source, p.LocalPath, job.Rotate, delegate(double v)
						{
							p.Progress = v;
						}, job.SrcRotate, () => p.Cancel);
						Log.Write($"Video hazır: {p.LocalPath} ({(double)new FileInfo(p.LocalPath).Length / 1048576.0:0.0} MB, {stopwatch.Elapsed.TotalSeconds:0.0} sn)");
						p.Ready = true;
					}
					catch (OperationCanceledException)
					{
						Log.Write("Video hazirlama iptal edildi: " + job.Source);
					}
					catch (Exception ex2)
					{
						p.Error = ex2.Message;
						Log.Write("Video ekran için hazırlanamadı (" + job.Source + "): " + ex2);
					}
				});
				thread.IsBackground = true;
				thread.Name = "Video hazirlama";
				// R06: kodlama oyunun ve ekran aktariminin onune gecmesin
				thread.Priority = ThreadPriority.BelowNormal;
				Thread thread2 = thread;
				thread2.SetApartmentState(ApartmentState.MTA);
				thread2.Start();
				return p;
			}
		}

		/// <summary>Hazirlanmakta olan isi durdurur (Iptal dugmesi).</summary>
		public static void Cancel(string key)
		{
			lock (Lock)
			{
				if (key != null && Jobs.TryGetValue(key, out var value) && !value.Ready)
				{
					value.Cancel = true;
				}
			}
		}

		public static void Forget(DeviceVideoPrep p)
		{
			lock (Lock)
			{
				if (p != null && p.Key != null)
				{
					Jobs.Remove(p.Key);
				}
			}
		}
	}
}
