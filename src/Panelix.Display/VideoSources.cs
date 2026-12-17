using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace Panelix.Display
{
	public static class VideoSources
	{
		private static readonly Dictionary<string, Size> SizeCache = new Dictionary<string, Size>(StringComparer.OrdinalIgnoreCase);

		public static int NormRotate(int r)
		{
			r = (r % 360 + 360) % 360;
			return (r == 90 || r == 180 || r == 270) ? r : 0;
		}

		public static void RotateInPlace(Image b, int rotate)
		{
			switch (NormRotate(rotate))
			{
			case 90:
				b.RotateFlip(RotateFlipType.Rotate270FlipXY);
				break;
			case 180:
				b.RotateFlip(RotateFlipType.Rotate180FlipNone);
				break;
			case 270:
				b.RotateFlip(RotateFlipType.Rotate270FlipNone);
				break;
			}
		}

		public static Size ProbeSize(string path)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return Size.Empty;
			}
			string key;
			try
			{
				FileInfo fileInfo = new FileInfo(path);
				key = fileInfo.FullName + "|" + fileInfo.Length + "|" + fileInfo.LastWriteTimeUtc.Ticks;
			}
			catch
			{
				return Size.Empty;
			}
			lock (SizeCache)
			{
				if (SizeCache.TryGetValue(key, out var value))
				{
					return value;
				}
			}
			Size size = Size.Empty;
			try
			{
				if (Path.GetExtension(path).ToLowerInvariant() == ".gif")
				{
					using (Image image = Image.FromFile(path))
					{
						size = image.Size;
					}
				}
				else
				{
					MfSource mfSource = new MfSource(path, 0, 0);
					mfSource.Loop = false;
					using (MfSource mfSource2 = mfSource)
					{
						size = new Size(mfSource2.NativeW, mfSource2.NativeH);
					}
				}
			}
			catch (Exception __e1)
			{
				Log.Debug("VideoSources:77", __e1);
			}
			lock (SizeCache)
			{
				SizeCache[key] = size;
				return size;
			}
		}

		public static IVideoSource OpenOnce(string path, int targetW, int targetH)
		{
			if (Path.GetExtension(path).ToLowerInvariant() == ".gif")
			{
				GifSource gifSource = new GifSource(path);
				gifSource.Loop = false;
				return gifSource;
			}
			MfSource mfSource = new MfSource(path, targetW, targetH);
			mfSource.Loop = false;
			return mfSource;
		}
	}
}
