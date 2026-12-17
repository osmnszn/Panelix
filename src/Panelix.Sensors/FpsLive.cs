using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

namespace Panelix.Sensors
{
	/// <summary>Hizli FPS okuma. Sensor turu saniyede bir doner; bir tema "fps" ya da "fps.frametime"
	/// degerini cizerken bu sinif RTSS'in paylasilan belleginden son kare suresini saniyede ~10 kez okur,
	/// titrememesi icin kisa bir medyan + yumusatma uygular. Son 3 sn icinde kimse istemediyse uyur.
	/// RTSS yoksa ya da oyun kare uretmiyorsa null doner; o zaman normal sensor degeri kullanilir.</summary>
	public static class FpsLive
	{
		/// <summary>Sensor turunun sectigi oyun (SystemSources yazar). Bos ise on plandaki pencere.</summary>
		public static volatile string App;

		private const int PeriodMs = 100;

		private const int IdleMs = 3000;

		private const int StaleMs = 450;

		private static readonly object Gate = new object();

		private static Thread _thread;

		private static int _wantedAt;

		private static long _valueBits;

		private static int _valueAt;

		private static readonly double[] Window = new double[5];

		private static int _count;

		private static int _next;

		private static MemoryMappedFile _mmf;

		private static MemoryMappedViewAccessor _view;

		private static int _openedAt;

		[DllImport("user32.dll")]
		private static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

		public static bool IsLiveKey(string key)
		{
			return key != null && key.Length >= 3 && (key[0] == 'f' || key[0] == 'F')
				&& (string.Equals(key, "fps", StringComparison.OrdinalIgnoreCase) || string.Equals(key, "fps.frametime", StringComparison.OrdinalIgnoreCase));
		}

		/// <summary>Snapshot.Get cagirir. Taze hizli deger varsa onu verir, yoksa null.</summary>
		public static Reading Get(string key)
		{
			if (!IsLiveKey(key))
			{
				return null;
			}
			Want();
			double value = BitConverter.Int64BitsToDouble(Interlocked.Read(ref _valueBits));
			if (!(value > 0.0) || unchecked(Environment.TickCount - _valueAt) > StaleMs)
			{
				return null;
			}
			if (key.Length == 3)
			{
				return new Reading { Key = "fps", Group = "Oyun", Label = "FPS", Value = value, Unit = "FPS" };
			}
			return new Reading { Key = "fps.frametime", Group = "Oyun", Label = "Kare süresi", Value = 1000.0 / value, Unit = "ms" };
		}

		private static void Want()
		{
			_wantedAt = Environment.TickCount;
			if (_thread != null)
			{
				return;
			}
			lock (Gate)
			{
				if (_thread == null && Environment.OSVersion.Platform == PlatformID.Win32NT)
				{
					_thread = new Thread(Loop) { IsBackground = true, Name = "Panelix hizli FPS", Priority = ThreadPriority.BelowNormal };
					_thread.Start();
				}
			}
		}

		private static void Loop()
		{
			while (true)
			{
				if (unchecked(Environment.TickCount - _wantedAt) > IdleMs)
				{
					Close();
					_count = 0;
					_valueAt = 0;
					Thread.Sleep(250);
					continue;
				}
				try
				{
					double fps = Read();
					if (fps > 0.0)
					{
						Push(fps);
					}
				}
				catch (Exception e)
				{
					Close();
					Log.Debug("FpsLive", e);
				}
				Thread.Sleep(PeriodMs);
			}
		}

		private static void Push(double fps)
		{
			Window[_next] = fps;
			_next = (_next + 1) % Window.Length;
			if (_count < Window.Length)
			{
				_count++;
			}
			double[] array = new double[_count];
			Array.Copy(Window, array, _count);
			Array.Sort(array);
			double median = array[_count / 2];
			double prev = BitConverter.Int64BitsToDouble(Interlocked.Read(ref _valueBits));
			bool fresh = unchecked(Environment.TickCount - _valueAt) <= StaleMs && prev > 0.0;
			// buyuk sicramada (sahne degisimi) hemen yakala, kucuk oynamalari yumusat
			double next = (!fresh || Math.Abs(median - prev) > prev * 0.35) ? median : (prev + (median - prev) * 0.5);
			Interlocked.Exchange(ref _valueBits, BitConverter.DoubleToInt64Bits(next));
			_valueAt = Environment.TickCount;
		}

		private static void Close()
		{
			try
			{
				_view?.Dispose();
				_mmf?.Dispose();
			}
			catch
			{
			}
			_view = null;
			_mmf = null;
		}

		/// <summary>RTSS_SHARED_MEMORY_APP_ENTRY: dwProcessID, szName[260], dwFlags, dwTime0, dwTime1, dwFrames, dwFrameTime (mikrosaniye).</summary>
		private static double Read()
		{
			if (_view == null || unchecked(Environment.TickCount - _openedAt) > 5000)
			{
				Close();
				try
				{
					_mmf = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read);
				}
				catch (System.IO.FileNotFoundException)
				{
					return -1.0;
				}
				_view = _mmf.CreateViewAccessor(0L, 0L, MemoryMappedFileAccess.Read);
				_openedAt = Environment.TickCount;
			}
			MemoryMappedViewAccessor view = _view;
			if (view.ReadUInt32(0L) != 1381258067)
			{
				return -1.0;
			}
			uint size = view.ReadUInt32(8L);
			uint offset = view.ReadUInt32(12L);
			uint count = view.ReadUInt32(16L);
			if (size < 284 || count > 1024)
			{
				return -1.0;
			}
			string app = App;
			uint pid = 0u;
			if (string.IsNullOrEmpty(app))
			{
				GetWindowThreadProcessId(GetForegroundWindow(), out pid);
			}
			uint now = (uint)Environment.TickCount;
			byte[] name = new byte[260];
			for (uint i = 0u; i < count; i++)
			{
				long e = offset + (long)i * size;
				uint entryPid = view.ReadUInt32(e);
				if (entryPid == 0)
				{
					continue;
				}
				if (pid != 0)
				{
					if (entryPid != pid)
					{
						continue;
					}
				}
				else
				{
					view.ReadArray(e + 4, name, 0, 260);
					if (!NameIs(name, app))
					{
						continue;
					}
				}
				uint time1 = view.ReadUInt32(e + 4 + 260 + 8);
				uint frameTime = view.ReadUInt32(e + 4 + 260 + 16);
				if (unchecked(now - time1) > 3000 || frameTime == 0)
				{
					continue;
				}
				double fps = 1000000.0 / frameTime;
				if (fps >= 1.0 && fps <= 2000.0)
				{
					return fps;
				}
			}
			return -1.0;
		}

		/// <summary>szName tam yol; sensor turunun verdigi ad uzantisiz dosya adi.</summary>
		private static bool NameIs(byte[] raw, string app)
		{
			int end = Array.IndexOf(raw, (byte)0);
			if (end < 0)
			{
				end = raw.Length;
			}
			string full = System.Text.Encoding.Default.GetString(raw, 0, end);
			return string.Equals(System.IO.Path.GetFileNameWithoutExtension(full), app, StringComparison.OrdinalIgnoreCase);
		}
	}
}
