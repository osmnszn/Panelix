using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Panelix.Display
{
	public static class RevCProtocol
	{
		public const int PhysicalWidth = 800;

		public const int PhysicalHeight = 480;

		public const int BlockSize = 250;

		public const int BlockPayload = 249;

		private static readonly byte[] Hello = new byte[12]
		{
			1, 239, 105, 0, 0, 0, 1, 0, 0, 0,
			197, 211
		};

		private static readonly byte[] Options = new byte[11]
		{
			125, 239, 105, 0, 0, 0, 5, 0, 0, 0,
			45
		};

		private static readonly byte[] TurnOff = new byte[7] { 131, 239, 105, 0, 0, 0, 1 };

		private static readonly byte[] SetBrightnessCmd = new byte[10] { 123, 239, 105, 0, 0, 0, 1, 0, 0, 0 };

		private static readonly byte[] StopVideo = new byte[7] { 121, 239, 105, 0, 0, 0, 1 };

		private static readonly byte[] StopMedia = new byte[7] { 150, 239, 105, 0, 0, 0, 1 };

		private static readonly byte[] QueryStatus = new byte[7] { 207, 239, 105, 0, 0, 0, 1 };

		private static readonly byte[] PreUpdateBitmap = new byte[7] { 134, 239, 105, 0, 0, 0, 1 };

		private static readonly byte[] UpdateBitmap = new byte[4] { 204, 239, 105, 0 };

		private static readonly byte[] DisplayBitmap5Inch = new byte[6] { 200, 239, 105, 0, 23, 112 };

		private const byte StartDisplayBitmap = 44;

		public static byte[] HelloMessage()
		{
			return Pad(Hello, 0);
		}

		public static byte[] StopVideoMessage()
		{
			return Pad(StopVideo, 0);
		}

		public static byte[] StopMediaMessage()
		{
			return Pad(StopMedia, 0);
		}

		public static byte[] QueryStatusMessage()
		{
			return Pad(QueryStatus, 0);
		}

		public static byte[] ScreenOffMessage()
		{
			return Pad(TurnOff, 0);
		}

		public static byte[] PcDrawModeMessage()
		{
			return Pad(PreUpdateBitmap, 0);
		}

		public static byte[] BrightnessMessage(int percent)
		{
			percent = Math.Max(0, Math.Min(100, percent));
			byte b = (byte)(int)((double)percent / 100.0 * 255.0);
			return Pad(Concat(SetBrightnessCmd, new byte[1] { b }), 0);
		}

		public static byte[] OptionsMessage()
		{
			return Pad(Concat(Options, new byte[4]), 0);
		}

		public static List<byte[]> FullImageMessages(int[] argb)
		{
			if (argb.Length != 384000)
			{
				throw new ArgumentException("Tam goruntu 800x480 olmali");
			}
			List<byte[]> list = new List<byte[]>();
			list.Add(Pad(new byte[1] { 44 }, 44));
			int num = 3600;
			list.Add(Pad(Concat(DisplayBitmap5Inch, new byte[2]
			{
				(byte)(num >> 8),
				(byte)num
			}), 0));
			byte[] array = new byte[argb.Length * 4];
			for (int i = 0; i < argb.Length; i++)
			{
				int num2 = argb[i];
				array[i * 4] = (byte)num2;
				array[i * 4 + 1] = (byte)(num2 >> 8);
				array[i * 4 + 2] = (byte)(num2 >> 16);
				array[i * 4 + 3] = byte.MaxValue;
			}
			list.Add(Pad(Interleave(array), 0));
			return list;
		}

		public static List<byte[]> PartialUpdateMessages(int[] frame, int x, int y, int w, int h, int romVersion, uint counter)
		{
			return PartialUpdateMessages(frame, x, y, w, h, (romVersion <= 88) ? 3 : 4, counter, keepAlpha: false);
		}

		public static List<byte[]> PartialUpdateMessages(int[] frame, int x, int y, int w, int h, int pixelSize, uint counter, bool keepAlpha)
		{
			MemoryStream memoryStream = new MemoryStream(h * (5 + w * pixelSize));
			for (int i = 0; i < h; i++)
			{
				int num = (y + i) * 800 + x;
				memoryStream.WriteByte((byte)(num >> 16));
				memoryStream.WriteByte((byte)(num >> 8));
				memoryStream.WriteByte((byte)num);
				memoryStream.WriteByte((byte)(w >> 8));
				memoryStream.WriteByte((byte)w);
				int num2 = (y + i) * 800 + x;
				for (int j = 0; j < w; j++)
				{
					int num3 = frame[num2 + j];
					memoryStream.WriteByte((byte)num3);
					memoryStream.WriteByte((byte)(num3 >> 8));
					memoryStream.WriteByte((byte)(num3 >> 16));
					if (pixelSize == 4)
					{
						memoryStream.WriteByte((!keepAlpha) ? byte.MaxValue : ((byte)(num3 >> 24)));
					}
				}
			}
			byte[] array = memoryStream.ToArray();
			int num4 = array.Length + 2;
			MemoryStream memoryStream2 = new MemoryStream();
			memoryStream2.Write(UpdateBitmap, 0, UpdateBitmap.Length);
			memoryStream2.WriteByte((byte)(num4 >> 16));
			memoryStream2.WriteByte((byte)(num4 >> 8));
			memoryStream2.WriteByte((byte)num4);
			memoryStream2.Write(new byte[3], 0, 3);
			memoryStream2.WriteByte((byte)(counter >> 24));
			memoryStream2.WriteByte((byte)(counter >> 16));
			memoryStream2.WriteByte((byte)(counter >> 8));
			memoryStream2.WriteByte((byte)counter);
			byte[] a = ((array.Length <= 250) ? array : Interleave(array));
			a = Concat(a, new byte[2] { 239, 105 });
			List<byte[]> list = new List<byte[]>();
			list.Add(Pad(memoryStream2.ToArray(), 0));
			list.Add(Pad(a, 0));
			return list;
		}

		public static int ParseRomVersion(string id)
		{
			try
			{
				string[] array = id.Split('.');
				int num = int.Parse(array[2].Trim());
				if (num < 80 || num > 100)
				{
					return 87;
				}
				return num;
			}
			catch
			{
				return 87;
			}
		}

		public static byte[] Interleave(byte[] data)
		{
			if (data.Length == 0)
			{
				return data;
			}
			int num = (data.Length + 249 - 1) / 249;
			byte[] array = new byte[data.Length + num - 1];
			int num2 = 0;
			for (int i = 0; i < num; i++)
			{
				int num3 = i * 249;
				int num4 = Math.Min(249, data.Length - num3);
				Buffer.BlockCopy(data, num3, array, num2, num4);
				num2 += num4;
				if (i < num - 1)
				{
					array[num2++] = 0;
				}
			}
			return array;
		}

		public static byte[] Pad(byte[] msg, byte padByte)
		{
			int num = msg.Length % 250;
			if (num == 0)
			{
				return msg;
			}
			byte[] array = new byte[msg.Length + (250 - num)];
			Buffer.BlockCopy(msg, 0, array, 0, msg.Length);
			for (int i = msg.Length; i < array.Length; i++)
			{
				array[i] = padByte;
			}
			return array;
		}

		private static byte[] Concat(byte[] a, byte[] b)
		{
			byte[] array = new byte[a.Length + b.Length];
			Buffer.BlockCopy(a, 0, array, 0, a.Length);
			Buffer.BlockCopy(b, 0, array, a.Length, b.Length);
			return array;
		}

		public static int[] ToArgb(Bitmap bmp)
		{
			return ToArgb(bmp, null);
		}

		/// <summary>reuse dogru boyuttaysa piksel dizisi ona yazilir (R05: karede 1,5 MB ayirma yerine).</summary>
		public static int[] ToArgb(Bitmap bmp, int[] reuse)
		{
			Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
			BitmapData bitmapData = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
			try
			{
				int[] array = (reuse != null && reuse.Length == bmp.Width * bmp.Height) ? reuse : new int[bmp.Width * bmp.Height];
				if (bitmapData.Stride == bmp.Width * 4)
				{
					Marshal.Copy(bitmapData.Scan0, array, 0, array.Length);
				}
				else
				{
					for (int i = 0; i < bmp.Height; i++)
					{
						Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array, i * bmp.Width, bmp.Width);
					}
				}
				return array;
			}
			finally
			{
				bmp.UnlockBits(bitmapData);
			}
		}
	}
}
