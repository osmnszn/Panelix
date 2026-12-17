using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Panelix.Theming;

namespace Panelix.Display
{
	public static class VideoTranscoder
	{
		public const int OutW = 800;

		public const int OutH = 480;

		public const int MaxSeconds = 90;

		public static void Convert(string src, string dstMp4, int rotate, Action<double> progress, int srcRotate = 0, Func<bool> cancelled = null)
		{
			string tmp = dstMp4 + ".tmp.mp4";
			try
			{
				ConvertCore(src, dstMp4, rotate, progress, srcRotate, cancelled);
			}
			finally
			{
				// Iptal ya da hata: yarim kalan gecici dosya kalmasin (R06)
				try
				{
					if (File.Exists(tmp))
					{
						File.Delete(tmp);
					}
				}
				catch (Exception __e1)
				{
					Log.Debug("VideoTranscoder:36", __e1);
				}
			}
		}

		private static void ConvertCore(string src, string dstMp4, int rotate, Action<double> progress, int srcRotate, Func<bool> cancelled)
		{
			MfSourceStarter.Ensure();
			bool flag = rotate == 90 || rotate == 270;
			int num = ((!flag) ? 800 : 480);
			int num2 = ((!flag) ? 480 : 800);
			srcRotate = VideoSources.NormRotate(srcRotate);
			bool flag2 = srcRotate == 90 || srcRotate == 270;
			string text = dstMp4 + ".tmp.mp4";
			if (File.Exists(text))
			{
				File.Delete(text);
			}
			using (IVideoSource videoSource = VideoSources.OpenOnce(src, (!flag2) ? num : num2, (!flag2) ? num2 : num))
			{
				int val = 25;
				if (videoSource is MfSource mfSource && mfSource.FrameMs > 0)
				{
					val = (int)Math.Round(1000.0 / (double)mfSource.FrameMs);
				}
				val = Math.Max(10, Math.Min(30, val));
				long num3 = 10000000L / (long)val;
				double num4 = 1000.0 / (double)val;
				MF.IMFSinkWriter writer = null;
				MF.Check(MF.MFCreateAttributes(out var attr, 3), "MFCreateAttributes");
				try
				{
					attr.SetGUID(MF.MF_TRANSCODE_CONTAINERTYPE, MF.MFTranscodeContainerType_MPEG4);
					attr.SetUINT32(MF.MF_SINK_WRITER_DISABLE_THROTTLING, 1);
					MF.Check(MF.MFCreateSinkWriterFromURL(text, IntPtr.Zero, attr, out writer), "Video kodlayıcı açılamadı");
				}
				finally
				{
					Marshal.ReleaseComObject(attr);
				}
				try
				{
					MF.Check(MF.MFCreateMediaType(out var t), "MFCreateMediaType");
					int index;
					try
					{
						t.SetGUID(MF.MF_MT_MAJOR_TYPE, MF.MFMediaType_Video);
						t.SetGUID(MF.MF_MT_SUBTYPE, MF.MFVideoFormat_H264);
						// R30: 800x480 icin 2 Mbps; yukleme ~%20 kisalir. Goruntu kalitesi cihazda karsilastirilmadi (dogrulanmali).
						t.SetUINT32(MF.MF_MT_AVG_BITRATE, 2000000);
						t.SetUINT32(MF.MF_MT_INTERLACE_MODE, 2);
						t.SetUINT32(MF.MF_MT_MPEG2_PROFILE, 77);
						t.SetUINT64(MF.MF_MT_FRAME_SIZE, 3435973837280L);
						t.SetUINT64(MF.MF_MT_FRAME_RATE, ((long)val << 32) | 1);
						t.SetUINT64(MF.MF_MT_PIXEL_ASPECT_RATIO, 4294967297L);
						MF.Check(writer.AddStream(t, out index), "Video akışı eklenemedi");
					}
					finally
					{
						Marshal.ReleaseComObject(t);
					}
					MF.Check(MF.MFCreateMediaType(out var t2), "MFCreateMediaType");
					try
					{
						t2.SetGUID(MF.MF_MT_MAJOR_TYPE, MF.MFMediaType_Video);
						t2.SetGUID(MF.MF_MT_SUBTYPE, MF.MFVideoFormat_NV12);
						t2.SetUINT32(MF.MF_MT_INTERLACE_MODE, 2);
						t2.SetUINT32(MF.MF_MT_DEFAULT_STRIDE, 800);
						t2.SetUINT64(MF.MF_MT_FRAME_SIZE, 3435973837280L);
						t2.SetUINT64(MF.MF_MT_FRAME_RATE, ((long)val << 32) | 1);
						t2.SetUINT64(MF.MF_MT_PIXEL_ASPECT_RATIO, 4294967297L);
						MF.Check(writer.SetInputMediaType(index, t2, null), "Kodlayıcı giriş biçimini kabul etmedi");
					}
					finally
					{
						Marshal.ReleaseComObject(t2);
					}
					MF.Check(writer.BeginWriting(), "Kodlama başlatılamadı");
					byte[] array = new byte[576000];
					using (Bitmap bitmap = new Bitmap(num, num2, PixelFormat.Format32bppRgb))
					{
						using (Graphics graphics = Graphics.FromImage(bitmap))
						{
							graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
							double num5 = 0.0;
							double num6 = 0.0;
							long num7 = 0L;
							long num8 = 90L * (long)val;
							Bitmap bitmap2 = null;
							int num9 = 0;
							try
							{
								while (num7 < num8)
								{
									if (cancelled != null && cancelled())
									{
										throw new OperationCanceledException();
									}
									while (bitmap2 == null || num5 + (double)num9 <= num6)
									{
										if (bitmap2 != null)
										{
											num5 += (double)num9;
											bitmap2.Dispose();
											bitmap2 = null;
										}
										int durationMs;
										Bitmap bitmap3 = videoSource.NextFrame(out durationMs);
										if (bitmap3 == null)
										{
											break;
										}
										VideoSources.RotateInPlace(bitmap3, srcRotate);
										bitmap2 = bitmap3;
										num9 = Math.Max(1, durationMs);
									}
									if (bitmap2 == null)
									{
										break;
									}
									graphics.Clear(Color.Black);
									Renderer.DrawCover(graphics, bitmap2, num, num2);
									using (Bitmap bitmap4 = Rotate(bitmap, rotate))
									{
										ToNv12(bitmap4 ?? bitmap, array);
									}
									WriteFrame(writer, index, array, num7 * num3, num3);
									num7++;
									num6 += num4;
									if (progress != null && num7 % 10 == 0)
									{
										progress(Math.Min(0.99, (double)num7 / (double)Math.Min(num8, Math.Max(num7 + 1, EstimateFrames(src, val)))));
									}
								}
							}
							finally
							{
								bitmap2?.Dispose();
							}
							if (num7 == 0)
							{
								throw new Exception("Videodan hiç kare okunamadı");
							}
						}
					}
					MF.Check(writer.Finalize_(), "Video dosyası tamamlanamadı");
				}
				finally
				{
					if (writer != null)
					{
						Marshal.ReleaseComObject(writer);
					}
				}
			}
			if (File.Exists(dstMp4))
			{
				File.Delete(dstMp4);
			}
			File.Move(text, dstMp4);
			progress?.Invoke(1.0);
		}

		private static long EstimateFrames(string src, int fps)
		{
			try
			{
				long length = new FileInfo(src).Length;
				return Math.Max(fps * 3, Math.Min(90L * (long)fps, length / 8000));
			}
			catch
			{
				return fps * 10;
			}
		}

		private static Bitmap Rotate(Bitmap b, int rotate)
		{
			if (rotate == 0)
			{
				return null;
			}
			Bitmap bitmap = new Bitmap(b);
			int rotateFlipType;
			switch (rotate)
			{
			case 90:
				rotateFlipType = 1;
				break;
			case 180:
				rotateFlipType = 2;
				break;
			default:
				rotateFlipType = 3;
				break;
			}
			bitmap.RotateFlip((RotateFlipType)rotateFlipType);
			return bitmap;
		}

		public static void ToNv12(Bitmap bmp, byte[] dst)
		{
			int width = bmp.Width;
			int height = bmp.Height;
			BitmapData bitmapData = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
			try
			{
				byte[] array = new byte[bitmapData.Stride * 2];
				int num = width * height;
				for (int i = 0; i < height; i += 2)
				{
					int num2 = Math.Min(2, height - i);
					Marshal.Copy(bitmapData.Scan0 + i * bitmapData.Stride, array, 0, bitmapData.Stride * num2);
					for (int j = 0; j < num2; j++)
					{
						int num3 = j * bitmapData.Stride;
						int num4 = (i + j) * width;
						int num5 = 0;
						while (num5 < width)
						{
							int num6 = array[num3];
							int num7 = array[num3 + 1];
							int num8 = array[num3 + 2];
							dst[num4 + num5] = (byte)((66 * num8 + 129 * num7 + 25 * num6 + 128 >> 8) + 16);
							num5++;
							num3 += 4;
						}
					}
					int num9 = num + i / 2 * width;
					for (int k = 0; k < width; k += 2)
					{
						int num10 = 0;
						int num11 = 0;
						int num12 = 0;
						int num13 = 0;
						for (int l = 0; l < num2; l++)
						{
							for (int m = 0; m < 2 && k + m < width; m++)
							{
								int num14 = l * bitmapData.Stride + (k + m) * 4;
								num12 += array[num14];
								num11 += array[num14 + 1];
								num10 += array[num14 + 2];
								num13++;
							}
						}
						num10 /= num13;
						num11 /= num13;
						num12 /= num13;
						dst[num9 + k] = (byte)((-38 * num10 - 74 * num11 + 112 * num12 + 128 >> 8) + 128);
						dst[num9 + k + 1] = (byte)((112 * num10 - 94 * num11 - 18 * num12 + 128 >> 8) + 128);
					}
				}
			}
			finally
			{
				bmp.UnlockBits(bitmapData);
			}
		}

		private static void WriteFrame(MF.IMFSinkWriter writer, int stream, byte[] data, long time, long dur)
		{
			MF.Check(MF.MFCreateMemoryBuffer(data.Length, out var b), "MFCreateMemoryBuffer");
			MF.IMFSample s = null;
			try
			{
				MF.Check(b.Lock(out var p, out int _u1, out int _u2), "Lock");
				Marshal.Copy(data, 0, p, data.Length);
				b.Unlock();
				MF.Check(b.SetCurrentLength(data.Length), "SetCurrentLength");
				MF.Check(MF.MFCreateSample(out s), "MFCreateSample");
				MF.Check(s.AddBuffer(b), "AddBuffer");
				s.SetSampleTime(time);
				s.SetSampleDuration(dur);
				MF.Check(writer.WriteSample(stream, s), "Kare yazılamadı");
			}
			finally
			{
				if (s != null)
				{
					Marshal.ReleaseComObject(s);
				}
				Marshal.ReleaseComObject(b);
			}
		}
	}
}
