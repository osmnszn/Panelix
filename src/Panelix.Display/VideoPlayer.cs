using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;

namespace Panelix.Display
{
	public sealed class VideoPlayer : IDisposable
	{
		private readonly string _path;

		private readonly int _targetW;

		private readonly int _targetH;

		private readonly object _lock = new object();

		private Bitmap _frame;

		private Thread _thread;

		private volatile bool _stop;

		private readonly int _rotate;

		public string Error { get; private set; }

		public string Path => _path;

		public double DecodedFps { get; private set; }

		public int FrameMs { get; private set; }

		public long FrameNumber { get; private set; }

		public VideoPlayer(string path, int targetW, int targetH, int rotate = 0)
		{
			_path = path;
			_rotate = VideoSources.NormRotate(rotate);
			bool flag = _rotate == 90 || _rotate == 270;
			_targetW = ((!flag) ? targetW : targetH);
			_targetH = ((!flag) ? targetH : targetW);
			_thread = new Thread(Loop)
			{
				IsBackground = true,
				Name = "Video"
			};
			_thread.SetApartmentState(ApartmentState.MTA);
			_thread.Start();
		}

		public static bool IsSupported(string path)
		{
			string text = (System.IO.Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
			int result;
			switch (text)
			{
			default:
				result = ((text == ".gif") ? 1 : 0);
				break;
			case ".mp4":
			case ".m4v":
			case ".mov":
			case ".wmv":
			case ".avi":
			case ".mkv":
				result = 1;
				break;
			}
			return (byte)result != 0;
		}

		public Bitmap GetFrame()
		{
			lock (_lock)
			{
				return (_frame != null) ? new Bitmap(_frame) : null;
			}
		}

		private void Loop()
		{
			int num = 0;
			while (!_stop)
			{
				IVideoSource videoSource = null;
				try
				{
					videoSource = Open();
					Error = null;
					Stopwatch stopwatch = Stopwatch.StartNew();
					int num2 = 0;
					long num3 = 0L;
					double num4 = 0.0;
					while (!_stop)
					{
						int durationMs;
						Bitmap bitmap = videoSource.NextFrame(out durationMs);
						if (bitmap == null)
						{
							throw new Exception("Video karesi okunamadı");
						}
						VideoSources.RotateInPlace(bitmap, _rotate);
						lock (_lock)
						{
							Bitmap frame = _frame;
							_frame = bitmap;
							frame?.Dispose();
						}
						FrameNumber++;
						num2++;
						num = 0;
						if (stopwatch.ElapsedMilliseconds - num3 >= 1000)
						{
							DecodedFps = (double)num2 * 1000.0 / (double)(stopwatch.ElapsedMilliseconds - num3);
							num2 = 0;
							num3 = stopwatch.ElapsedMilliseconds;
						}
						FrameMs = Math.Max(10, Math.Min(1000, durationMs));
						num4 += (double)FrameMs;
						int num5 = (int)(num4 - (double)stopwatch.ElapsedMilliseconds);
						if (num5 > 0)
						{
							Thread.Sleep(num5);
						}
						else if (num5 < -500)
						{
							num4 = stopwatch.ElapsedMilliseconds;
						}
					}
				}
				catch (Exception ex)
				{
					Error = ex.Message;
					if (num++ == 0)
					{
						Log.Write("Video oynatılamadı (" + _path + "): " + ex.Message);
					}
					for (int i = 0; i < 50; i++)
					{
						if (_stop)
						{
							break;
						}
						Thread.Sleep(100);
					}
				}
				finally
				{
					videoSource?.Dispose();
				}
			}
		}

		private IVideoSource Open()
		{
			if (!File.Exists(_path))
			{
				throw new FileNotFoundException("Video dosyası bulunamadı: " + _path);
			}
			if (System.IO.Path.GetExtension(_path).ToLowerInvariant() == ".gif")
			{
				return new GifSource(_path);
			}
			return new MfSource(_path, _targetW, _targetH);
		}

		public void Dispose()
		{
			_stop = true;
			if (_thread != null)
			{
				_thread.Join(2000);
			}
			lock (_lock)
			{
				if (_frame != null)
				{
					_frame.Dispose();
				}
				_frame = null;
			}
		}
	}
}
