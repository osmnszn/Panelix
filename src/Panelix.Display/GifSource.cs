using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace Panelix.Display
{
	internal sealed class GifSource : IVideoSource, IDisposable
	{
		public bool Loop = true;

		private bool _ended;

		private readonly Image _img;

		private readonly int _count;

		private readonly int[] _delays;

		private int _i;

		public GifSource(string path)
		{
			_img = Image.FromStream(new MemoryStream(File.ReadAllBytes(path)));
			FrameDimension dimension = new FrameDimension(_img.FrameDimensionsList[0]);
			_count = Math.Max(1, _img.GetFrameCount(dimension));
			_delays = new int[_count];
			try
			{
				PropertyItem propertyItem = _img.GetPropertyItem(20736);
				for (int i = 0; i < _count && i * 4 + 3 < propertyItem.Value.Length; i++)
				{
					_delays[i] = BitConverter.ToInt32(propertyItem.Value, i * 4) * 10;
				}
			}
			catch (Exception __e1)
			{
				Log.Debug("GifSource:36", __e1);
			}
			for (int j = 0; j < _count; j++)
			{
				if (_delays[j] < 20)
				{
					_delays[j] = 100;
				}
			}
		}

		public Bitmap NextFrame(out int durationMs)
		{
			durationMs = 0;
			if (_ended)
			{
				return null;
			}
			FrameDimension dimension = new FrameDimension(_img.FrameDimensionsList[0]);
			_img.SelectActiveFrame(dimension, _i);
			Bitmap bitmap = new Bitmap(_img.Width, _img.Height, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.DrawImage(_img, 0, 0, _img.Width, _img.Height);
			}
			durationMs = _delays[_i];
			_i = (_i + 1) % _count;
			if (_i == 0 && !Loop)
			{
				_ended = true;
			}
			return bitmap;
		}

		public void Dispose()
		{
			_img.Dispose();
		}
	}
}
