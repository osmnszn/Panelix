using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Panelix.App;

namespace Panelix.Sensors
{
	public sealed class SystemSources : IDisposable
	{
		[StructLayout(LayoutKind.Sequential)]
		private class MEMORYSTATUSEX
		{
			public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));

			public uint dwMemoryLoad;

			public ulong ullTotalPhys;

			public ulong ullAvailPhys;

			public ulong ullTotalPageFile;

			public ulong ullAvailPageFile;

			public ulong ullTotalVirtual;

			public ulong ullAvailVirtual;

			public ulong ullAvailExtendedVirtual;
		}

		[ComImport]
		[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
		private class MMDeviceEnumeratorCom
		{
		}

		[ComImport]
		[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDeviceEnumerator
		{
			int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);

			int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
		}

		[ComImport]
		[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDevice
		{
			int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
		}

		[ComImport]
		[Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IAudioEndpointVolume
		{
			int RegisterControlChangeNotify(IntPtr notify);

			int UnregisterControlChangeNotify(IntPtr notify);

			int GetChannelCount(out uint count);

			int SetMasterVolumeLevel(float level, ref Guid ctx);

			int SetMasterVolumeLevelScalar(float level, ref Guid ctx);

			int GetMasterVolumeLevel(out float level);

			int GetMasterVolumeLevelScalar(out float level);

			int SetChannelVolumeLevel(uint ch, float level, ref Guid ctx);

			int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid ctx);

			int GetChannelVolumeLevel(uint ch, out float level);

			int GetChannelVolumeLevelScalar(uint ch, out float level);

			int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);

			int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
		}

		private readonly Func<AppConfig> _cfg;

		private long _lastRx = -1L;

		private long _lastTx = -1L;

		private DateTime _lastNet;

		private long _sessionRx;

		private long _sessionTx;

		private string _ramModel;

		private double? _ramSpeed;

		private volatile Reading _ping;

		private volatile Reading _online;

		private volatile Dictionary<string, Reading> _weather = new Dictionary<string, Reading>();

		private Timer _pingTimer;

		private Timer _weatherTimer;

		private static readonly string[] MonthsTr = new string[12]
		{
			"Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim",
			"Kasım", "Aralık"
		};

		private DateTime _lastVol = DateTime.MinValue;

		private Reading _vol;

		private Reading _mute;

		private readonly Queue<KeyValuePair<DateTime, double>> _fpsWin = new Queue<KeyValuePair<DateTime, double>>();

		private double _fpsMax;

		private string _fpsApp;

		private DateTime _fpsSeen;

		private static readonly HashSet<string> NonGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"explorer", "dwm", "chrome", "msedge", "firefox", "opera", "brave", "discord", "steamwebhelper", "Panelix",
			"obs64", "obs32", "Spotify", "Teams", "ms-teams", "Code", "EpicGamesLauncher", "steam", "Battle.net", "EADesktop",
			"nvcontainer", "NVIDIA app", "MSIAfterburner", "RTSS"
		};

		public SystemSources(Func<AppConfig> cfg, bool online)
		{
			_cfg = cfg;
			if (online)
			{
				try
				{
					ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
				}
				catch (Exception __e1)
				{
					Log.Debug("SystemSources:164", __e1);
				}
				ReadRamModel();
				_pingTimer = new Timer(delegate
				{
					DoPing();
				}, null, 500, 5000);
				_weatherTimer = new Timer(delegate
				{
					DoWeather();
				}, null, 1500, 900000);
			}
		}

		public void RefreshWeather()
		{
			ThreadPool.QueueUserWorkItem(delegate
			{
				DoWeather();
			});
		}

		public void Collect(Snapshot snap)
		{
			AppConfig appConfig = _cfg();
			Memory(snap);
			Drive(snap, appConfig.Disk);
			Network(snap, appConfig.NetworkAdapter);
			Clock(snap);
			Volume(snap);
			Fps(snap);
			// Hava kullanilmaya baslandiysa ve veri 15 dk'dan eskiyse hemen getir (zamanlayici beklemesin)
			if (_weatherTimer != null && !_weatherBusy && (DateTime.UtcNow - _weatherAt).TotalMinutes >= 15.0 && appConfig.WeatherEnabled && Net.Allowed && CurrentDemand().Weather)
			{
				_weatherAt = DateTime.UtcNow;
				ThreadPool.QueueUserWorkItem(delegate
				{
					DoWeather();
				});
			}
			Reading ping = _ping;
			if (ping != null)
			{
				snap.Readings[ping.Key] = ping;
			}
			Reading online = _online;
			if (online != null)
			{
				snap.Readings[online.Key] = online;
			}
			foreach (Reading value in _weather.Values)
			{
				snap.Readings[value.Key] = value;
			}
		}

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern bool GlobalMemoryStatusEx([In][Out] MEMORYSTATUSEX m);

		[DllImport("kernel32.dll")]
		private static extern ulong GetTickCount64();

		private void Memory(Snapshot snap)
		{
			try
			{
				MEMORYSTATUSEX mEMORYSTATUSEX = new MEMORYSTATUSEX();
				if (!GlobalMemoryStatusEx(mEMORYSTATUSEX))
				{
					return;
				}
				double num = (double)mEMORYSTATUSEX.ullTotalPhys / 1073741824.0;
				double num2 = (double)mEMORYSTATUSEX.ullAvailPhys / 1073741824.0;
				Num(snap, "ram.total", "Bellek", "Toplam", num, "GB");
				Num(snap, "ram.used", "Bellek", "Kullanılan", num - num2, "GB");
				Num(snap, "ram.free", "Bellek", "Boş", num2, "GB");
				Num(snap, "ram.load", "Bellek", "Kullanım", (num - num2) / num * 100.0, "%");
				double num3 = (double)mEMORYSTATUSEX.ullTotalPageFile / 1073741824.0;
				double num4 = (double)mEMORYSTATUSEX.ullAvailPageFile / 1073741824.0;
				Num(snap, "ram.commit", "Bellek", "Sanal bellek (commit)", num3 - num4, "GB");
			}
			catch (Exception __e2)
			{
				Log.Debug("SystemSources:246", __e2);
			}
			if (_ramModel != null)
			{
				Text(snap, "ram.model", "Bellek", "Model", _ramModel);
			}
			if (_ramSpeed.HasValue)
			{
				Num(snap, "ram.speed", "Bellek", "Hız", _ramSpeed.Value, "MT/s");
			}
		}

		private void ReadRamModel()
		{
			try
			{
				List<string> list = new List<string>();
				ulong num = 0uL;
				int num2 = 0;
				double num3 = 0.0;
				string text = null;
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Manufacturer, PartNumber, Capacity, ConfiguredClockSpeed, Speed FROM Win32_PhysicalMemory"))
				{
					foreach (ManagementObject item in managementObjectSearcher.Get())
					{
						num2++;
						num += Convert.ToUInt64(item["Capacity"] ?? ((object)0uL));
						text = text ?? (item["Manufacturer"] ?? string.Empty).ToString().Trim();
						string text2 = (item["PartNumber"] ?? string.Empty).ToString().Trim();
						if (text2.Length > 0 && !list.Contains(text2))
						{
							list.Add(text2);
						}
						object obj = item["ConfiguredClockSpeed"] ?? item["Speed"];
						if (obj != null)
						{
							num3 = Math.Max(num3, Convert.ToDouble(obj));
						}
					}
				}
				if (num2 > 0)
				{
					double num4 = (double)num / (double)num2 / 1073741824.0;
					_ramModel = ((text ?? string.Empty) + " " + string.Join("/", list)).Trim() + " " + num2 + "x" + num4.ToString("0") + "GB";
					if (num3 > 0.0)
					{
						_ramSpeed = num3;
					}
				}
			}
			catch (Exception ex)
			{
				Log.Write("RAM modeli okunamadi: " + ex.Message);
			}
		}

		private void Drive(Snapshot snap, string letter)
		{
			try
			{
				if (string.IsNullOrEmpty(letter))
				{
					letter = "C";
				}
				DriveInfo driveInfo = new DriveInfo(letter.Substring(0, 1) + ":\\");
				if (!driveInfo.IsReady)
				{
					return;
				}
				double num = (double)driveInfo.TotalSize / 1073741824.0;
				double num2 = (double)driveInfo.TotalFreeSpace / 1073741824.0;
				Num(snap, "drive.total", "Disk", driveInfo.Name + " toplam", num, "GB");
				Num(snap, "drive.free", "Disk", driveInfo.Name + " boş", num2, "GB");
				Num(snap, "drive.used", "Disk", driveInfo.Name + " kullanılan", num - num2, "GB");
				Num(snap, "drive.used.pct", "Disk", driveInfo.Name + " doluluk", (num - num2) / num * 100.0, "%");
				Text(snap, "drive.name", "Disk", "Sürücü", driveInfo.Name + ((!string.IsNullOrEmpty(driveInfo.VolumeLabel)) ? (" " + driveInfo.VolumeLabel) : string.Empty));
			}
			catch (Exception __e3)
			{
				Log.Debug("SystemSources:324", __e3);
			}
			AllDrives(snap);
		}

		private void Network(Snapshot snap, string adapter)
		{
			try
			{
				long num = 0L;
				long num2 = 0L;
				string text = null;
				string text2 = null;
				NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
				foreach (NetworkInterface networkInterface in allNetworkInterfaces)
				{
					if (networkInterface.OperationalStatus != OperationalStatus.Up || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Tunnel || (!string.IsNullOrEmpty(adapter) && networkInterface.Name != adapter && networkInterface.Description != adapter))
					{
						continue;
					}
					IPv4InterfaceStatistics iPv4Statistics = networkInterface.GetIPv4Statistics();
					num += iPv4Statistics.BytesReceived;
					num2 += iPv4Statistics.BytesSent;
					if (text == null || networkInterface.GetIPProperties().GatewayAddresses.Count > 0)
					{
						UnicastIPAddressInformation unicastIPAddressInformation = networkInterface.GetIPProperties().UnicastAddresses.FirstOrDefault((UnicastIPAddressInformation a) => a.Address.AddressFamily == AddressFamily.InterNetwork);
						if (unicastIPAddressInformation != null && networkInterface.GetIPProperties().GatewayAddresses.Count > 0)
						{
							text = networkInterface.Name;
							text2 = unicastIPAddressInformation.Address.ToString();
						}
						else if (text == null)
						{
							text = networkInterface.Name;
						}
					}
				}
				DateTime utcNow = DateTime.UtcNow;
				if (_lastRx >= 0)
				{
					double num3 = Math.Max(0.1, (utcNow - _lastNet).TotalSeconds);
					long num4 = Math.Max(0L, num - _lastRx);
					long num5 = Math.Max(0L, num2 - _lastTx);
					_sessionRx += num4;
					_sessionTx += num5;
					Num(snap, "net.down", "Ağ", "İndirme hızı", (double)num4 / num3, "B/s");
					Num(snap, "net.up", "Ağ", "Yükleme hızı", (double)num5 / num3, "B/s");
				}
				_lastRx = num;
				_lastTx = num2;
				_lastNet = utcNow;
				Num(snap, "net.down.total", "Ağ", "İndirilen (oturum)", (double)_sessionRx / 1073741824.0, "GB");
				Num(snap, "net.up.total", "Ağ", "Yüklenen (oturum)", (double)_sessionTx / 1073741824.0, "GB");
				if (text != null)
				{
					Text(snap, "net.adapter", "Ağ", "Adaptör", text);
				}
				if (text2 != null)
				{
					Text(snap, "net.ip", "Ağ", "Yerel IP", text2);
				}
			}
			catch (Exception __e4)
			{
				Log.Debug("SystemSources:387", __e4);
			}
		}

		/// <summary>Hangi verilerin gerektigi (null: hepsi). Ping ve hava yalnizca bir tema kullaniyorsa calisir (R13, R14).</summary>
		public Func<SensorDemand> Demand;

		private DateTime _weatherAt = DateTime.MinValue;

		private volatile bool _weatherBusy;

		private SensorDemand CurrentDemand()
		{
			try
			{
				return (Demand != null) ? (Demand() ?? SensorDemand.Everything) : SensorDemand.Everything;
			}
			catch
			{
				return SensorDemand.Everything;
			}
		}

		private void DoPing()
		{
			if (!Net.Allowed || !CurrentDemand().Ping)
			{
				_ping = null;
				return;
			}
			string pingHost = _cfg().PingHost;
			try
			{
				using (Ping ping = new Ping())
				{
					PingReply pingReply = ping.Send(pingHost, 2000);
					bool flag = pingReply.Status == IPStatus.Success;
					_ping = new Reading
					{
						Key = "net.ping",
						Group = "Ağ",
						Label = "Ping (" + pingHost + ")",
						Value = ((!flag) ? null : new double?(pingReply.RoundtripTime)),
						Unit = "ms",
						Text = ((!flag) ? "-" : null),
						Source = "ICMP"
					};
					_online = new Reading
					{
						Key = "net.online",
						Group = "Ağ",
						Label = "Internet",
						Text = ((!flag) ? "Bağlantı yok" : "Bağlı"),
						Value = (flag ? 1 : 0),
						Source = "ICMP"
					};
				}
			}
			catch
			{
				_ping = new Reading
				{
					Key = "net.ping",
					Group = "Ağ",
					Label = "Ping (" + pingHost + ")",
					Text = "-",
					Unit = "ms"
				};
				_online = new Reading
				{
					Key = "net.online",
					Group = "Ağ",
					Label = "Internet",
					Text = "Bağlantı yok",
					Value = 0.0
				};
			}
		}

		private void Clock(Snapshot snap)
		{
			DateTime now = DateTime.Now;
			Text(snap, "time", "Saat", "Saat", now.ToString("HH:mm"));
			Text(snap, "time.sec", "Saat", "Saat (saniyeli)", now.ToString("HH:mm:ss"));
			Text(snap, "time.h", "Saat", "Saat (yalnızca saat)", now.ToString("HH"));
			Text(snap, "time.m", "Saat", "Saat (yalnızca dakika)", now.ToString("mm"));
			Text(snap, "date", "Saat", "Tarih", now.ToString("dd.MM.yyyy"));
			CultureInfo culture = Lang.Culture;
			Text(snap, "date.dm", "Saat", "Gün ve tarih", Cap(now.ToString("dddd, d MMMM", culture), culture));
			Text(snap, "date.long", "Saat", "Tarih (uzun)", LongDate(now, culture));
			Text(snap, "day", "Saat", "Gün", Cap(culture.DateTimeFormat.GetDayName(now.DayOfWeek), culture));
			ClockExtras(snap, now);
			try
			{
				TimeSpan timeSpan = TimeSpan.FromMilliseconds(GetTickCount64());
				Text(snap, "uptime", "Sistem", "Çalışma süresi", ((timeSpan.Days <= 0) ? string.Empty : (timeSpan.Days + Lang.T("g") + " ")) + timeSpan.Hours.ToString("00") + ":" + timeSpan.Minutes.ToString("00"));
				Num(snap, "uptime.hours", "Sistem", "Çalışma süresi (saat)", timeSpan.TotalHours, "saat");
			}
			catch (Exception __e5)
			{
				Log.Debug("SystemSources:486", __e5);
			}
			try
			{
				Process[] processes = Process.GetProcesses();
				Num(snap, "proc.count", "Sistem", "Çalışan işlem", processes.Length, string.Empty);
				Process[] array = processes;
				foreach (Process process in array)
				{
					process.Dispose();
				}
			}
			catch (Exception __e6)
			{
				Log.Debug("SystemSources:499", __e6);
			}
			Text(snap, "pc.name", "Sistem", "Bilgisayar adı", Environment.MachineName);
		}

		private void Volume(Snapshot snap)
		{
			if ((DateTime.UtcNow - _lastVol).TotalSeconds >= 1.0)
			{
				_lastVol = DateTime.UtcNow;
				object obj = null;
				object obj2 = null;
				object obj3 = null;
				try
				{
					obj = new MMDeviceEnumeratorCom();
					((IMMDeviceEnumerator)obj).GetDefaultAudioEndpoint(0, 1, out var endpoint);
					obj2 = endpoint;
					Guid iid = typeof(IAudioEndpointVolume).GUID;
					endpoint.Activate(ref iid, 23, IntPtr.Zero, out var iface);
					obj3 = iface;
					((IAudioEndpointVolume)iface).GetMasterVolumeLevelScalar(out var level);
					((IAudioEndpointVolume)iface).GetMute(out var mute);
					_vol = new Reading
					{
						Key = "audio.volume",
						Group = "Ses",
						Label = "Ses seviyesi",
						Value = Math.Round(level * 100f),
						Unit = "%",
						Source = "Core Audio"
					};
					_mute = new Reading
					{
						Key = "audio.mute",
						Group = "Ses",
						Label = "Sessiz",
						Text = ((!mute) ? "Ses açık" : "Sessiz"),
						Value = (mute ? 1 : 0),
						Source = "Core Audio"
					};
				}
				catch
				{
					_vol = null;
					_mute = null;
				}
				finally
				{
					object[] array = new object[3] { obj3, obj2, obj };
					foreach (object obj5 in array)
					{
						if (obj5 != null)
						{
							try
							{
								Marshal.ReleaseComObject(obj5);
							}
							catch (Exception __e7)
							{
								Log.Debug("SystemSources:558", __e7);
							}
						}
					}
				}
			}
			if (_vol != null)
			{
				snap.Readings[_vol.Key] = _vol;
			}
			if (_mute != null)
			{
				snap.Readings[_mute.Key] = _mute;
			}
		}

		private void DoWeather()
		{
			AppConfig appConfig = _cfg();
			if (!appConfig.WeatherEnabled)
			{
				_weather = new Dictionary<string, Reading>();
				return;
			}
			if (!Net.Allowed || !CurrentDemand().Weather || _weatherBusy)
			{
				return;
			}
			_weatherBusy = true;
			_weatherAt = DateTime.UtcNow;
			try
			{
				string address = string.Format(CultureInfo.InvariantCulture, "https://api.open-meteo.com/v1/forecast?latitude={0}&longitude={1}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m,is_day&hourly=temperature_2m,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min,weather_code,sunrise,sunset&timezone=auto&forecast_days=5", appConfig.WeatherLatitude, appConfig.WeatherLongitude);
				WebClient webClient = Net.Client();
				webClient.Encoding = Encoding.UTF8;
				string input;
				using (WebClient webClient2 = webClient)
				{
					input = webClient2.DownloadString(address);
				}
				Dictionary<string, object> dictionary = (Dictionary<string, object>)new JavaScriptSerializer().DeserializeObject(input);
				Dictionary<string, object> dictionary2 = (Dictionary<string, object>)dictionary["current"];
				Dictionary<string, object> dictionary3 = (Dictionary<string, object>)dictionary["daily"];
				Dictionary<string, Reading> w = new Dictionary<string, Reading>();
				Action<string, string, object, string> action = delegate(string k, string l, object v, string u)
				{
					w[k] = new Reading
					{
						Key = k,
						Group = "Hava durumu",
						Label = l,
						Value = Convert.ToDouble(v),
						Unit = u,
						Source = "open-meteo.com"
					};
				};
				action("weather.temp", "Sıcaklık", dictionary2["temperature_2m"], "°C");
				action("weather.feels", "Hissedilen", dictionary2["apparent_temperature"], "°C");
				action("weather.humidity", "Nem", dictionary2["relative_humidity_2m"], "%");
				action("weather.wind", "Rüzgar", dictionary2["wind_speed_10m"], "km/s");
				action("weather.max", "Bugün en yüksek", ((object[])dictionary3["temperature_2m_max"])[0], "°C");
				action("weather.min", "Bugün en düşük", ((object[])dictionary3["temperature_2m_min"])[0], "°C");
				int num = Convert.ToInt32(dictionary2["weather_code"]);
				w["weather.desc"] = new Reading
				{
					Key = "weather.desc",
					Group = "Hava durumu",
					Label = "Durum",
					Text = WeatherText(num),
					Value = num,
					Source = "open-meteo.com"
				};
				w["weather.city"] = new Reading
				{
					Key = "weather.city",
					Group = "Hava durumu",
					Label = "Konum",
					Text = appConfig.WeatherCity
				};
				w["weather.code"] = new Reading
				{
					Key = "weather.code",
					Group = "Hava durumu",
					Label = "Hava kodu",
					Value = num,
					Source = "open-meteo.com"
				};
				if (dictionary2.ContainsKey("is_day"))
				{
					w["weather.isday"] = new Reading
					{
						Key = "weather.isday",
						Group = "Hava durumu",
						Label = "Gündüz",
						Value = Convert.ToDouble(dictionary2["is_day"]),
						Source = "open-meteo.com"
					};
				}
				CultureInfo culture = Lang.Culture;
				try
				{
					object[] array = (object[])dictionary3["sunrise"];
					object[] array2 = (object[])dictionary3["sunset"];
					w["weather.sunrise"] = new Reading
					{
						Key = "weather.sunrise",
						Group = "Hava durumu",
						Label = "Gün doğumu",
						Text = DateTime.Parse((string)array[0], CultureInfo.InvariantCulture).ToString("HH:mm")
					};
					w["weather.sunset"] = new Reading
					{
						Key = "weather.sunset",
						Group = "Hava durumu",
						Label = "Gün batımı",
						Text = DateTime.Parse((string)array2[0], CultureInfo.InvariantCulture).ToString("HH:mm")
					};
					object[] array3 = (object[])((Dictionary<string, object>)dictionary["hourly"])["time"];
					object[] array4 = (object[])((Dictionary<string, object>)dictionary["hourly"])["temperature_2m"];
					object[] array5 = (object[])((Dictionary<string, object>)dictionary["hourly"])["weather_code"];
					object[] array6 = (object[])((Dictionary<string, object>)dictionary["hourly"])["is_day"];
					string s = (string)dictionary2["time"];
					DateTime dateTime = DateTime.Parse(s, CultureInfo.InvariantCulture);
					int i;
					for (i = 0; i < array3.Length && DateTime.Parse((string)array3[i], CultureInfo.InvariantCulture) <= dateTime; i++)
					{
					}
					for (int j = 1; j <= 6; j++)
					{
						int num2 = i + (j - 1) * 3;
						if (num2 >= array3.Length)
						{
							break;
						}
						DateTime dateTime2 = DateTime.Parse((string)array3[num2], CultureInfo.InvariantCulture);
						string text = "weather.h" + j + ".";
						w[text + "time"] = new Reading
						{
							Key = text + "time",
							Group = "Hava durumu",
							Label = "Saatlik tahmin " + j + ": saat",
							Text = dateTime2.ToString("HH:mm")
						};
						w[text + "temp"] = new Reading
						{
							Key = text + "temp",
							Group = "Hava durumu",
							Label = "Saatlik tahmin " + j + ": sıcaklık",
							Value = Convert.ToDouble(array4[num2]),
							Unit = "°C",
							Source = "open-meteo.com"
						};
						w[text + "code"] = new Reading
						{
							Key = text + "code",
							Group = "Hava durumu",
							Label = "Saatlik tahmin " + j + ": hava kodu",
							Value = Convert.ToDouble(array5[num2]),
							Source = "open-meteo.com"
						};
						w[text + "isday"] = new Reading
						{
							Key = text + "isday",
							Group = "Hava durumu",
							Label = "Saatlik tahmin " + j + ": gündüz",
							Value = Convert.ToDouble(array6[num2]),
							Source = "open-meteo.com"
						};
					}
					object[] array7 = (object[])dictionary3["time"];
					object[] array8 = (object[])dictionary3["temperature_2m_max"];
					object[] array9 = (object[])dictionary3["temperature_2m_min"];
					object[] array10 = (object[])dictionary3["weather_code"];
					for (int m = 1; m <= 4 && m < array7.Length; m++)
					{
						DateTime dateTime3 = DateTime.Parse((string)array7[m], CultureInfo.InvariantCulture);
						string text2 = "weather.d" + m + ".";
						string abbreviatedDayName = culture.DateTimeFormat.GetAbbreviatedDayName(dateTime3.DayOfWeek);
						w[text2 + "day"] = new Reading
						{
							Key = text2 + "day",
							Group = "Hava durumu",
							Label = "Günlük tahmin " + m + ": gün adı",
							Text = ((abbreviatedDayName.Length <= 0) ? abbreviatedDayName : (char.ToUpper(abbreviatedDayName[0], culture) + abbreviatedDayName.Substring(1)))
						};
						w[text2 + "max"] = new Reading
						{
							Key = text2 + "max",
							Group = "Hava durumu",
							Label = "Günlük tahmin " + m + ": en yüksek",
							Value = Convert.ToDouble(array8[m]),
							Unit = "°C",
							Source = "open-meteo.com"
						};
						w[text2 + "min"] = new Reading
						{
							Key = text2 + "min",
							Group = "Hava durumu",
							Label = "Günlük tahmin " + m + ": en düşük",
							Value = Convert.ToDouble(array9[m]),
							Unit = "°C",
							Source = "open-meteo.com"
						};
						w[text2 + "code"] = new Reading
						{
							Key = text2 + "code",
							Group = "Hava durumu",
							Label = "Günlük tahmin " + m + ": hava kodu",
							Value = Convert.ToDouble(array10[m]),
							Source = "open-meteo.com"
						};
					}
				}
				catch (Exception ex)
				{
					Log.Write("Hava tahmini okunamadi: " + ex.Message);
				}
				_weather = w;
				Reading t0;
				Log.Write("Hava durumu alindi (" + appConfig.WeatherCity + (w.TryGetValue("weather.temp", out t0) ? (", " + t0.Value.GetValueOrDefault().ToString("0.#", CultureInfo.InvariantCulture) + " °C") : string.Empty) + ")");
			}
			catch (Exception ex2)
			{
				Log.Write("Hava durumu alinamadi: " + ex2.Message);
			}
			finally
			{
				_weatherBusy = false;
			}
		}

		public static string WeatherText(int c)
		{
			if (c == 0)
			{
				return "Açık hava";
			}
			if (c <= 2)
			{
				return "Parçalı bulutlu";
			}
			switch (c)
			{
			case 3:
				return "Bulutlu";
			case 45:
			case 48:
				return "Sisli";
			case 51:
			case 52:
			case 53:
			case 54:
			case 55:
			case 56:
			case 57:
				return "Çisenti";
			default:
				if (c >= 61 && c <= 67)
				{
					return "Yağmurlu";
				}
				if (c >= 71 && c <= 77)
				{
					return "Karlı";
				}
				if (c >= 80 && c <= 82)
				{
					return "Sağanak";
				}
				if (c == 85 || c == 86)
				{
					return "Kar sağanağı";
				}
				if (c >= 95)
				{
					return "Fırtına";
				}
				return "-";
			}
		}

		private void FpsStats(Snapshot snap, double fps, string app)
		{
			DateTime utcNow = DateTime.UtcNow;
			if (app != _fpsApp || (utcNow - _fpsSeen).TotalSeconds > 30.0)
			{
				if (app != _fpsApp)
				{
					Log.Write("FPS kaynagi: " + (app ?? "?") + $" ({fps:0} FPS)");
				}
				_fpsApp = app;
				_fpsMax = 0.0;
				_fpsWin.Clear();
			}
			_fpsSeen = utcNow;
			FpsLive.App = app;
			_fpsWin.Enqueue(new KeyValuePair<DateTime, double>(utcNow, fps));
			while (_fpsWin.Count > 0 && (utcNow - _fpsWin.Peek().Key).TotalSeconds > 60.0)
			{
				_fpsWin.Dequeue();
			}
			if (fps > _fpsMax)
			{
				_fpsMax = fps;
			}
			double num = 0.0;
			foreach (KeyValuePair<DateTime, double> item in _fpsWin)
			{
				num += item.Value;
			}
			Num(snap, "fps.frametime", "Oyun", "Kare süresi", (!(fps > 0.0)) ? 0.0 : (1000.0 / fps), "ms");
			Num(snap, "fps.max", "Oyun", "FPS en yüksek", _fpsMax, "FPS");
			double num2 = double.MaxValue;
			foreach (KeyValuePair<DateTime, double> item2 in _fpsWin)
			{
				if (item2.Value > 0.0)
				{
					num2 = Math.Min(num2, item2.Value);
				}
			}
			Num(snap, "fps.min", "Oyun", "FPS en düşük (60 sn)", (num2 != double.MaxValue) ? num2 : fps, "FPS");
			Num(snap, "fps.avg", "Oyun", "FPS ortalama (60 sn)", num / (double)Math.Max(1, _fpsWin.Count), "FPS");
		}

		[DllImport("user32.dll")]
		private static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

		private void Fps(Snapshot snap)
		{
			try
			{
				using (MemoryMappedFile memoryMappedFile = MemoryMappedFile.OpenExisting("RTSSSharedMemoryV2", MemoryMappedFileRights.Read))
				{
					using (MemoryMappedViewAccessor memoryMappedViewAccessor = memoryMappedFile.CreateViewAccessor(0L, 0L, MemoryMappedFileAccess.Read))
					{
						if (memoryMappedViewAccessor.ReadUInt32(0L) != 1381258067)
						{
							return;
						}
						uint num = memoryMappedViewAccessor.ReadUInt32(8L);
						uint num2 = memoryMappedViewAccessor.ReadUInt32(12L);
						uint num3 = memoryMappedViewAccessor.ReadUInt32(16L);
						uint pid = 0u;
						GetWindowThreadProcessId(GetForegroundWindow(), out pid);
						uint tickCount = (uint)Environment.TickCount;
						double num4 = -1.0;
						double num5 = -1.0;
						double num6 = -1.0;
						string text = null;
						string text2 = null;
						string text3 = null;
						for (uint num7 = 0u; num7 < num3; num7++)
						{
							long num8 = num2 + num7 * num;
							uint num9 = memoryMappedViewAccessor.ReadUInt32(num8);
							if (num9 == 0)
							{
								continue;
							}
							uint num10 = memoryMappedViewAccessor.ReadUInt32(num8 + 4 + 260 + 4);
							uint num11 = memoryMappedViewAccessor.ReadUInt32(num8 + 4 + 260 + 8);
							uint num12 = memoryMappedViewAccessor.ReadUInt32(num8 + 4 + 260 + 12);
							if (num11 <= num10 || num12 < 2 || tickCount - num11 > 3000)
							{
								continue;
							}
							double num13 = 1000.0 * (double)num12 / (double)(num11 - num10);
							byte[] array = new byte[260];
							memoryMappedViewAccessor.ReadArray(num8 + 4, array, 0, 260);
							string text4 = Encoding.Default.GetString(array);
							int num14 = text4.IndexOf('\0');
							if (num14 >= 0)
							{
								text4 = text4.Substring(0, num14);
							}
							text4 = Path.GetFileNameWithoutExtension(text4);
							if (num9 == pid)
							{
								num4 = num13;
								text = text4;
							}
							else if (!NotAGame(text4))
							{
								if (text4 == _fpsApp)
								{
									num5 = num13;
									text2 = text4;
								}
								else if (num13 > num6)
								{
									num6 = num13;
									text3 = text4;
								}
							}
						}
						double num15 = ((num4 >= 0.0 && !NotAGame(text)) ? num4 : ((num5 >= 0.0) ? num5 : ((!(num6 >= 0.0)) ? num4 : num6)));
						string text5 = ((num4 >= 0.0 && !NotAGame(text)) ? text : ((num5 >= 0.0) ? text2 : ((!(num6 >= 0.0)) ? text : text3)));
						if (num15 >= 0.0)
						{
							Num(snap, "fps", "Oyun", "FPS", num15, "FPS");
							Text(snap, "fps.app", "Oyun", "FPS uygulaması", text5);
							FpsStats(snap, num15, text5);
						}
					}
				}
			}
			catch (Exception __e8)
			{
				Log.Debug("SystemSources:965", __e8);
			}
		}

		private static bool NotAGame(string name)
		{
			return name != null && NonGames.Contains(name);
		}

		public static void ClockExtras(Snapshot snap, DateTime now)
		{
			Text(snap, "date.y", "Saat", "Yıl", now.ToString("yyyy"));
			Text(snap, "date.m", "Saat", "Ay", now.ToString("MM"));
			Text(snap, "date.d", "Saat", "Gün (sayı)", now.ToString("dd"));
			Text(snap, "date.iso", "Saat", "Tarih (yyyy-aa-gg)", now.ToString("yyyy-MM-dd"));
			Text(snap, "day.en", "Saat", "Gün (İngilizce kısa)", now.ToString("ddd", CultureInfo.InvariantCulture));
			Text(snap, "day.short", "Saat", "Gün (kısa)", now.ToString("ddd", Lang.Culture));
		}

		public static string DayName(DateTime now)
		{
			CultureInfo culture = Lang.Culture;
			return Cap(culture.DateTimeFormat.GetDayName(now.DayOfWeek), culture);
		}

		public static string LongDate(DateTime now, CultureInfo ci)
		{
			try
			{
				string longDatePattern = ci.DateTimeFormat.LongDatePattern;
				longDatePattern = Regex.Replace(longDatePattern, "d{4}[,،]?\\s*|[,،]?\\s*d{4}", string.Empty).Trim(' ', ',', '،');
				string text = now.ToString(longDatePattern, ci);
				return (text.Length <= 0) ? now.ToString("d MMMM yyyy", ci) : Cap(text, ci);
			}
			catch
			{
				return now.Day + " " + MonthsTr[now.Month - 1] + " " + now.Year;
			}
		}

		private static string Cap(string s, CultureInfo ci)
		{
			return (!string.IsNullOrEmpty(s)) ? (char.ToUpper(s[0], ci) + s.Substring(1)) : s;
		}

		private static void AllDrives(Snapshot snap)
		{
			try
			{
				DriveInfo[] drives = DriveInfo.GetDrives();
				foreach (DriveInfo driveInfo in drives)
				{
					if (driveInfo.DriveType == DriveType.Fixed && driveInfo.IsReady)
					{
						string text = driveInfo.Name.Substring(0, 1).ToUpperInvariant();
						double num = (double)driveInfo.TotalSize / 1073741824.0;
						double num2 = (double)driveInfo.TotalFreeSpace / 1073741824.0;
						if (!(num <= 0.0))
						{
							Num(snap, "drive." + text + ".pct", "Sürücüler", text + ":\\ doluluk", (num - num2) / num * 100.0, "%");
							Num(snap, "drive." + text + ".free", "Sürücüler", text + ":\\ boş", num2, "GB");
							Num(snap, "drive." + text + ".total", "Sürücüler", text + ":\\ toplam", num, "GB");
						}
					}
				}
			}
			catch (Exception __e9)
			{
				Log.Debug("SystemSources:1032", __e9);
			}
		}

		private static void Num(Snapshot snap, string key, string group, string label, double v, string unit)
		{
			snap.Readings[key] = new Reading
			{
				Key = key,
				Group = group,
				Label = label,
				Value = v,
				Unit = unit,
				Source = "Windows"
			};
		}

		private static void Text(Snapshot snap, string key, string group, string label, string text)
		{
			snap.Readings[key] = new Reading
			{
				Key = key,
				Group = group,
				Label = label,
				Text = text,
				Source = "Windows"
			};
		}

		public void Dispose()
		{
			if (_pingTimer != null)
			{
				_pingTimer.Dispose();
			}
			if (_weatherTimer != null)
			{
				_weatherTimer.Dispose();
			}
		}
	}
}
