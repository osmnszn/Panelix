using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Panelix.Display
{
	internal sealed class MfSource : IVideoSource, IDisposable
	{
		private readonly string _path;

		private readonly int _targetW;

		private readonly int _targetH;

		private MF.IMFSourceReader _reader;

		private int _w;

		private int _h;

		private int _stride;

		public int NativeW;

		public int NativeH;

		private long _lastTs = -1L;

		private int _frameMs = 40;

		public bool Loop = true;

		private static bool _started;

		private static readonly object StartLock = new object();

		public int FrameMs => _frameMs;

		public MfSource(string path, int targetW, int targetH)
		{
			_path = path;
			_targetW = targetW;
			_targetH = targetH;
			lock (StartLock)
			{
				if (!_started)
				{
					MF.Check(MF.MFStartup(131184, 0), "MFStartup");
					_started = true;
				}
			}
			OpenReader();
		}

		internal static void EnsureStarted()
		{
			lock (StartLock)
			{
				if (!_started)
				{
					MF.Check(MF.MFStartup(131184, 0), "MFStartup");
					_started = true;
				}
			}
		}

		private void OpenReader()
		{
			Release();
			MF.Check(MF.MFCreateAttributes(out var attr, 2), "MFCreateAttributes");
			try
			{
				attr.SetUINT32(MF.MF_SOURCE_READER_ENABLE_ADVANCED_VIDEO_PROCESSING, 1);
				MF.Check(MF.MFCreateSourceReaderFromURL(Path.GetFullPath(_path), attr, out _reader), "Video açılamadı (desteklenmeyen biçim olabilir)");
			}
			finally
			{
				Marshal.ReleaseComObject(attr);
			}
			_reader.SetStreamSelection(-2, selected: false);
			_reader.SetStreamSelection(-4, selected: true);
			int num = 0;
			int num2 = 0;
			if (_reader.GetNativeMediaType(-4, 0, out var t) == 0 && t != null)
			{
				if (t.GetUINT64(MF.MF_MT_FRAME_SIZE, out var v) == 0)
				{
					num = (int)(v >> 32);
					num2 = (int)(v & 0xFFFFFFFFu);
				}
				NativeW = num;
				NativeH = num2;
				if (t.GetUINT64(MF.MF_MT_FRAME_RATE, out var v2) == 0)
				{
					long num3 = v2 >> 32;
					long num4 = v2 & 0xFFFFFFFFu;
					if (num3 > 0 && num4 > 0)
					{
						_frameMs = (int)Math.Max(10.0, Math.Min(1000.0, 1000.0 * (double)num4 / (double)num3));
					}
				}
				Marshal.ReleaseComObject(t);
			}
			bool flag = false;
			if (num > 0 && num2 > 0 && _targetW > 0 && _targetH > 0)
			{
				double num5 = Math.Max((double)_targetW / (double)num, (double)_targetH / (double)num2);
				if (num5 < 1.0)
				{
					int w = Math.Max(2, (int)Math.Round((double)num * num5) & -2);
					int h = Math.Max(2, (int)Math.Round((double)num2 * num5) & -2);
					flag = SetOutput(w, h);
				}
			}
			if (!flag && !SetOutput(0, 0))
			{
				throw new Exception("Video RGB biçimine çevrilemiyor");
			}
			MF.Check(_reader.GetCurrentMediaType(-4, out var t2), "GetCurrentMediaType");
			try
			{
				MF.Check(t2.GetUINT64(MF.MF_MT_FRAME_SIZE, out var v3), "Kare boyutu");
				_w = (int)(v3 >> 32);
				_h = (int)(v3 & 0xFFFFFFFFu);
				if (t2.GetUINT32(MF.MF_MT_DEFAULT_STRIDE, out var v4) == 0 && v4 != 0)
				{
					_stride = v4;
				}
				else
				{
					_stride = _w * 4;
				}
			}
			finally
			{
				Marshal.ReleaseComObject(t2);
			}
			_lastTs = -1L;
		}

		private bool SetOutput(int w, int h)
		{
			MF.Check(MF.MFCreateMediaType(out var t), "MFCreateMediaType");
			try
			{
				t.SetGUID(MF.MF_MT_MAJOR_TYPE, MF.MFMediaType_Video);
				t.SetGUID(MF.MF_MT_SUBTYPE, MF.MFVideoFormat_RGB32);
				if (w > 0)
				{
					t.SetUINT64(MF.MF_MT_FRAME_SIZE, ((long)w << 32) | (uint)h);
				}
				return _reader.SetCurrentMediaType(-4, IntPtr.Zero, t) == 0;
			}
			finally
			{
				Marshal.ReleaseComObject(t);
			}
		}

		public Bitmap NextFrame(out int durationMs)
		{
			int num = 0;
			int num2 = 0;
			while (num < 3 && num2 < 200)
			{
				MF.Check(_reader.ReadSample(-4, 0, out var _, out var flags, out var timestamp, out var sample), "ReadSample");
				if (((uint)flags & 2u) != 0 || (sample == null && ((uint)flags & (true ? 1u : 0u)) != 0))
				{
					if (sample != null)
					{
						Marshal.ReleaseComObject(sample);
					}
					if (!Loop)
					{
						durationMs = 0;
						return null;
					}
					OpenReader();
					num++;
					continue;
				}
				if (((uint)flags & 0x20u) != 0 && _reader.GetCurrentMediaType(-4, out var t) == 0)
				{
					if (t.GetUINT64(MF.MF_MT_FRAME_SIZE, out var v) == 0)
					{
						_w = (int)(v >> 32);
						_h = (int)(v & 0xFFFFFFFFu);
					}
					_stride = ((t.GetUINT32(MF.MF_MT_DEFAULT_STRIDE, out var v2) != 0 || v2 == 0) ? (_w * 4) : v2);
					Marshal.ReleaseComObject(t);
				}
				if (sample == null)
				{
					num2++;
					continue;
				}
				try
				{
					long d;
					int num3 = (int)((sample.GetSampleDuration(out d) == 0 && d > 0) ? (d / 10000) : 0);
					if (num3 <= 0 && _lastTs >= 0 && timestamp > _lastTs)
					{
						num3 = (int)((timestamp - _lastTs) / 10000);
					}
					_lastTs = timestamp;
					durationMs = ((num3 <= 0) ? _frameMs : num3);
					return ToBitmap(sample);
				}
				finally
				{
					Marshal.ReleaseComObject(sample);
				}
			}
			throw new Exception("Videodan kare alınamadı");
		}

		private Bitmap ToBitmap(MF.IMFSample sample)
		{
			MF.Check(sample.ConvertToContiguousBuffer(out var buf), "ConvertToContiguousBuffer");
			try
			{
				MF.Check(buf.Lock(out var p, out var _, out var cur), "Lock");
				try
				{
					int num = Math.Abs(_stride);
					int num2 = Math.Min(_h, cur / Math.Max(1, num));
					Bitmap bitmap = new Bitmap(_w, _h, PixelFormat.Format32bppRgb);
					BitmapData bitmapData = bitmap.LockBits(new Rectangle(0, 0, _w, _h), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
					try
					{
						byte[] array = new byte[_w * 4];
						for (int i = 0; i < num2; i++)
						{
							int num3 = ((_stride >= 0) ? i : (num2 - 1 - i));
							Marshal.Copy(p + num3 * num, array, 0, array.Length);
							Marshal.Copy(array, 0, bitmapData.Scan0 + i * bitmapData.Stride, array.Length);
						}
					}
					finally
					{
						bitmap.UnlockBits(bitmapData);
					}
					return bitmap;
				}
				finally
				{
					buf.Unlock();
				}
			}
			finally
			{
				Marshal.ReleaseComObject(buf);
			}
		}

		private void Release()
		{
			if (_reader != null)
			{
				try
				{
					Marshal.ReleaseComObject(_reader);
				}
				catch (Exception __e1)
				{
					Log.Debug("MfSource:266", __e1);
				}
				_reader = null;
			}
		}

		public void Dispose()
		{
			Release();
		}
	}
}
