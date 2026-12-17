using System;
using System.Collections.Generic;

namespace Panelix.Display
{
	public static class OverlayCodec
	{
		private const int MaxRun = 65000;

		public static void KeyBlack(int[] px, int width, int minGap)
		{
			KeyBlack(px, null, width, minGap);
		}

		public static void KeyBlack(int[] px, int[] prev, int width, int minGap)
		{
			KeyBlack(px, prev, width, minGap, int.MaxValue, 0, equivalence: true);
		}

		public static void KeyBlack(int[] px, int[] prev, int width, int minGap, int maxY, int keepLeft, bool equivalence)
		{
			for (int i = 0; i < px.Length; i++)
			{
				if (((px[i] >> 24) & 0xFF) != 255)
				{
					return;
				}
			}
			int num = Math.Min(px.Length / width, maxY);
			for (int j = 0; j < num; j++)
			{
				int num2 = j * width;
				int k = keepLeft;
				int l = num2 + keepLeft;
				for (int num3 = num2 + width; l < num3; l++)
				{
					int num4 = px[l];
					if (num4 != -16777216 && (num4 & 0xF0F0F0) == 0 && ((uint)num4 & 0xF0F0Fu) != 0 && ((num4 >> 16) & 0xFF) <= 12 && ((num4 >> 8) & 0xFF) <= 12 && (num4 & 0xFF) <= 12)
					{
						px[l] = -16777216;
					}
				}
				while (k < width)
				{
					if (px[num2 + k] != -16777216)
					{
						k++;
						continue;
					}
					int num5 = k;
					for (; k < width && px[num2 + k] == -16777216; k++)
					{
					}
					if (k - num5 >= minGap)
					{
						for (int m = num5; m < k; m++)
						{
							px[num2 + m] = 0;
						}
					}
				}
			}
			if (!equivalence || prev == null || prev.Length != px.Length)
			{
				return;
			}
			for (int n = 0; n < px.Length; n++)
			{
				int num6 = px[n];
				int num7 = prev[n];
				if ((num6 == 0 && num7 == -16777216) || (num6 == -16777216 && num7 == 0))
				{
					px[n] = num7;
				}
			}
		}

		public static void MaskStats(int[] px, out int visible, out int runs)
		{
			visible = 0;
			runs = 0;
			bool flag = false;
			for (int i = 0; i < px.Length; i++)
			{
				bool flag2 = ((px[i] >> 24) & 0xFF) > 15;
				if (flag2)
				{
					visible++;
					if (!flag)
					{
						runs++;
					}
				}
				flag = flag2;
			}
		}

		// R05: kodlama tamponlari her karede yeniden ayrilmiyor (karede ~2,5 MB buyuk nesne yigini ayirmasi, Gen2 toplamalari).
		// Cagiranlar yalnizca ilk "len" bayti kopyalar; iş parcacigi basina ayri tampon.
		[ThreadStatic]
		private static byte[] _changesBuf;

		[ThreadStatic]
		private static byte[] _maskBuf;

		private static byte[] Buf(ref byte[] buf, int size)
		{
			if (buf == null || buf.Length < size)
			{
				buf = new byte[size];
			}
			return buf;
		}

		public static byte[] EncodeChanges(int[] prev, int[] cur, out int len)
		{
			int num = cur.Length;
			byte[] array = Buf(ref _changesBuf, num * 4 + 16);
			int num2 = 0;
			int num3 = 0;
			int num4 = 0;
			bool flag = false;
			for (int i = 0; i < num; i++)
			{
				int num5 = cur[i];
				if (num5 != prev[i] && flag && num4 >= 65000)
				{
					array[num3 + 3] = (byte)(num4 >> 8);
					array[num3 + 4] = (byte)num4;
					flag = false;
					num4 = 0;
				}
				if (num5 != prev[i])
				{
					if (!flag)
					{
						flag = true;
						array[num2] = (byte)(i >> 16);
						array[num2 + 1] = (byte)(i >> 8);
						array[num2 + 2] = (byte)i;
						num3 = num2;
						num2 += 5;
					}
					int num6 = ((num5 >> 24) & 0xFF) >> 4;
					array[num2] = (byte)((num5 & 0xFC) + (num6 >> 2));
					array[num2 + 1] = (byte)(((num5 >> 8) & 0xFC) + (num6 & 3));
					array[num2 + 2] = (byte)(num5 >> 16);
					num2 += 3;
					num4++;
				}
				else if (flag)
				{
					if (num4 == 1)
					{
						array[num3] |= 128;
						array[num3 + 3] = array[num3 + 5];
						array[num3 + 4] = array[num3 + 6];
						array[num3 + 5] = array[num3 + 7];
						num2 -= 2;
					}
					else
					{
						array[num3 + 3] = (byte)(num4 >> 8);
						array[num3 + 4] = (byte)num4;
					}
					if (num4 > 65000)
					{
						len = 0;
						return null;
					}
					flag = false;
					num4 = 0;
				}
			}
			if (flag)
			{
				array[num3 + 3] = (byte)(num4 >> 8);
				array[num3 + 4] = (byte)num4;
			}
			len = num2;
			return array;
		}

		/// <summary>
		/// Gorunur diziler arasindaki en fazla bu kadar piksellik bosluk tek diziye katilir. Bosluktaki piksellerin alfasi
		/// 15 ya da altinda; ekran alfa ust 4 biti 2 ve altindaki pikseli zaten atliyor (firmware 0x12ff0), yani goruntu ayni.
		/// Yazilarin kenar yumusatmasi maskeyi yuzlerce kisa diziye boluyordu: siyah olmayan videoda karede ~15 KB maske.
		/// 03.12 cihaz testi (Abstract + Muzik): 0 px'te 8,6-9,9 guncelleme/sn, maske 11-16 KB, gonderim 53-61 ms;
		/// 16 px'te 19,4-21,6 guncelleme/sn, maske ~3,2 KB, gonderim 7-11 ms; ekranin cizim hizi iki durumda da ~19/sn.
		/// </summary>
		public static int MaskGap = 16;

		public static byte[] EncodeMask(int[] cur, out int len)
		{
			int num = cur.Length;
			byte[] array = Buf(ref _maskBuf, num * 5 / 2 + 32);
			int num2 = 0;
			int start = -1;
			int end = -1;
			int gap = Math.Max(0, MaskGap);
			for (int i = 0; i < num; i++)
			{
				if ((((uint)cur[i] >> 24) & 0xFF) <= 15)
				{
					continue;
				}
				if (start >= 0 && i - end - 1 <= gap && i - start + 1 <= 65000)
				{
					end = i;
					continue;
				}
				if (start >= 0)
				{
					num2 = PutRun(array, num2, start, end - start + 1);
				}
				start = i;
				end = i;
			}
			if (start >= 0)
			{
				num2 = PutRun(array, num2, start, end - start + 1);
			}
			// Sondaki 5 baytlik dolgu sifir olmali (tampon tekrar kullanildigi icin onceki kareden kalan veri silinir)
			Array.Clear(array, num2, Math.Min(5, array.Length - num2));
			num2 += 5;
			if (num2 > array.Length)
			{
				num2 = array.Length;
			}
			len = num2;
			return array;
		}

		private static int PutRun(byte[] a, int at, int index, int count)
		{
			a[at] = (byte)(index >> 16);
			a[at + 1] = (byte)(index >> 8);
			a[at + 2] = (byte)index;
			a[at + 3] = (byte)(count >> 8);
			a[at + 4] = (byte)count;
			return at + 5;
		}

		private static byte[] Header(byte cmd, int len)
		{
			byte[] array = new byte[250];
			array[0] = cmd;
			array[1] = 239;
			array[2] = 105;
			array[3] = (byte)(len >> 24);
			array[4] = (byte)(len >> 16);
			array[5] = (byte)(len >> 8);
			array[6] = (byte)len;
			return array;
		}

		private static byte[] Body(byte[] data, int len)
		{
			int num = (len + 249 - 1) / 249;
			byte[] array = new byte[num * 250];
			for (int i = 0; i < num; i++)
			{
				int num2 = i * 249;
				Buffer.BlockCopy(data, num2, array, i * 250, Math.Min(249, len - num2));
			}
			return array;
		}

		public static List<byte[]> FullMessages(int[] cur)
		{
			int num = cur.Length;
			byte[] array = new byte[num * 4];
			Buffer.BlockCopy(cur, 0, array, 0, array.Length);
			int len;
			byte[] src = EncodeMask(cur, out len);
			byte[] array2 = new byte[len + 2];
			Buffer.BlockCopy(src, 0, array2, 0, len);
			array2[len] = 239;
			array2[len + 1] = 105;
			List<byte[]> list = new List<byte[]>();
			list.Add(Header(202, array.Length));
			list.Add(Body(array, array.Length));
			list.Add(Header(208, array2.Length));
			list.Add(Body(array2, array2.Length));
			return list;
		}

		public static List<byte[]> Messages(int[] prev, int[] cur, uint counter, bool withMask)
		{
			int maskLen;
			return Messages(prev, cur, counter, withMask, out maskLen);
		}

		public static List<byte[]> Messages(int[] prev, int[] cur, uint counter, bool withMask, out int maskLen)
		{
			maskLen = 0;
			int len;
			byte[] array = EncodeChanges(prev, cur, out len);
			if (array == null)
			{
				return null;
			}
			if (len == 0)
			{
				Array.Clear(array, 0, 6);
				array[0] = 128;
				len = 6;
			}
			int len2 = 0;
			byte[] src = null;
			if (withMask)
			{
				src = EncodeMask(cur, out len2);
				maskLen = len2;
			}
			byte[] array2 = new byte[len + len2 + 2];
			Buffer.BlockCopy(array, 0, array2, 0, len);
			if (len2 > 0)
			{
				Buffer.BlockCopy(src, 0, array2, len, len2);
			}
			array2[len + len2] = 239;
			array2[len + len2 + 1] = 105;
			int num = array2.Length;
			byte[] array3 = new byte[250];
			array3[0] = 204;
			array3[1] = 239;
			array3[2] = 105;
			array3[3] = (byte)(num >> 24);
			array3[4] = (byte)(num >> 16);
			array3[5] = (byte)(num >> 8);
			array3[6] = (byte)num;
			array3[10] = (byte)(counter >> 24);
			array3[11] = (byte)(counter >> 16);
			array3[12] = (byte)(counter >> 8);
			array3[13] = (byte)counter;
			if (withMask)
			{
				array3[14] = (byte)(len2 >> 24);
				array3[15] = (byte)(len2 >> 16);
				array3[16] = (byte)(len2 >> 8);
				array3[17] = (byte)len2;
			}
			int num2 = (num + 249 - 1) / 249;
			byte[] array4 = new byte[num2 * 250];
			for (int i = 0; i < num2; i++)
			{
				int num3 = i * 249;
				Buffer.BlockCopy(array2, num3, array4, i * 250, Math.Min(249, num - num3));
			}
			List<byte[]> list = new List<byte[]>();
			list.Add(array3);
			list.Add(array4);
			return list;
		}
	}
}
