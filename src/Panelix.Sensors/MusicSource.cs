using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Panelix.Sensors
{
	public sealed class MusicSource : IDisposable
	{
		[StructLayout(LayoutKind.Sequential, Pack = 2)]
		private struct WaveFormat
		{
			public ushort wFormatTag;

			public ushort nChannels;

			public uint nSamplesPerSec;

			public uint nAvgBytesPerSec;

			public ushort nBlockAlign;

			public ushort wBitsPerSample;

			public ushort cbSize;
		}

		[ComImport]
		[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDeviceEnumerator
		{
			[PreserveSig]
			int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);

			[PreserveSig]
			int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
		}

		[ComImport]
		[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDevice
		{
			[PreserveSig]
			int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);

			[PreserveSig]
			int OpenPropertyStore(int access, out IntPtr store);

			[PreserveSig]
			int GetId(out IntPtr id);
		}

		[ComImport]
		[Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IAudioClient
		{
			[PreserveSig]
			int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);

			[PreserveSig]
			int GetBufferSize(out uint frames);

			[PreserveSig]
			int GetStreamLatency(out long latency);

			[PreserveSig]
			int GetCurrentPadding(out uint padding);

			[PreserveSig]
			int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);

			[PreserveSig]
			int GetMixFormat(out IntPtr format);

			[PreserveSig]
			int GetDevicePeriod(out long def, out long min);

			[PreserveSig]
			int Start();

			[PreserveSig]
			int Stop();

			[PreserveSig]
			int Reset();

			[PreserveSig]
			int SetEventHandle(IntPtr h);

			[PreserveSig]
			int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
		}

		[ComImport]
		[Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IAudioCaptureClient
		{
			[PreserveSig]
			int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);

			[PreserveSig]
			int ReleaseBuffer(uint frames);

			[PreserveSig]
			int GetNextPacketSize(out uint frames);
		}

		public const int BandCount = 32;

		private static readonly float[] _bands = new float[32];

		public static volatile string Title;

		public static volatile string Artist;

		public static volatile string Player;

		public static volatile bool Playing;

		private readonly Thread _audio;

		private readonly Thread _meta;

		private volatile bool _stop;

		/// <summary>Ekrandaki tema ekolayzir gosteriyorsa true; degilse ses yakalanmaz (R02).</summary>
		public volatile bool SpectrumWanted = true;

		private MediaSession _media;

		private static string _lastTitle;

		private static string _lastArtist;

		private static string _lastPlayer;

		private static DateTime _lastSeen = DateTime.MinValue;

		private static DateTime _lastSound = DateTime.MinValue;

		public static float[] Bands
		{
			get
			{
				lock (_bands)
				{
					return (float[])_bands.Clone();
				}
			}
		}

		public MusicSource()
		{
			_meta = new Thread(MetaLoop)
			{
				IsBackground = true,
				Name = "Muzik bilgisi",
				Priority = ThreadPriority.BelowNormal
			};
			_audio = new Thread(AudioLoop)
			{
				IsBackground = true,
				Name = "Ses spektrumu",
				Priority = ThreadPriority.BelowNormal
			};
			_meta.Start();
			_audio.Start();
		}

		public void Dispose()
		{
			_stop = true;
		}

		public static void AddReadings(Snapshot snap)
		{
			string title = Title;
			string artist = Artist;
			string player = Player;
			snap.Readings["music.title"] = new Reading
			{
				Key = "music.title",
				Group = "Müzik",
				Label = "Şarkı",
				Text = ((!string.IsNullOrEmpty(title)) ? title : "-"),
				Value = (Playing ? 1 : 0),
				Source = (player ?? string.Empty)
			};
			snap.Readings["music.artist"] = new Reading
			{
				Key = "music.artist",
				Group = "Müzik",
				Label = "Sanatçı",
				Text = ((!string.IsNullOrEmpty(artist)) ? artist : string.Empty),
				Source = (player ?? string.Empty)
			};
			CoverArt.Request(artist, title);
			snap.Readings["music.player"] = new Reading
			{
				Key = "music.player",
				Group = "Müzik",
				Label = "Oynatıcı",
				Text = ((!string.IsNullOrEmpty(player)) ? player : "-")
			};
			float num = 0f;
			float[] bands = Bands;
			float[] array = bands;
			foreach (float val in array)
			{
				num = Math.Max(num, val);
			}
			snap.Readings["music.level"] = new Reading
			{
				Key = "music.level",
				Group = "Müzik",
				Label = "Ses seviyesi",
				Value = Math.Round(num * 100f),
				Unit = "%"
			};
		}

		public static void FillDemo(double t)
		{
			lock (_bands)
			{
				for (int i = 0; i < 32; i++)
				{
					double num = Math.Exp((double)(-i) / 9.0);
					_bands[i] = (float)Math.Max(0.05, Math.Min(1.0, 0.25 + 0.55 * num + 0.2 * Math.Sin(t * 1.7 + (double)i * 0.6) * Math.Cos(t * 0.9 + (double)i * 0.25)));
				}
			}
			Title = "Midnight City";
			Artist = "M83";
			Player = "Spotify";
			Playing = true;
		}

		private void MetaLoop()
		{
			try
			{
				while (!_stop)
				{
					try
					{
						ReadTitles();
					}
					catch (Exception __e1)
					{
						Log.Debug("MusicSource:252", __e1);
					}
					for (int i = 0; i < 15; i++)
					{
						if (_stop)
						{
							break;
						}
						Thread.Sleep(100);
					}
				}
			}
			finally
			{
				if (_media != null)
				{
					try
					{
						_media.Dispose();
					}
					catch (Exception __e2)
					{
						Log.Debug("MusicSource:273", __e2);
					}
					_media = null;
				}
			}
		}

		private void ReadTitles()
		{
			if (_media == null)
			{
				_media = new MediaSession();
			}
			if (_media.Available)
			{
				MediaSession.Info info = _media.Read();
				if (_media.Available)
				{
					if (info != null && info.Thumbnail != null)
					{
						CoverArt.SetLocal(info.Artist, info.Title, info.Thumbnail);
					}
					Title = info?.Title;
					Artist = info?.Artist;
					Player = info?.App;
					Playing = info?.Playing ?? false;
					return;
				}
			}
			string text = null;
			string text2 = null;
			string text3 = null;
			Func<string, string[]> func = delegate(string n)
			{
				try
				{
					Process[] processesByName = Process.GetProcessesByName(n);
					string[] array8 = new string[processesByName.Length];
					for (int num9 = 0; num9 < processesByName.Length; num9++)
					{
						try
						{
							array8[num9] = processesByName[num9].MainWindowTitle;
						}
						catch (Exception __e3)
						{
							Log.Debug("MusicSource:318", __e3);
						}
						processesByName[num9].Dispose();
					}
					return array8;
				}
				catch
				{
					return new string[0];
				}
			};
			string[] array = func("Spotify");
			foreach (string text4 in array)
			{
				if (!string.IsNullOrEmpty(text4) && !text4.StartsWith("Spotify"))
				{
					int num = text4.IndexOf(" - ", StringComparison.Ordinal);
					if (num > 0)
					{
						text2 = text4.Substring(0, num);
						text = text4.Substring(num + 3);
					}
					else
					{
						text = text4;
					}
					text3 = "Spotify";
					break;
				}
			}
			if (text == null)
			{
				string[] array2 = func("foobar2000");
				foreach (string text5 in array2)
				{
					if (!string.IsNullOrEmpty(text5) && text5.Contains("[foobar2000]"))
					{
						string text6 = text5.Replace("[foobar2000]", string.Empty).Trim();
						int num2 = text6.IndexOf(" - ", StringComparison.Ordinal);
						if (num2 > 0)
						{
							text2 = text6.Substring(0, num2).Trim();
							text = text6.Substring(num2 + 3).Trim();
						}
						else
						{
							text = text6;
						}
						text3 = "foobar2000";
						break;
					}
				}
			}
			if (text == null)
			{
				string[] array3 = new string[2] { "AIMP", "MusicBee" };
				foreach (string text7 in array3)
				{
					string[] array4 = func(text7);
					foreach (string text8 in array4)
					{
						if (!string.IsNullOrEmpty(text8) && !(text8 == text7))
						{
							string text9 = text8.Replace(" - MusicBee", string.Empty).Trim();
							int num3 = text9.IndexOf(" - ", StringComparison.Ordinal);
							if (num3 > 0)
							{
								text2 = text9.Substring(0, num3);
								text = text9.Substring(num3 + 3);
							}
							else
							{
								text = text9;
							}
							text3 = text7;
							break;
						}
					}
				}
			}
			if (text == null)
			{
				string[] array5 = func("vlc");
				foreach (string text10 in array5)
				{
					if (!string.IsNullOrEmpty(text10) && text10.EndsWith(" - VLC media player"))
					{
						text = text10.Substring(0, text10.Length - " - VLC media player".Length);
						text3 = "VLC";
						break;
					}
				}
			}
			if (text == null)
			{
				string[] array6 = new string[5] { "chrome", "msedge", "firefox", "opera", "brave" };
				foreach (string arg in array6)
				{
					string[] array7 = func(arg);
					foreach (string text11 in array7)
					{
						if (string.IsNullOrEmpty(text11))
						{
							continue;
						}
						int num6 = text11.IndexOf(" - YouTube Music", StringComparison.Ordinal);
						int num7 = text11.IndexOf(" - YouTube", StringComparison.Ordinal);
						if (num6 > 0)
						{
							text = text11.Substring(0, num6);
							text3 = "YouTube Music";
						}
						else if (num7 > 0)
						{
							text = text11.Substring(0, num7);
							text3 = "YouTube";
						}
						if (text != null)
						{
							if (text.StartsWith("(") && text.IndexOf(") ", StringComparison.Ordinal) > 0)
							{
								text = text.Substring(text.IndexOf(") ", StringComparison.Ordinal) + 2);
							}
							int num8 = text.IndexOf(" - ", StringComparison.Ordinal);
							if (num8 > 0)
							{
								text2 = text.Substring(0, num8);
								text = text.Substring(num8 + 3);
							}
							break;
						}
					}
					if (text != null)
					{
						break;
					}
				}
			}
			DateTime utcNow = DateTime.UtcNow;
			if (text != null)
			{
				_lastTitle = text;
				_lastArtist = text2;
				_lastPlayer = text3;
				_lastSeen = utcNow;
			}
			else if (_lastTitle != null && (utcNow - _lastSound).TotalSeconds < 15.0 && (utcNow - _lastSeen).TotalMinutes < 30.0)
			{
				text = _lastTitle;
				text2 = _lastArtist;
				text3 = _lastPlayer;
			}
			else
			{
				_lastTitle = null;
			}
			Title = text;
			Artist = text2;
			Player = text3;
			Playing = text != null;
		}

		private void AudioLoop()
		{
			int failures = 0;
			while (!_stop)
			{
				if (!SpectrumWanted)
				{
					lock (_bands)
					{
						Array.Clear(_bands, 0, _bands.Length);
					}
					Thread.Sleep(250);
					continue;
				}
				bool flag = false;
				try
				{
					flag = Capture();
					failures = 0;
				}
				catch (Exception ex)
				{
					failures++;
					if (failures <= 1)
					{
						Log.Write("Ses spektrumu okunamadi: " + ex.Message);
					}
				}
				lock (_bands)
				{
					Array.Clear(_bands, 0, _bands.Length);
				}
				if (flag)
				{
					continue;
				}
				// Ses cikisi yokken (kulaklik kapali vb.) giderek seyreklesen deneme: 3, 6, 12 ... en cok 120 sn (R56)
				int waitMs = (int)Math.Min(120000.0, 3000.0 * Math.Pow(2.0, Math.Max(0, failures - 1)));
				for (int i = 0; i < waitMs / 100; i++)
				{
					if (_stop || !SpectrumWanted)
					{
						break;
					}
					Thread.Sleep(100);
				}
			}
		}

		private static string DeviceId(IMMDevice d)
		{
			if (d.GetId(out var id) < 0 || id == IntPtr.Zero)
			{
				return string.Empty;
			}
			try
			{
				return Marshal.PtrToStringUni(id);
			}
			finally
			{
				Marshal.FreeCoTaskMem(id);
			}
		}

		private bool Capture()
		{
			Type typeFromCLSID = Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"));
			IMMDeviceEnumerator iMMDeviceEnumerator = (IMMDeviceEnumerator)Activator.CreateInstance(typeFromCLSID);
			Check(iMMDeviceEnumerator.GetDefaultAudioEndpoint(0, 1, out var endpoint));
			string text = DeviceId(endpoint);
			DateTime utcNow = DateTime.UtcNow;
			Guid iid = typeof(IAudioClient).GUID;
			Check(endpoint.Activate(ref iid, 1, IntPtr.Zero, out var iface));
			IAudioClient audioClient = (IAudioClient)iface;
			Check(audioClient.GetMixFormat(out var format));
			WaveFormat waveFormat = (WaveFormat)Marshal.PtrToStructure(format, typeof(WaveFormat));
			int nChannels = waveFormat.nChannels;
			int nSamplesPerSec = (int)waveFormat.nSamplesPerSec;
			int wBitsPerSample = waveFormat.wBitsPerSample;
			bool flag = waveFormat.wFormatTag == 3 || (waveFormat.wFormatTag == 65534 && wBitsPerSample == 32);
			Check(audioClient.Initialize(0, 131072, 2000000L, 0L, format, IntPtr.Zero));
			Marshal.FreeCoTaskMem(format);
			Guid iid2 = typeof(IAudioCaptureClient).GUID;
			Check(audioClient.GetService(ref iid2, out var service));
			IAudioCaptureClient audioCaptureClient = (IAudioCaptureClient)service;
			Check(audioClient.Start());
			Log.Write($"Ses spektrumu basladi ({nSamplesPerSec} Hz, {nChannels} kanal, {wBitsPerSample} bit)");
			double[] array = new double[2048];
			for (int i = 0; i < 2048; i++)
			{
				array[i] = 0.5 - 0.5 * Math.Cos(Math.PI * 2.0 * (double)i / 2047.0);
			}
			float[] array2 = new float[2048];
			int num = 0;
			int num2 = 0;
			double[] array3 = new double[2048];
			double[] array4 = new double[2048];
			float[] array5 = new float[32];
			DateTime utcNow2 = DateTime.UtcNow;
			try
			{
				while (!_stop && SpectrumWanted)
				{
					Thread.Sleep(15);
					if ((DateTime.UtcNow - utcNow).TotalMilliseconds >= 1000.0)
					{
						utcNow = DateTime.UtcNow;
						if (iMMDeviceEnumerator.GetDefaultAudioEndpoint(0, 1, out var endpoint2) >= 0 && endpoint2 != null)
						{
							string text2 = DeviceId(endpoint2);
							Marshal.ReleaseComObject(endpoint2);
							if (text2 != text && text2.Length > 0)
							{
								Log.Write("Varsayilan ses cikisi degisti; spektrum yeni cikisi dinliyor");
								return true;
							}
						}
					}
					Check(audioCaptureClient.GetNextPacketSize(out var frames));
					while (frames != 0)
					{
						Check(audioCaptureClient.GetBuffer(out var data, out var frames2, out var flags, out ulong _u1, out ulong _u2));
						bool flag2 = (flags & 2) != 0;
						if (!flag2 && flag && wBitsPerSample == 32)
						{
							float[] array6 = new float[frames2 * nChannels];
							Marshal.Copy(data, array6, 0, array6.Length);
							for (int j = 0; j < frames2; j++)
							{
								float num3 = 0f;
								for (int k = 0; k < nChannels; k++)
								{
									num3 += array6[j * nChannels + k];
								}
								array2[num] = num3 / (float)nChannels;
								num = (num + 1) % 2048;
								num2++;
							}
						}
						else if (!flag2 && wBitsPerSample == 16)
						{
							short[] array7 = new short[frames2 * nChannels];
							Marshal.Copy(data, array7, 0, array7.Length);
							for (int l = 0; l < frames2; l++)
							{
								float num4 = 0f;
								for (int m = 0; m < nChannels; m++)
								{
									num4 += (float)array7[l * nChannels + m] / 32768f;
								}
								array2[num] = num4 / (float)nChannels;
								num = (num + 1) % 2048;
								num2++;
							}
						}
						else
						{
							for (int n = 0; n < frames2; n++)
							{
								array2[num] = 0f;
								num = (num + 1) % 2048;
							}
							num2 += (int)frames2;
						}
						Check(audioCaptureClient.ReleaseBuffer(frames2));
						Check(audioCaptureClient.GetNextPacketSize(out frames));
					}
					if ((DateTime.UtcNow - utcNow2).TotalMilliseconds < 20.0 || num2 < 2048)
					{
						continue;
					}
					utcNow2 = DateTime.UtcNow;
					for (int num5 = 0; num5 < 2048; num5++)
					{
						array3[num5] = (double)array2[(num + num5) % 2048] * array[num5];
						array4[num5] = 0.0;
					}
					Fft(array3, array4);
					double num6 = 40.0;
					double num7 = Math.Min(16000.0, (double)nSamplesPerSec / 2.0);
					for (int num8 = 0; num8 < 32; num8++)
					{
						double num9 = num6 * Math.Pow(num7 / num6, (double)num8 / 32.0);
						double num10 = num6 * Math.Pow(num7 / num6, (double)(num8 + 1) / 32.0);
						int num11 = Math.Max(1, (int)(num9 * 2048.0 / (double)nSamplesPerSec));
						int num12 = Math.Max(num11 + 1, (int)(num10 * 2048.0 / (double)nSamplesPerSec));
						double num13 = 0.0;
						for (int num14 = num11; num14 < num12 && num14 < 1024; num14++)
						{
							num13 = Math.Max(num13, Math.Sqrt(array3[num14] * array3[num14] + array4[num14] * array4[num14]));
						}
						double num15 = 20.0 * Math.Log10(num13 / 512.0 + 1E-09);
						float num16 = (float)Math.Max(0.0, Math.Min(1.0, (num15 + 70.0) / 60.0));
						array5[num8] = ((!(num16 > array5[num8])) ? (array5[num8] * 0.906f + num16 * 0.094f) : num16);
					}
					lock (_bands)
					{
						Array.Copy(array5, _bands, 32);
					}
					float num17 = 0f;
					for (int num18 = 0; num18 < 32; num18++)
					{
						if (array5[num18] > num17)
						{
							num17 = array5[num18];
						}
					}
					if (num17 > 0.06f)
					{
						_lastSound = DateTime.UtcNow;
					}
				}
			}
			finally
			{
				try
				{
					audioClient.Stop();
				}
				catch (Exception __e4)
				{
					Log.Debug("MusicSource:701", __e4);
				}
				object[] array8 = new object[4] { audioCaptureClient, audioClient, endpoint, iMMDeviceEnumerator };
				foreach (object obj2 in array8)
				{
					try
					{
						if (obj2 != null)
						{
							Marshal.ReleaseComObject(obj2);
						}
					}
					catch (Exception __e5)
					{
						Log.Debug("MusicSource:714", __e5);
					}
				}
			}
			return false;
		}

		private static void Fft(double[] re, double[] im)
		{
			int num = re.Length;
			int i = 1;
			int num2 = 0;
			for (; i < num; i++)
			{
				int num3 = num >> 1;
				while ((num2 & num3) != 0)
				{
					num2 ^= num3;
					num3 >>= 1;
				}
				num2 ^= num3;
				if (i < num2)
				{
					double num4 = re[i];
					re[i] = re[num2];
					re[num2] = num4;
					num4 = im[i];
					im[i] = im[num2];
					im[num2] = num4;
				}
			}
			for (int num5 = 2; num5 <= num; num5 <<= 1)
			{
				double num6 = Math.PI * -2.0 / (double)num5;
				double num7 = Math.Cos(num6);
				double num8 = Math.Sin(num6);
				for (int j = 0; j < num; j += num5)
				{
					double num9 = 1.0;
					double num10 = 0.0;
					for (int k = 0; k < num5 / 2; k++)
					{
						int num11 = j + k;
						int num12 = num11 + num5 / 2;
						double num13 = re[num12] * num9 - im[num12] * num10;
						double num14 = re[num12] * num10 + im[num12] * num9;
						re[num12] = re[num11] - num13;
						im[num12] = im[num11] - num14;
						re[num11] += num13;
						im[num11] += num14;
						double num15 = num9 * num7 - num10 * num8;
						num10 = num9 * num8 + num10 * num7;
						num9 = num15;
					}
				}
			}
		}

		private static void Check(int hr)
		{
			if (hr < 0)
			{
				Marshal.ThrowExceptionForHR(hr);
			}
		}
	}
}
