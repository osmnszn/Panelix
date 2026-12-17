using System;
using System.IO;
using System.Text;
using System.Threading;

namespace Panelix
{
	public static class Log
	{
		private static readonly object Lock = new object();

		private static string _last;

		private static DateTime _lastTime;

		private static int _repeat;

		public static string FilePath => Path.Combine(AppPaths.LocalRoot, "Panelix.log");

		private const long MaxBytes = 2097152L;

		private const int Keep = 3;

		private static StreamWriter _w;

		private static long _size;

		private static DateTime _flushAt;

		private static Timer _flushTimer;

		public static void Write(string msg)
		{
			lock (Lock)
			{
				if (msg == _last && (DateTime.Now - _lastTime).TotalMinutes < 10.0)
				{
					_repeat++;
					return;
				}
				if (_repeat > 0 && _last != null)
				{
					WriteRaw("(onceki satir " + _repeat + " kez daha tekrarlandi)");
				}
				_last = msg;
				_lastTime = DateTime.Now;
				_repeat = 0;
				WriteRaw(msg);
			}
		}

		/// <summary>
		/// R37: dosya her satirda yeniden acilmiyor; tek yazici, en fazla 1 sn gecikmeyle diske. 2 MB'ta dondurulur,
		/// son 3 dosya (Panelix.log, .1, .2) tutulur.
		/// </summary>
		private static void WriteRaw(string msg)
		{
			try
			{
				if (_w == null)
				{
					Open();
				}
				string text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + msg + Environment.NewLine;
				_w.Write(text);
				_size += _w.Encoding.GetByteCount(text);
				if (_size > MaxBytes)
				{
					Rotate();
				}
				else if ((DateTime.UtcNow - _flushAt).TotalMilliseconds >= 1000.0)
				{
					_w.Flush();
					_flushAt = DateTime.UtcNow;
				}
			}
			catch
			{
				try
				{
					_w?.Dispose();
				}
				catch
				{
				}
				_w = null;
			}
		}

		private static void Open()
		{
			FileStream fileStream = new FileStream(FilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
			_size = fileStream.Length;
			_w = new StreamWriter(fileStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			_flushAt = DateTime.UtcNow;
			if (_flushTimer == null)
			{
				// Sessiz donemde son satirlar da diske insin
				_flushTimer = new Timer(delegate
				{
					Flush();
				}, null, 1500, 1500);
			}
		}

		private static void Rotate()
		{
			_w.Dispose();
			_w = null;
			for (int num = Keep - 1; num >= 1; num--)
			{
				string text = FilePath + ((num == 1) ? string.Empty : ("." + (num - 1)));
				string text2 = FilePath + "." + num;
				try
				{
					if (File.Exists(text2))
					{
						File.Delete(text2);
					}
					if (File.Exists(text))
					{
						File.Move(text, text2);
					}
				}
				catch
				{
				}
			}
			Open();
		}

		private static int _debugState;

		/// <summary>
		/// R09: ayrintili kayit. Normalde kapali; veri klasorunde "ayrinti.txt" varsa ya da PANELIX_AYRINTI ortam degiskeni
		/// tanimliysa, yutulan (beklenen) hatalar da yeri ile birlikte gunluge yazilir.
		/// </summary>
		public static bool DebugOn
		{
			get
			{
				if (_debugState == 0)
				{
					bool on = false;
					try
					{
						on = Environment.GetEnvironmentVariable("PANELIX_AYRINTI") != null || File.Exists(Path.Combine(AppPaths.Root, "ayrinti.txt"));
					}
					catch
					{
					}
					_debugState = on ? 1 : 2;
				}
				return _debugState == 1;
			}
		}

		public static void Debug(string where, Exception ex)
		{
			if (DebugOn)
			{
				Write("[ayrinti] " + where + ": " + ((ex == null) ? "?" : (ex.GetType().Name + ": " + ex.Message)));
			}
		}

		/// <summary>Bekleyen satirlari diske yazar (kapanista ve zamanlayicidan cagrilir).</summary>
		public static void Flush()
		{
			lock (Lock)
			{
				try
				{
					_w?.Flush();
					_flushAt = DateTime.UtcNow;
				}
				catch
				{
				}
			}
		}
	}
}
