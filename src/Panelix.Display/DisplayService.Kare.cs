using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Panelix.App;

namespace Panelix.Display
{
	// DisplayService: tema karesinin tam/kismi gonderimi (R18: tek dosya bolundu; davranis ayni)
	public partial class DisplayService
	{
		private void Push(RevCDevice dev, int[] frame, bool fast, bool video = true)
		{
			if (_lastSent == null || _forceFull)
			{
				_forceFull = false;
				dev.SendFull(frame);
				_lastSent = frame;
				LastFullAt = DateTime.Now;
				Interlocked.Increment(ref _shown);
				return;
			}
			if (_fullFramesOnly || !video)
			{
				bool flag = false;
				for (int i = 0; i < frame.Length; i++)
				{
					if (frame[i] != _lastSent[i])
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					dev.SendFull(frame);
					_lastSent = frame;
					Interlocked.Increment(ref _shown);
				}
				return;
			}
			List<Rectangle> list = DirtyRects(_lastSent, frame, 800, 480);
			long num = 0L;
			foreach (Rectangle item in list)
			{
				num += (long)item.Width * (long)item.Height;
			}
			if (num == 0)
			{
				return;
			}
			if (num > 230400 || list.Count > 40)
			{
				if (fast)
				{
					Rectangle a = list[0];
					foreach (Rectangle item2 in list)
					{
						a = Rectangle.Union(a, item2);
					}
					dev.SendPartial(frame, a.X, a.Y, a.Width, a.Height);
				}
				else
				{
					dev.SendFull(frame);
				}
			}
			else
			{
				foreach (Rectangle item3 in list)
				{
					dev.SendPartial(frame, item3.X, item3.Y, item3.Width, item3.Height);
				}
			}
			_lastSent = frame;
			Interlocked.Increment(ref _shown);
		}

		public static List<Rectangle> DirtyRects(int[] a, int[] b, int w, int h)
		{
			List<Rectangle> list = new List<Rectangle>();
			for (int i = 0; i < h; i += 16)
			{
				int num = Math.Min(h, i + 16);
				int num2 = int.MaxValue;
				int num3 = -1;
				int num4 = int.MaxValue;
				int num5 = -1;
				for (int j = i; j < num; j++)
				{
					int num6 = j * w;
					for (int k = 0; k < w; k++)
					{
						if (a[num6 + k] != b[num6 + k])
						{
							if (k < num2)
							{
								num2 = k;
							}
							if (k > num3)
							{
								num3 = k;
							}
							if (j < num4)
							{
								num4 = j;
							}
							if (j > num5)
							{
								num5 = j;
							}
						}
					}
				}
				if (num3 >= 0)
				{
					list.Add(new Rectangle(num2, num4, num3 - num2 + 1, num5 - num4 + 1));
				}
			}
			List<Rectangle> list2 = new List<Rectangle>();
			foreach (Rectangle item in list)
			{
				if (list2.Count > 0)
				{
					Rectangle a2 = list2[list2.Count - 1];
					bool flag = item.Y <= a2.Bottom + 1;
					bool flag2 = item.X <= a2.Right + 32 && a2.X <= item.Right + 32;
					if (flag && flag2)
					{
						list2[list2.Count - 1] = Rectangle.Union(a2, item);
						continue;
					}
				}
				list2.Add(item);
			}
			return list2;
		}

		public static int[] ToPhysical(Bitmap logical, Orientation o)
		{
			using (Bitmap bitmap = new Bitmap(logical))
			{
				switch (o)
				{
				case Orientation.Dikey:
					bitmap.RotateFlip(RotateFlipType.Rotate270FlipNone);
					break;
				case Orientation.DikeyTers:
					bitmap.RotateFlip(RotateFlipType.Rotate270FlipXY);
					break;
				case Orientation.YatayTers:
					bitmap.RotateFlip(RotateFlipType.Rotate180FlipNone);
					break;
				}
				if (bitmap.Width != 800 || bitmap.Height != 480)
				{
					using (Bitmap bitmap2 = new Bitmap(800, 480))
					{
						using (Graphics graphics = Graphics.FromImage(bitmap2))
						{
							graphics.DrawImage(bitmap, 0, 0, bitmap2.Width, bitmap2.Height);
						}
						return RevCProtocol.ToArgb(bitmap2);
					}
				}
				return RevCProtocol.ToArgb(bitmap);
			}
		}
	}
}
