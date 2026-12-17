using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace Panelix.Display
{
	public sealed class RevCDevice : IDisposable
	{
		public sealed class TransferStats
		{
			public long Frames;

			public long Partials;

			public long BytesWritten;

			public long BytesRead;

			public long Reads;

			public long EmptyReads;

			public double WriteMs;

			public double WaitMs;

			public void Reset()
			{
				Frames = (Partials = (BytesWritten = (BytesRead = (Reads = (EmptyReads = 0L)))));
				WriteMs = (WaitMs = 0.0);
			}
		}

		private ILink _port;

		private uint _counter;

		private const int FrameFirstMs = 400;

		private const int FrameIdleMs = 20;

		private uint _overlayCounter;

		public const string NoQuery = "~";

		public readonly TransferStats Stats = new TransferStats();

		private readonly Stopwatch _sw = Stopwatch.StartNew();

		public int RomVersion { get; private set; }

		public string DeviceId { get; private set; }

		public string PortName { get; private set; }

		public string LastOverlayInfo { get; private set; }

		public int LastOverlayChanged { get; private set; }

		public double LastOverlayKB { get; private set; }

		public RevCDevice(string portName)
		{
			PortName = portName;
			_port = ((!portName.StartsWith("/dev/")) ? ((ILink)new SerialLink(portName)) : ((ILink)new PtyLink(portName)));
		}

		public void Handshake_()
		{
			for (int i = 0; i < 10; i++)
			{
				_port.DiscardIn();
				Write(RevCProtocol.HelloMessage());
				string @string = Encoding.ASCII.GetString(Read(23));
				StringBuilder stringBuilder = new StringBuilder();
				string text = @string;
				foreach (char c in text)
				{
					if (c >= ' ' && c < '\u007f')
					{
						stringBuilder.Append(c);
					}
				}
				@string = stringBuilder.ToString();
				_port.DiscardIn();
				if (@string.StartsWith("chs_"))
				{
					DeviceId = @string;
					RomVersion = RevCProtocol.ParseRomVersion(@string);
					Log.Write("Ekran yaniti: " + @string + " (ROM " + RomVersion + ")");
					return;
				}
				Log.Write("Ekran gecersiz kimlik dondurdu: '" + @string + "', tekrar deneniyor");
				Thread.Sleep(1000);
			}
			throw new Exception("Ekran tanisma mesajina yanit vermedi");
		}

		public void Initialize(int brightness)
		{
			Handshake_();
			Write(RevCProtocol.StopVideoMessage());
			Write(RevCProtocol.StopMediaMessage());
			Read(1024);
			SetBrightness(brightness);
			Write(RevCProtocol.OptionsMessage());
			Write(RevCProtocol.PcDrawModeMessage());
		}

		public void SetBrightness(int percent)
		{
			Write(RevCProtocol.BrightnessMessage(percent));
		}

		public void ScreenOff()
		{
			Write(RevCProtocol.StopVideoMessage());
			Write(RevCProtocol.StopMediaMessage());
			Read(1024);
			Write(RevCProtocol.ScreenOffMessage());
		}

		public void ScreenOn()
		{
			Write(RevCProtocol.StopVideoMessage());
			Write(RevCProtocol.StopMediaMessage());
			Read(1024);
		}

		public void SendFull(int[] physicalFrame)
		{
			List<byte[]> list = RevCProtocol.FullImageMessages(physicalFrame);
			foreach (byte[] item in list)
			{
				Write(item);
			}
			Read(1024, 400, 20);
			Write(RevCProtocol.QueryStatusMessage());
			Read(1024, 400, 20);
			Stats.Frames++;
		}

		public string SendOverlayFull(int[] cur)
		{
			Stopwatch stopwatch = Stopwatch.StartNew();
			List<byte[]> list = OverlayCodec.FullMessages(cur);
			for (int i = 0; i < 2; i++)
			{
				foreach (byte[] item in list)
				{
					Write(item);
				}
				Thread.Sleep(100);
			}
			byte[] array = Read(1024, 1500, 80);
			Write(RevCProtocol.QueryStatusMessage());
			byte[] array2 = Read(1024, 1500, 80);
			_overlayCounter = 0u;
			LastOverlayInfo = $"tam katman (0xCA + 0xD0), govde {list[1].Length / 1024} KB + maske {list[3].Length / 1024} KB, {stopwatch.ElapsedMilliseconds} ms";
			StringBuilder stringBuilder = new StringBuilder();
			byte[] array3 = array;
			foreach (byte b in array3)
			{
				if (b >= 32 && b < 127)
				{
					stringBuilder.Append((char)b);
				}
			}
			stringBuilder.Append(" | ");
			byte[] array4 = array2;
			foreach (byte b2 in array4)
			{
				if (b2 >= 32 && b2 < 127)
				{
					stringBuilder.Append((char)b2);
				}
			}
			return stringBuilder.ToString();
		}

		public string SendOverlay(int[] prev, int[] cur, bool withMask, bool query = true)
		{
			int maskLen;
			List<byte[]> list = OverlayCodec.Messages(prev, cur, _overlayCounter, withMask, out maskLen);
			if (list == null)
			{
				return null;
			}
			LastMaskKB = (double)maskLen / 1024.0;
			int num = 0;
			int num2 = 0;
			for (int i = 0; i < cur.Length; i++)
			{
				if (cur[i] != prev[i])
				{
					num++;
				}
				if (((cur[i] >> 24) & 0xFF) > 15)
				{
					num2++;
				}
			}
			Stopwatch stopwatch = Stopwatch.StartNew();
			foreach (byte[] item in list)
			{
				Write(item);
			}
			long elapsedMilliseconds = stopwatch.ElapsedMilliseconds;
			if (!query)
			{
				Stats.Partials++;
				LastOverlayChanged = num;
				LastOverlayKB = (double)list[1].Length / 1024.0;
				LastOverlayInfo = $"sayac {_overlayCounter}, degisen {num} px, govde {list[1].Length / 1024} KB (maske {maskLen / 1024} KB), yazma {elapsedMilliseconds} ms (sorgusuz)";
				_overlayCounter++;
				return "~";
			}
			try
			{
				_port.DiscardIn();
			}
			catch (Exception __e1)
			{
				Log.Debug("RevCDevice:225", __e1);
			}
			Write(RevCProtocol.QueryStatusMessage());
			Stats.Partials++;
			byte[] array = Read(1024, 1500, 80);
			LastOverlayChanged = num;
			LastOverlayKB = (double)list[1].Length / 1024.0;
			LastOverlayInfo = $"sayac {_overlayCounter}, degisen {num} px, gorunur {num2} px, govde {list[1].Length / 1024} KB (maske {maskLen / 1024} KB), yazma {elapsedMilliseconds} ms, toplam {stopwatch.ElapsedMilliseconds} ms";
			_overlayCounter++;
			StringBuilder stringBuilder = new StringBuilder();
			byte[] array2 = array;
			foreach (byte b in array2)
			{
				if (b >= 32 && b < 127)
				{
					stringBuilder.Append((char)b);
				}
			}
			return stringBuilder.ToString();
		}

		public void SendPartial(int[] physicalFrame, int x, int y, int w, int h)
		{
			List<byte[]> list = RevCProtocol.PartialUpdateMessages(physicalFrame, x, y, w, h, RomVersion, _counter++);
			foreach (byte[] item in list)
			{
				Write(item);
			}
			Write(RevCProtocol.QueryStatusMessage());
			Read(1024, 400, 20);
			Stats.Partials++;
		}

		public void WriteRaw(byte[] data)
		{
			Write(data);
		}

		public int DrainInput(int quietMs = 120)
		{
			int num = 0;
			for (int i = 0; i < 50; i++)
			{
				byte[] array = Read(65536, quietMs, quietMs);
				if (array.Length == 0)
				{
					break;
				}
				num += array.Length;
			}
			try
			{
				_port.DiscardIn();
				return num;
			}
			catch
			{
				return num;
			}
		}

		public string Hello()
		{
			Write(RevCProtocol.HelloMessage());
			byte[] array = Read(23, 1000, 100);
			StringBuilder stringBuilder = new StringBuilder();
			byte[] array2 = array;
			foreach (byte b in array2)
			{
				if (b >= 32 && b < 127)
				{
					stringBuilder.Append((char)b);
				}
			}
			return stringBuilder.ToString();
		}

		public byte[] ReadRaw(int n, int firstMs, int idleMs)
		{
			return Read(n, firstMs, idleMs);
		}

		/// <summary>Son komutun yazildigi an (UTC). Uzun sessizlikte canli tutma sorgusu icin (R54).</summary>
		public DateTime LastWriteAt = DateTime.UtcNow;

		/// <summary>Son katman paketindeki maske boyutu (KB); gunlukte govdeden ayri gosterilir (R53).</summary>
		public double LastMaskKB;

		private void Write(byte[] data)
		{
			LastWriteAt = DateTime.UtcNow;
			double totalMilliseconds = _sw.Elapsed.TotalMilliseconds;
			for (int i = 0; i < data.Length; i += 65536)
			{
				_port.Write(data, i, Math.Min(65536, data.Length - i));
			}
			Stats.WriteMs += _sw.Elapsed.TotalMilliseconds - totalMilliseconds;
			Stats.BytesWritten += data.Length;
		}

		private byte[] Read(int n)
		{
			return Read(n, 1000, 150);
		}

		private byte[] Read(int n, int firstMs, int idleMs)
		{
			double totalMilliseconds = _sw.Elapsed.TotalMilliseconds;
			byte[] array = new byte[n];
			int num = 0;
			DateTime dateTime = DateTime.UtcNow.AddMilliseconds(firstMs);
			while (num < n && DateTime.UtcNow < dateTime)
			{
				try
				{
					int timeoutMs = (int)Math.Max(1.0, (dateTime - DateTime.UtcNow).TotalMilliseconds);
					int num2 = _port.Read(array, num, n - num, timeoutMs);
					if (num2 <= 0)
					{
						break;
					}
					num += num2;
					dateTime = DateTime.UtcNow.AddMilliseconds(idleMs);
					continue;
				}
				catch (TimeoutException)
				{
				}
				break;
			}
			Stats.WaitMs += _sw.Elapsed.TotalMilliseconds - totalMilliseconds;
			Stats.Reads++;
			Stats.BytesRead += num;
			if (num == 0)
			{
				Stats.EmptyReads++;
			}
			if (num == n)
			{
				return array;
			}
			byte[] array2 = new byte[num];
			Buffer.BlockCopy(array, 0, array2, 0, num);
			return array2;
		}

		public void Dispose()
		{
			try
			{
				if (_port != null)
				{
					_port.Dispose();
				}
			}
			catch (Exception __e2)
			{
				Log.Debug("RevCDevice:381", __e2);
			}
			_port = null;
		}

		public static void TryWake(string portName)
		{
			try
			{
				using (SerialPort serialPort = new SerialPort(portName, 115200))
				{
					serialPort.Handshake = Handshake.RequestToSend;
					serialPort.ReadTimeout = 1000;
					serialPort.Open();
					Thread.Sleep(200);
				}
			}
			catch (Exception __e3)
			{
				Log.Debug("RevCDevice:399", __e3);
			}
		}
	}
}
