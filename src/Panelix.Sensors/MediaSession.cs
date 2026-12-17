using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;

namespace Panelix.Sensors
{
	internal sealed class MediaSession : IDisposable
	{
		public sealed class Info
		{
			public string Title;

			public string Artist;

			public string App;

			public bool Playing;

			public byte[] Thumbnail;
		}

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int PtrOut(IntPtr self, out IntPtr result);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int IntOut(IntPtr self, out int result);

		[UnmanagedFunctionPointer(CallingConvention.StdCall)]
		private delegate int QI(IntPtr self, ref Guid iid, out IntPtr result);

		private IntPtr _manager;

		private bool _failed;

		private bool _inited;

		private string _lastKey;

		private string _thumbSig;

		private DateTime _thumbUntil;

		private static readonly Guid IID_ManagerStatics = new Guid("2050C4EE-11A0-57DE-AED7-C97C70338245");

		private static readonly Guid IID_AsyncInfo = new Guid("00000036-0000-0000-C000-000000000046");

		private static readonly Guid IID_RandomAccessStream = new Guid("905A0FE1-BC53-11DF-8C49-001E4FC686DA");

		private static readonly Guid IID_IStream = new Guid("0000000C-0000-0000-C000-000000000046");

		public bool Available => !_failed;

		[DllImport("combase.dll")]
		private static extern int RoInitialize(int type);

		[DllImport("combase.dll")]
		private static extern int RoGetActivationFactory(IntPtr classId, ref Guid iid, out IntPtr factory);

		[DllImport("combase.dll", CharSet = CharSet.Unicode)]
		private static extern int WindowsCreateString(string s, int len, out IntPtr hstring);

		[DllImport("combase.dll")]
		private static extern int WindowsDeleteString(IntPtr hstring);

		[DllImport("combase.dll")]
		private static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out int len);

		[DllImport("shcore.dll")]
		private static extern int CreateStreamOverRandomAccessStream(IntPtr randomAccessStream, ref Guid riid, out IntPtr stream);

		private static T Fn<T>(IntPtr obj, int slot) where T : class
		{
			IntPtr ptr = Marshal.ReadIntPtr(obj);
			IntPtr ptr2 = Marshal.ReadIntPtr(ptr, slot * IntPtr.Size);
			return (T)(object)Marshal.GetDelegateForFunctionPointer(ptr2, typeof(T));
		}

		private static IntPtr Ptr(IntPtr obj, int slot)
		{
			IntPtr result;
			int num = Fn<PtrOut>(obj, slot)(obj, out result);
			return (num >= 0) ? result : IntPtr.Zero;
		}

		private static string HStr(IntPtr obj, int slot)
		{
			if (Fn<PtrOut>(obj, slot)(obj, out var result) < 0 || result == IntPtr.Zero)
			{
				return null;
			}
			try
			{
				int len;
				IntPtr ptr = WindowsGetStringRawBuffer(result, out len);
				return (len > 0) ? Marshal.PtrToStringUni(ptr, len) : string.Empty;
			}
			finally
			{
				WindowsDeleteString(result);
			}
		}

		private static void Rel(IntPtr p)
		{
			if (p != IntPtr.Zero)
			{
				Marshal.Release(p);
			}
		}

		private static IntPtr Await(IntPtr op, int timeoutMs)
		{
			if (op == IntPtr.Zero)
			{
				return IntPtr.Zero;
			}
			Guid iid = IID_AsyncInfo;
			if (Fn<QI>(op, 0)(op, ref iid, out var result) < 0)
			{
				return IntPtr.Zero;
			}
			try
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				while (true)
				{
					if (Fn<IntOut>(result, 7)(result, out var result2) < 0)
					{
						return IntPtr.Zero;
					}
					switch (result2)
					{
					case 1:
						goto end_IL_003f;
					case 0:
						if (stopwatch.ElapsedMilliseconds <= timeoutMs)
						{
							goto IL_008b;
						}
						break;
					}
					return IntPtr.Zero;
					IL_008b:
					Thread.Sleep(10);
					continue;
					end_IL_003f:
					break;
				}
			}
			finally
			{
				Rel(result);
			}
			return Ptr(op, 8);
		}

		private bool Init()
		{
			if (_inited)
			{
				return !_failed;
			}
			_inited = true;
			try
			{
				if (Environment.OSVersion.Platform != PlatformID.Win32NT)
				{
					_failed = true;
					return false;
				}
				RoInitialize(1);
				WindowsCreateString("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager", "Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager".Length, out var hstring);
				Guid iid = IID_ManagerStatics;
				int num;
				IntPtr factory;
				try
				{
					num = RoGetActivationFactory(hstring, ref iid, out factory);
				}
				finally
				{
					WindowsDeleteString(hstring);
				}
				if (num < 0 || factory == IntPtr.Zero)
				{
					_failed = true;
					Log.Write("Windows medya bilgisi alinamadi (0x" + num.ToString("X8") + "); pencere basliklari kullanilacak.");
					return false;
				}
				IntPtr intPtr = Ptr(factory, 6);
				Rel(factory);
				_manager = Await(intPtr, 5000);
				Rel(intPtr);
				if (_manager == IntPtr.Zero)
				{
					_failed = true;
					Log.Write("Windows medya bilgisi baslatilamadi; pencere basliklari kullanilacak.");
					return false;
				}
				Log.Write("Windows medya bilgisi kullaniliyor (SMTC).");
				return true;
			}
			catch (Exception ex)
			{
				_failed = true;
				Log.Write("Windows medya bilgisi: " + ex.Message);
				return false;
			}
		}

		public Info Read()
		{
			if (!Init())
			{
				return null;
			}
			IntPtr intPtr = IntPtr.Zero;
			IntPtr intPtr2 = IntPtr.Zero;
			IntPtr intPtr3 = IntPtr.Zero;
			IntPtr intPtr4 = IntPtr.Zero;
			try
			{
				intPtr = Ptr(_manager, 6);
				if (intPtr == IntPtr.Zero)
				{
					_lastKey = null;
					return null;
				}
				Info info = new Info();
				info.App = AppName(HStr(intPtr, 6));
				intPtr4 = Ptr(intPtr, 9);
				if (intPtr4 != IntPtr.Zero && Fn<IntOut>(intPtr4, 7)(intPtr4, out var result) >= 0)
				{
					info.Playing = result == 4;
				}
				intPtr2 = Ptr(intPtr, 7);
				intPtr3 = Await(intPtr2, 2000);
				if (intPtr3 == IntPtr.Zero)
				{
					return null;
				}
				info.Title = Clean(HStr(intPtr3, 6));
				info.Artist = Clean(HStr(intPtr3, 9));
				if (string.IsNullOrEmpty(info.Artist))
				{
					info.Artist = Clean(HStr(intPtr3, 8));
				}
				if (string.IsNullOrEmpty(info.Title))
				{
					_lastKey = null;
					return null;
				}
				string text = info.App + "|" + info.Artist + "|" + info.Title;
				if (text != _lastKey)
				{
					_lastKey = text;
					_thumbUntil = DateTime.UtcNow.AddSeconds(10.0);
					_thumbSig = null;
				}
				if (DateTime.UtcNow < _thumbUntil)
				{
					IntPtr intPtr5 = Ptr(intPtr3, 15);
					if (intPtr5 != IntPtr.Zero)
					{
						try
						{
							byte[] array = ReadThumb(intPtr5);
							if (array != null && array.Length >= 64)
							{
								string text2 = array.Length + ":" + BitConverter.ToString(array, array.Length / 2, 16) + BitConverter.ToString(array, array.Length - 16, 16);
								if (text2 != _thumbSig)
								{
									_thumbSig = text2;
									info.Thumbnail = array;
								}
							}
						}
						catch (Exception ex)
						{
							Log.Write("Medya kapagi okunamadi: " + ex.Message);
							_thumbUntil = DateTime.MinValue;
						}
						Rel(intPtr5);
					}
				}
				return info;
			}
			catch (Exception ex2)
			{
				_failed = true;
				Log.Write("Windows medya bilgisi okunamadi, pencere basliklarina donuluyor: " + ex2.Message);
				return null;
			}
			finally
			{
				Rel(intPtr3);
				Rel(intPtr2);
				Rel(intPtr4);
				Rel(intPtr);
			}
		}

		private static byte[] ReadThumb(IntPtr reference)
		{
			IntPtr intPtr = Ptr(reference, 6);
			IntPtr intPtr2 = Await(intPtr, 3000);
			Rel(intPtr);
			if (intPtr2 == IntPtr.Zero)
			{
				return null;
			}
			IntPtr result = IntPtr.Zero;
			IntPtr stream = IntPtr.Zero;
			try
			{
				Guid iid = IID_RandomAccessStream;
				if (Fn<QI>(intPtr2, 0)(intPtr2, ref iid, out result) < 0)
				{
					return null;
				}
				Guid riid = IID_IStream;
				if (CreateStreamOverRandomAccessStream(result, ref riid, out stream) < 0 || stream == IntPtr.Zero)
				{
					return null;
				}
				IStream stream2 = (IStream)Marshal.GetObjectForIUnknown(stream);
				try
				{
					MemoryStream memoryStream = new MemoryStream();
					byte[] array = new byte[65536];
					IntPtr intPtr3 = Marshal.AllocHGlobal(4);
					try
					{
						while (memoryStream.Length < 8388608)
						{
							stream2.Read(array, array.Length, intPtr3);
							int num = Marshal.ReadInt32(intPtr3);
							if (num <= 0)
							{
								break;
							}
							memoryStream.Write(array, 0, num);
						}
					}
					finally
					{
						Marshal.FreeHGlobal(intPtr3);
					}
					return (memoryStream.Length <= 0) ? null : memoryStream.ToArray();
				}
				finally
				{
					Marshal.ReleaseComObject(stream2);
				}
			}
			finally
			{
				Rel(stream);
				Rel(result);
				Rel(intPtr2);
			}
		}

		private static string Clean(string s)
		{
			return (!string.IsNullOrWhiteSpace(s)) ? s.Trim() : null;
		}

		private static string AppName(string id)
		{
			if (string.IsNullOrEmpty(id))
			{
				return null;
			}
			string text = id.ToLowerInvariant();
			if (text.Contains("spotify"))
			{
				return "Spotify";
			}
			if (text.Contains("chrome"))
			{
				return "Chrome";
			}
			if (text.Contains("msedge"))
			{
				return "Edge";
			}
			if (text.Contains("firefox") || text.Contains("308046b0af4a39cb"))
			{
				return "Firefox";
			}
			if (text.Contains("opera"))
			{
				return "Opera";
			}
			if (text.Contains("brave"))
			{
				return "Brave";
			}
			if (text.Contains("zunemusic") || text.Contains("mediaplayer"))
			{
				return "Medya Oynatıcı";
			}
			if (text.Contains("vlc"))
			{
				return "VLC";
			}
			if (text.Contains("foobar"))
			{
				return "foobar2000";
			}
			if (text.Contains("aimp"))
			{
				return "AIMP";
			}
			if (text.Contains("musicbee"))
			{
				return "MusicBee";
			}
			if (text.Contains("applemusic") || text.Contains("itunes"))
			{
				return "Apple Music";
			}
			string text2 = id;
			int num = text2.IndexOf('!');
			if (num > 0)
			{
				text2 = text2.Substring(0, num);
			}
			int num2 = text2.IndexOf('_');
			if (num2 > 0)
			{
				text2 = text2.Substring(0, num2);
			}
			if (text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
			{
				text2 = text2.Substring(0, text2.Length - 4);
			}
			int num3 = text2.LastIndexOf('.');
			if (num3 >= 0 && num3 < text2.Length - 1)
			{
				text2 = text2.Substring(num3 + 1);
			}
			return text2;
		}

		public void Dispose()
		{
			Rel(_manager);
			_manager = IntPtr.Zero;
		}
	}
}
