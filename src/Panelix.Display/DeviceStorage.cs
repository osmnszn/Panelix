using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Panelix.Display
{
	public sealed class DeviceStorage
	{
		public sealed class StorageInfo
		{
			public long FlashTotal;

			public long FlashUsed;

			public long FlashFree;

			public long SdTotal;

			public long SdUsed;

			public long SdFree;

			public bool Valid;
		}

		public const byte CmdDelete = 102;

		public const byte CmdQueryStorage = 100;

		public const byte CmdQueryDir = 101;

		public const byte CmdGetFileSize = 110;

		public const byte CmdUpload = 111;

		public const byte CmdPlayVideo = 120;

		private readonly RevCDevice _dev;

		public Action<string> Trace = delegate
		{
		};

		public int UploadVariant;

		public byte UploadFlag;

		public int ChunkBytes = 62250;

		public int ChunkDelayMs;

		public static readonly string[] MediaDirs = new string[4] { "/root/video/", "/root/img/", "/mnt/SDCARD/video/", "/mnt/SDCARD/img/" };

		public DeviceStorage(RevCDevice dev)
		{
			_dev = dev;
		}

		public static byte[] Packet(byte cmd, uint param, byte[] payload, byte flag = 0)
		{
			MemoryStream memoryStream = new MemoryStream();
			memoryStream.WriteByte(cmd);
			memoryStream.WriteByte(239);
			memoryStream.WriteByte(105);
			memoryStream.WriteByte((byte)(param >> 24));
			memoryStream.WriteByte((byte)(param >> 16));
			memoryStream.WriteByte((byte)(param >> 8));
			memoryStream.WriteByte((byte)param);
			memoryStream.WriteByte(flag);
			memoryStream.WriteByte(0);
			memoryStream.WriteByte(0);
			if (payload != null)
			{
				memoryStream.Write(payload, 0, payload.Length);
			}
			return RevCProtocol.Pad(memoryStream.ToArray(), 0);
		}

		private static byte[] Ascii(string s)
		{
			return Encoding.ASCII.GetBytes(s);
		}

		public static string Show(byte[] r)
		{
			if (r == null || r.Length == 0)
			{
				return "(yanıt yok)";
			}
			int num = r.Length;
			while (num > 0 && r[num - 1] == 0)
			{
				num--;
			}
			StringBuilder stringBuilder = new StringBuilder();
			for (int i = 0; i < num; i++)
			{
				stringBuilder.Append((char)((r[i] < 32 || r[i] >= 127) ? 46 : r[i]));
			}
			string text = BitConverter.ToString(r, 0, Math.Min(num, 48)).Replace("-", " ");
			return string.Concat(r.Length, " bayt: \"", stringBuilder, "\"  [", text, (num <= 48) ? string.Empty : " …", "]");
		}

		private static string Text(byte[] r)
		{
			if (r == null)
			{
				return string.Empty;
			}
			StringBuilder stringBuilder = new StringBuilder();
			foreach (byte b in r)
			{
				if (b >= 32 && b < 127)
				{
					stringBuilder.Append((char)b);
				}
			}
			return stringBuilder.ToString();
		}

		private byte[] Send(string what, byte[] pkt, int waitMs)
		{
			int num = _dev.DrainInput(80);
			if (num > 0)
			{
				Trace("(önceki yanıttan kalan " + num + " bayt atıldı)");
			}
			_dev.WriteRaw(pkt);
			byte[] array = _dev.ReadRaw(8192, waitMs, 250);
			Trace(what + " -> " + Show(array));
			return array;
		}

		public string SendExpect(string what, byte[] pkt, string expect, int totalMs)
		{
			int num = _dev.DrainInput(80);
			if (num > 0)
			{
				Trace("(önceki yanıttan kalan " + num + " bayt atıldı)");
			}
			_dev.WriteRaw(pkt);
			StringBuilder stringBuilder = new StringBuilder();
			Stopwatch stopwatch = Stopwatch.StartNew();
			int num2 = 0;
			while (stopwatch.ElapsedMilliseconds < totalMs)
			{
				byte[] array = _dev.ReadRaw(8192, 300, 100);
				num2 += array.Length;
				stringBuilder.Append(Text(array));
				if (expect != null && stringBuilder.ToString().IndexOf(expect, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					break;
				}
			}
			Trace(string.Concat(what, " -> ", num2, " bayt, metin: \"", stringBuilder, "\" (", stopwatch.ElapsedMilliseconds, " ms)"));
			return stringBuilder.ToString();
		}

		public string QueryStorage()
		{
			return Text(Send("Depolama sorgusu (0x64)", Packet(100, 1u, null, 0), 1500));
		}

		public string GetFileSize(string path)
		{
			byte[] array = Ascii(path);
			return Text(Send("Dosya boyutu (0x6E) " + path, Packet(110, (uint)array.Length, array, 0), 1500));
		}

		public byte[] UploadStartPacket(string remotePath, int size, int variant)
		{
			byte[] array = Ascii(remotePath);
			byte[] array2 = new byte[array.Length + 4];
			Buffer.BlockCopy(array, 0, array2, 0, array.Length);
			byte[] bytes = BitConverter.GetBytes((uint)size);
			if (variant == 2)
			{
				Array.Reverse(bytes);
			}
			Buffer.BlockCopy(bytes, 0, array2, array.Length, 4);
			uint param = (uint)((variant != 1) ? array.Length : array2.Length);
			return Packet(111, param, array2, UploadFlag);
		}

		public bool Upload(byte[] data, string remotePath, Action<double> progress = null, Func<bool> cancel = null)
		{
			string text = SendExpect("Yükleme başlat (0x6F, biçim " + UploadVariant + ") " + remotePath + " (" + data.Length + " bayt)", UploadStartPacket(remotePath, data.Length, UploadVariant), "success", 5000);
			if (text.IndexOf("success", StringComparison.OrdinalIgnoreCase) < 0)
			{
				Trace("Ekran yüklemeyi kabul etmedi.");
				return false;
			}
			byte[] array = RevCProtocol.Pad(RevCProtocol.Interleave(data), 0);
			Stopwatch stopwatch = Stopwatch.StartNew();
			int num = Math.Max(1, ChunkBytes);
			for (int i = 0; i < array.Length; i += num)
			{
				int num2 = Math.Min(num, array.Length - i);
				byte[] array2 = new byte[num2];
				Buffer.BlockCopy(array, i, array2, 0, num2);
				if (cancel != null && cancel())
				{
					throw new UploadCancelledException(remotePath);
				}
				_dev.WriteRaw(array2);
				if (ChunkDelayMs > 0)
				{
					Thread.Sleep(ChunkDelayMs);
				}
				progress?.Invoke((double)(i + num2) / (double)array.Length);
			}
			double num3 = Math.Max(0.001, stopwatch.Elapsed.TotalSeconds);
			Trace($"Veri gönderildi: {(double)array.Length / 1048576.0:0.0} MB, {num3:0.0} sn, {(double)array.Length / 1048576.0 / num3:0.0} MB/sn");
			StringBuilder stringBuilder = new StringBuilder();
			Stopwatch stopwatch2 = Stopwatch.StartNew();
			while (stopwatch2.ElapsedMilliseconds < 30000)
			{
				byte[] r = _dev.ReadRaw(4096, 500, 200);
				stringBuilder.Append(Text(r));
				if (stringBuilder.ToString().IndexOf("done", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					break;
				}
			}
			Trace(string.Concat("Yükleme sonu -> \"", stringBuilder, "\" (", stopwatch2.ElapsedMilliseconds, " ms)"));
			return stringBuilder.ToString().IndexOf("done", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		public StorageInfo GetStorage()
		{
			StorageInfo storageInfo = new StorageInfo();
			string text = QueryStorage();
			string[] array = text.Split('-');
			long[] array2 = new long[6];
			int num = 0;
			string[] array3 = array;
			foreach (string text2 in array3)
			{
				if (num < 6 && long.TryParse(text2.Trim(), out var result))
				{
					array2[num++] = result;
				}
			}
			if (num >= 3)
			{
				storageInfo.Valid = true;
				storageInfo.FlashTotal = array2[0];
				storageInfo.FlashUsed = array2[1];
				storageInfo.FlashFree = array2[2];
				storageInfo.SdTotal = array2[3];
				storageInfo.SdUsed = array2[4];
				storageInfo.SdFree = array2[5];
				if (storageInfo.SdTotal > 0 && storageInfo.SdTotal < 100000)
				{
					storageInfo.SdTotal *= 1024L;
					storageInfo.SdUsed *= 1024L;
					storageInfo.SdFree *= 1024L;
				}
			}
			return storageInfo;
		}

		public bool ListDir(string dir, out List<string> dirs, out List<string> files)
		{
			dirs = new List<string>();
			files = new List<string>();
			byte[] array = Ascii(dir);
			string text = SendExpect("Klasör (0x65) " + dir, Packet(101, (uint)array.Length, array, 0), null, 1200);
			int num = text.IndexOf("result:", StringComparison.Ordinal);
			if (num < 0)
			{
				return false;
			}
			text = text.Substring(num + 7);
			int num2 = text.IndexOf("dir:", StringComparison.Ordinal);
			int num3 = text.IndexOf("file:", StringComparison.Ordinal);
			if (num2 >= 0)
			{
				string text2 = ((num3 <= num2) ? text.Substring(num2 + 4) : text.Substring(num2 + 4, num3 - num2 - 4));
				string[] array2 = text2.Split('/');
				foreach (string text3 in array2)
				{
					if (text3.Trim().Length > 0 && text3 != "." && text3 != "..")
					{
						dirs.Add(text3.Trim());
					}
				}
			}
			if (num3 >= 0)
			{
				string[] array3 = text.Substring(num3 + 5).Split('/');
				foreach (string text4 in array3)
				{
					if (text4.Trim().Length > 0)
					{
						files.Add(text4.Trim());
					}
				}
			}
			return true;
		}

		public long FileSize(string path)
		{
			string fileSize = GetFileSize(path);
			StringBuilder stringBuilder = new StringBuilder();
			string text = fileSize;
			foreach (char c in text)
			{
				if (char.IsDigit(c))
				{
					stringBuilder.Append(c);
				}
				else if (stringBuilder.Length > 0)
				{
					break;
				}
			}
			long result;
			return (!long.TryParse(stringBuilder.ToString(), out result)) ? (-1) : result;
		}

		public static bool IsMediaFile(string path)
		{
			if (string.IsNullOrEmpty(path) || path.Contains("..") || path.Contains("\\"))
			{
				return false;
			}
			string[] mediaDirs = MediaDirs;
			foreach (string text in mediaDirs)
			{
				if (path.StartsWith(text, StringComparison.Ordinal))
				{
					string text2 = path.Substring(text.Length);
					return text2.Length > 0 && text2.IndexOf('/') < 0 && text2.IndexOf('.') > 0;
				}
			}
			return false;
		}

		public string DeleteFile(string path)
		{
			if (!IsMediaFile(path))
			{
				throw new ArgumentException("Yalnızca medya klasörlerindeki dosyalar silinebilir: " + path);
			}
			byte[] array = Ascii(path);
			return Text(Send("Sil (0x66) " + path, Packet(102, (uint)array.Length, array, 0), 1500));
		}

		public string PlayVideo(string remotePath, byte flag = 0)
		{
			byte[] array = Ascii(remotePath);
			return Text(Send("Videoyu oynat (0x78) " + remotePath + " bayrak " + flag, Packet(120, (uint)array.Length, array, flag), 2000));
		}
	}
}
