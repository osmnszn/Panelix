using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Panelix.App;

namespace Panelix.Sensors
{
	public sealed class SensorHub : IDisposable
	{
		public const int HistoryLength = 120;

		private readonly Func<AppConfig> _cfg;

		private readonly bool _demo;

		private LhmSource _lhm;

		private SystemSources _sys;

		private MusicSource _music;

		private Thread _thread;

		private volatile bool _stop;

		private static readonly string[][] ModelPrefixes = new string[13][]
		{
			new string[3]
			{
				"NVIDIA GeForce",
				"NVIDIA GeForce",
				string.Empty
			},
			new string[3]
			{
				"NVIDIA",
				"NVIDIA",
				string.Empty
			},
			new string[3]
			{
				"AMD Radeon",
				"AMD Radeon",
				string.Empty
			},
			new string[3] { "AMD Ryzen", "AMD", "Ryzen " },
			new string[3]
			{
				"AMD",
				"AMD",
				string.Empty
			},
			new string[3] { "Intel(R) Core(TM) Ultra", "Intel", "Core Ultra " },
			new string[3] { "Intel(R) Core(TM)", "Intel", "Core " },
			new string[3] { "Intel Core Ultra", "Intel", "Core Ultra " },
			new string[3] { "Intel Core", "Intel", "Core " },
			new string[3] { "Intel(R) Arc(TM)", "Intel", "Arc " },
			new string[3] { "Intel Arc", "Intel", "Arc " },
			new string[3]
			{
				"Intel(R)",
				"Intel",
				string.Empty
			},
			new string[3]
			{
				"Intel",
				"Intel",
				string.Empty
			}
		};

		private volatile Snapshot _current = new Snapshot();

		private readonly Dictionary<string, double[]> _history = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);

		private readonly Random _rnd = new Random(7);

		public readonly SensorStats Stats = new SensorStats();

		/// <summary>O an gereken veriler (AppController saglar). null: hepsi.</summary>
		public Func<SensorDemand> Demand;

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

		private volatile bool _reloadLhm;

		private int _diagTours;

		private DateTime _diagAt = DateTime.UtcNow;

		private SensorShare _share;

		public Snapshot Current => _current;

		public bool PawnIoInstalled => _lhm != null && _lhm.PawnIoInstalled;

		public bool LhmReady => !_demo && _lhm != null;

		public event Action Updated;

		public SensorHub(Func<AppConfig> cfg, bool demo)
		{
			_cfg = cfg;
			_demo = demo;
		}

		public static void SplitModel(string model, out string brand, out string shortName)
		{
			brand = string.Empty;
			shortName = Regex.Replace((model ?? string.Empty).Trim(), "^\\d+(st|nd|rd|th) Gen\\s+", string.Empty, RegexOptions.IgnoreCase);
			string[][] modelPrefixes = ModelPrefixes;
			foreach (string[] array in modelPrefixes)
			{
				if (shortName.StartsWith(array[0] + " ", StringComparison.OrdinalIgnoreCase))
				{
					brand = array[1];
					shortName = array[2] + shortName.Substring(array[0].Length).Trim();
					break;
				}
			}
			shortName = shortName.Replace("(R)", string.Empty).Replace("(TM)", string.Empty).Replace("  ", " ")
				.Trim();
			int num = shortName.IndexOf(" Processor", StringComparison.OrdinalIgnoreCase);
			if (num > 0)
			{
				shortName = shortName.Substring(0, num);
			}
			int num2 = shortName.IndexOf("-Core", StringComparison.OrdinalIgnoreCase);
			if (num2 > 0)
			{
				int num3 = shortName.LastIndexOf(' ', num2);
				if (num3 > 0)
				{
					shortName = shortName.Substring(0, num3);
				}
			}
			if (shortName.Length == 0)
			{
				shortName = (model ?? string.Empty).Trim();
				brand = string.Empty;
			}
		}

		private static void Derive(Snapshot s)
		{
			string[] array = new string[2] { "cpu", "gpu" };
			foreach (string text in array)
			{
				Reading reading = s.Get(text + ".model");
				if (reading != null && !string.IsNullOrEmpty(reading.Text))
				{
					SplitModel(reading.Text, out var brand, out var shortName);
					Reading reading2 = reading.Copy();
					reading2.Key = text + ".model.short";
					reading2.Label = "Model (kısa)";
					reading2.Text = shortName;
					s.Readings[reading2.Key] = reading2;
					Reading reading3 = reading.Copy();
					reading3.Key = text + ".brand";
					reading3.Label = "Marka";
					reading3.Text = brand;
					s.Readings[reading3.Key] = reading3;
				}
			}
		}

		public void Start()
		{
			_thread = new Thread(Loop)
			{
				IsBackground = true,
				Name = "Sensorler"
			};
			_thread.SetApartmentState(ApartmentState.MTA);
			_thread.Start();
		}

		private void EnsureSources()
		{
			if (_sys == null)
			{
				_sys = new SystemSources(_cfg, online: true);
				_sys.Demand = CurrentDemand;
			}
			if (_lhm == null)
			{
				_lhm = new LhmSource();
			}
		}

		public void RefreshWeather()
		{
			if (_sys != null)
			{
				_sys.RefreshWeather();
			}
		}

		public void ReloadHardware()
		{
			_reloadLhm = true;
		}

		private void Loop()
		{
			if (!_demo)
			{
				EnsureSources();
			}
			int num = 0;
			while (!_stop)
			{
				DateTime utcNow = DateTime.UtcNow;
				if (_reloadLhm && !_demo)
				{
					_reloadLhm = false;
					try
					{
						if (_lhm != null)
						{
							_lhm.Dispose();
						}
					}
					catch (Exception __e1)
					{
						Log.Debug("SensorHub:236", __e1);
					}
					_lhm = new LhmSource();
				}
				try
				{
					Snapshot snapshot = ((!_demo) ? Collect() : Demo(num++));
					try
					{
						Derive(snapshot);
					}
					catch (Exception __e2)
					{
						Log.Debug("SensorHub:248", __e2);
					}
					_current = snapshot;
					try
					{
						Stats.Update(_current);
					}
					catch (Exception __e3)
					{
						Log.Debug("SensorHub:256", __e3);
					}
					try
					{
						Share(_current);
					}
					catch (Exception ex)
					{
						Log.Write("Sensor paylasimi hatasi: " + ex.Message);
					}
					this.Updated?.Invoke();
				}
				catch (Exception ex2)
				{
					Log.Write("Sensor okuma hatasi: " + ex2.Message);
				}
				int num2 = (int)(DateTime.UtcNow - utcNow).TotalMilliseconds;
				_diagTours++;
				if (num2 > 3000)
				{
					Log.Write("Sensor turu uzun surdu: " + num2 + " ms");
				}
				if ((DateTime.UtcNow - _diagAt).TotalSeconds >= 60.0)
				{
					Snapshot current = _current;
					Reading value = null;
					Reading value2 = null;
					if (current != null)
					{
						current.Readings.TryGetValue("cpu.load", out value);
						current.Readings.TryGetValue("cpu.temp", out value2);
					}
					Log.Write(string.Format("Sensorler: son 60 sn'de {0} tur, son tur {1} ms, cpu.load={2}, cpu.temp={3}", _diagTours, num2, (value == null || !value.Value.HasValue) ? "-" : value.Value.Value.ToString("0.0"), (value2 == null || !value2.Value.HasValue) ? "-" : value2.Value.Value.ToString("0.0")));
					_diagTours = 0;
					_diagAt = DateTime.UtcNow;
				}
				for (int i = 0; i < 1000 - num2; i += 50)
				{
					if (_stop)
					{
						break;
					}
					Thread.Sleep(50);
				}
			}
		}

		private void Share(Snapshot snap)
		{
			if (_demo || !_cfg().ShareSensors)
			{
				if (_share != null)
				{
					_share.Dispose();
					_share = null;
				}
			}
			else
			{
				if (_share == null)
				{
					_share = new SensorShare();
				}
				_share.Publish(snap, _cfg().SharedKeys ?? new List<string>());
			}
		}

		private Snapshot Collect()
		{
			AppConfig appConfig = _cfg();
			Snapshot snapshot = new Snapshot();
			SensorDemand demand = CurrentDemand();
			try
			{
				_lhm.Collect(snapshot, appConfig.SensorOverrides, demand);
			}
			catch (Exception ex)
			{
				Log.Write("LHM okuma hatasi: " + ex.Message);
			}
			try
			{
				_sys.Collect(snapshot);
			}
			catch (Exception ex2)
			{
				Log.Write("Sistem okuma hatasi: " + ex2.Message);
			}
			CoverArt.Enabled = appConfig.MusicCovers && appConfig.NetworkEnabled;
			Music(appConfig.MusicEnabled && demand.Music, snapshot);
			if (_music != null)
			{
				_music.SpectrumWanted = demand.Spectrum;
			}
			Finish(snapshot, appConfig);
			return snapshot;
		}

		private void Music(bool on, Snapshot snap)
		{
			if (on && _music == null)
			{
				_music = new MusicSource();
			}
			else if (!on && _music != null)
			{
				_music.Dispose();
				_music = null;
				MusicSource.Title = (MusicSource.Artist = (MusicSource.Player = null));
				MusicSource.Playing = false;
			}
			if (on)
			{
				MusicSource.AddReadings(snap);
			}
		}

		/// <summary>Tahmini toplam sistem gucu: CPU + GPU olculen guc + anakart/RAM/disk/fan icin sabit pay.</summary>
		public const double OtherPartsWatts = 45.0;

		private static void AddSystemPower(Snapshot snap)
		{
			Reading value;
			double? num = ((snap.Readings.TryGetValue("cpu.power", out value) && value != null) ? value.Value : null);
			Reading value2;
			double? num2 = ((snap.Readings.TryGetValue("gpu.power", out value2) && value2 != null) ? value2.Value : null);
			if (!num.HasValue && !num2.HasValue)
			{
				return;
			}
			snap.Readings["system.power"] = new Reading
			{
				Key = "system.power",
				Group = "Sistem",
				Label = "Toplam güç (tahmini)",
				Value = num.GetValueOrDefault() + num2.GetValueOrDefault() + OtherPartsWatts,
				Unit = "W",
				Source = "Panelix"
			};
		}

		private void Finish(Snapshot snap, AppConfig cfg)
		{
			AddSystemPower(snap);
			if (cfg.Fahrenheit)
			{
				foreach (string item in new List<string>(snap.Readings.Keys))
				{
					Reading reading = snap.Readings[item];
					if (reading.Unit == "°C" && reading.Value.HasValue)
					{
						snap.Readings[item] = new Reading
						{
							Key = reading.Key,
							Group = reading.Group,
							Label = reading.Label,
							Text = reading.Text,
							Source = reading.Source,
							Attach = reading.Attach,
							Value = reading.Value.Value * 9.0 / 5.0 + 32.0,
							Unit = "°F"
						};
					}
				}
			}
			foreach (Reading value2 in snap.Readings.Values)
			{
				if (!value2.Value.HasValue || value2.Key.StartsWith("lhm:"))
				{
					continue;
				}
				if (!_history.TryGetValue(value2.Key, out var value))
				{
					value = new double[120];
					for (int i = 0; i < value.Length; i++)
					{
						value[i] = double.NaN;
					}
					_history[value2.Key] = value;
				}
				Array.Copy(value, 1, value, 0, value.Length - 1);
				value[value.Length - 1] = value2.Value.Value;
			}
			foreach (KeyValuePair<string, double[]> item2 in _history)
			{
				snap.History[item2.Key] = (double[])item2.Value.Clone();
			}
		}

		private Snapshot Demo(int t)
		{
			Snapshot s = new Snapshot();
			Func<double, double, double, double> func = (double b, double a, double p) => b + a * Math.Sin(((double)t + p) / 6.0) + _rnd.NextDouble() * a * 0.3;
			Func<double, double> func2 = (double v) => Math.Max(0.0, Math.Min(100.0, v));
			Action<string, string, string, double, string> action = delegate(string k, string g, string l, double v, string u)
			{
				s.Readings[k] = new Reading
				{
					Key = k,
					Group = g,
					Label = l,
					Value = v,
					Unit = u,
					Source = "demo"
				};
			};
			Action<string, string, string, string> action2 = delegate(string k, string g, string l, string v)
			{
				s.Readings[k] = new Reading
				{
					Key = k,
					Group = g,
					Label = l,
					Text = v,
					Source = "demo"
				};
			};
			action2("cpu.model", "İşlemci", "Model", "AMD Ryzen 7 9800X3D");
			action("cpu.load", "İşlemci", "Kullanım", func2(func(38.0, 22.0, 0.0)), "%");
			action("cpu.load.max", "İşlemci", "En yoğun çekirdek", func2(func(70.0, 20.0, 3.0)), "%");
			action("cpu.temp", "İşlemci", "Sıcaklık", func(62.0, 8.0, 1.0), "°C");
			action("cpu.clock", "İşlemci", "Frekans (ortalama)", func(4950.0, 200.0, 2.0), "MHz");
			action("cpu.clock.max", "İşlemci", "Frekans (en yüksek)", func(5225.0, 50.0, 2.0), "MHz");
			action("cpu.power", "İşlemci", "Güç", func(78.0, 30.0, 0.0), "W");
			action("cpu.voltage", "İşlemci", "Voltaj", func(1.18, 0.05, 4.0), "V");
			action("cpu.fan", "İşlemci", "Fan hızı", func(1150.0, 120.0, 5.0), "RPM");
			action("cpu.threads", "İşlemci", "İş parçacığı", 16.0, string.Empty);
			action2("gpu.model", "Ekran kartı", "Model", "NVIDIA GeForce RTX 5080");
			action("gpu.load", "Ekran kartı", "Kullanım", func2(func(55.0, 40.0, 7.0)), "%");
			action("gpu.temp", "Ekran kartı", "Sıcaklık", func(58.0, 10.0, 8.0), "°C");
			action("gpu.hotspot", "Ekran kartı", "Sıcak nokta", func(70.0, 10.0, 8.0), "°C");
			action("gpu.memtemp", "Ekran kartı", "Bellek sıcaklığı", func(64.0, 6.0, 8.0), "°C");
			action("gpu.clock", "Ekran kartı", "Çekirdek frekansı", func(2640.0, 150.0, 9.0), "MHz");
			action("gpu.memclock", "Ekran kartı", "Bellek frekansı", 1875.0, "MHz");
			action("gpu.power", "Ekran kartı", "Güç", func(210.0, 90.0, 7.0), "W");
			action("gpu.voltage", "Ekran kartı", "Voltaj", func(0.98, 0.04, 7.0), "V");
			action("gpu.fan", "Ekran kartı", "Fan hızı", func(1400.0, 300.0, 9.0), "RPM");
			action("gpu.fan.pct", "Ekran kartı", "Fan yüzdesi", func2(func(45.0, 12.0, 9.0)), "%");
			action("gpu.vram.used", "Ekran kartı", "VRAM kullanılan", func(7.4, 1.2, 3.0), "GB");
			action("gpu.vram.total", "Ekran kartı", "VRAM toplam", 16.0, "GB");
			action("gpu.vram.load", "Ekran kartı", "VRAM doluluk", func(46.0, 8.0, 3.0), "%");
			action2("ram.model", "Bellek", "Model", "Kingston FURY 2x16GB");
			action("ram.total", "Bellek", "Toplam", 31.1, "GB");
			action("ram.used", "Bellek", "Kullanılan", func(14.2, 1.5, 4.0), "GB");
			action("ram.free", "Bellek", "Boş", 31.1 - func(14.2, 1.5, 4.0), "GB");
			action("ram.load", "Bellek", "Kullanım", func(46.0, 5.0, 4.0), "%");
			action("ram.speed", "Bellek", "Hız", 6000.0, "MT/s");
			action2("disk.model", "Disk", "Model", "Samsung SSD 990 PRO 2TB");
			action("disk.temp", "Disk", "Sıcaklık", func(44.0, 3.0, 2.0), "°C");
			action("disk.activity", "Disk", "Etkinlik", Math.Max(0.0, func(8.0, 12.0, 2.0)), "%");
			action("disk.read", "Disk", "Okuma hızı", Math.Max(0.0, func(30000000.0, 40000000.0, 1.0)), "B/s");
			action("disk.write", "Disk", "Yazma hızı", Math.Max(0.0, func(8000000.0, 12000000.0, 5.0)), "B/s");
			action("drive.used.pct", "Disk", "C:\\ doluluk", 62.0, "%");
			action("drive.used", "Disk", "C:\\ kullanılan", 1150.0, "GB");
			action("drive.total", "Disk", "C:\\ toplam", 1863.0, "GB");
			action("drive.free", "Disk", "C:\\ boş", 713.0, "GB");
			action("net.down", "Ağ", "İndirme hızı", Math.Max(0.0, func(4500000.0, 4000000.0, 0.0)), "B/s");
			action("net.up", "Ağ", "Yükleme hızı", Math.Max(0.0, func(350000.0, 300000.0, 3.0)), "B/s");
			action("net.ping", "Ağ", "Ping", func(14.0, 3.0, 1.0), "ms");
			s.Readings["net.online"] = new Reading
			{
				Key = "net.online",
				Group = "Ağ",
				Label = "Internet",
				Text = "Bağlı",
				Value = 1.0
			};
			action2("net.ip", "Ağ", "Yerel IP", "192.168.0.10");
			action("pump", "Soğutma", "Su pompası", func(2650.0, 40.0, 0.0), "RPM");
			action("liquid.temp", "Soğutma", "Sıvı sıcaklığı", func(33.0, 1.0, 0.0), "°C");
			action("mb.temp", "Sistem", "Anakart sıcaklığı", func(38.0, 2.0, 0.0), "°C");
			action2("mb.model", "Sistem", "Anakart", "MSI MEG X870E CARBON WIFI");
			action("audio.volume", "Ses", "Ses seviyesi", 35.0, "%");
			s.Readings["audio.mute"] = new Reading
			{
				Key = "audio.mute",
				Group = "Ses",
				Label = "Sessiz",
				Text = "Ses açık",
				Value = 0.0
			};
			action("weather.temp", "Hava durumu", "Sıcaklık", 17.0, "°C");
			action("weather.humidity", "Hava durumu", "Nem", 64.0, "%");
			action("weather.wind", "Hava durumu", "Rüzgar", 12.0, "km/s");
			action("weather.max", "Hava durumu", "En yüksek", 19.0, "°C");
			action("weather.min", "Hava durumu", "En düşük", 12.0, "°C");
			s.Readings["weather.desc"] = new Reading
			{
				Key = "weather.desc",
				Group = "Hava durumu",
				Label = "Durum",
				Text = "Parçalı bulutlu",
				Value = 2.0
			};
			action2("weather.city", "Hava durumu", "Konum", "Istanbul");
			action("weather.feels", "Hava durumu", "Hissedilen", 16.0, "°C");
			action("weather.code", "Hava durumu", "Hava kodu", 2.0, string.Empty);
			action("weather.isday", "Hava durumu", "Gündüz", 1.0, string.Empty);
			int[] array = new int[6] { 2, 3, 61, 80, 3, 0 };
			double[] array2 = new double[6] { 18.0, 17.0, 15.0, 14.0, 13.0, 12.0 };
			string[] array3 = new string[6] { "15:00", "18:00", "21:00", "00:00", "03:00", "06:00" };
			int[] array4 = new int[6] { 1, 1, 0, 0, 0, 1 };
			for (int i = 1; i <= 6; i++)
			{
				action2("weather.h" + i + ".time", "Hava durumu", "Saatlik tahmin " + i + ": saat", array3[i - 1]);
				action("weather.h" + i + ".temp", "Hava durumu", "Saatlik tahmin " + i + ": sıcaklık", array2[i - 1], "°C");
				action("weather.h" + i + ".code", "Hava durumu", "Saatlik tahmin " + i + ": hava kodu", array[i - 1], string.Empty);
				action("weather.h" + i + ".isday", "Hava durumu", "Saatlik tahmin " + i + ": gündüz", array4[i - 1], string.Empty);
			}
			int[] array5 = new int[4] { 63, 3, 0, 95 };
			double[] array6 = new double[4] { 16.0, 18.0, 21.0, 19.0 };
			double[] array7 = new double[4] { 11.0, 10.0, 12.0, 13.0 };
			for (int j = 1; j <= 4; j++)
			{
				DateTime dateTime = DateTime.Now.AddDays(j);
				string abbreviatedDayName = Lang.Culture.DateTimeFormat.GetAbbreviatedDayName(dateTime.DayOfWeek);
				action2("weather.d" + j + ".day", "Hava durumu", "Günlük tahmin " + j + ": gün adı", (abbreviatedDayName.Length <= 0) ? abbreviatedDayName : (char.ToUpper(abbreviatedDayName[0]) + abbreviatedDayName.Substring(1)));
				action("weather.d" + j + ".max", "Hava durumu", "Günlük tahmin " + j + ": en yüksek", array6[j - 1], "°C");
				action("weather.d" + j + ".min", "Hava durumu", "Günlük tahmin " + j + ": en düşük", array7[j - 1], "°C");
				action("weather.d" + j + ".code", "Hava durumu", "Günlük tahmin " + j + ": hava kodu", array5[j - 1], string.Empty);
			}
			double num = func(144.0, 12.0, 2.0);
			action("fps", "Oyun", "FPS", num, "FPS");
			action("fps.frametime", "Oyun", "Kare süresi", 1000.0 / num, "ms");
			action("fps.max", "Oyun", "FPS en yüksek", 158.0, "FPS");
			action("fps.min", "Oyun", "FPS en düşük (60 sn)", 121.0, "FPS");
			action("fps.avg", "Oyun", "FPS ortalama (60 sn)", 143.0, "FPS");
			action2("fps.app", "Oyun", "FPS uygulaması", "Demo");
			DateTime now = DateTime.Now;
			action2("time", "Saat", "Saat", now.ToString("HH:mm"));
			action2("time.sec", "Saat", "Saat", now.ToString("HH:mm:ss"));
			action2("time.h", "Saat", "Saat (yalnızca saat)", now.ToString("HH"));
			action2("time.m", "Saat", "Saat (yalnızca dakika)", now.ToString("mm"));
			action2("date.dm", "Saat", "Gün ve tarih", now.ToString("dddd, d MMMM", Lang.Culture));
			action2("date", "Saat", "Tarih", now.ToString("dd.MM.yyyy"));
			action2("date.long", "Saat", "Tarih (uzun)", SystemSources.LongDate(now, Lang.Culture));
			action2("day", "Saat", "Gün", SystemSources.DayName(now));
			action2("uptime", "Sistem", "Çalışma süresi", "2" + Lang.T("g") + " 05:41");
			SystemSources.ClockExtras(s, now);
			action("drive.C.pct", "Sürücüler", "C:\\ doluluk", 62.0, "%");
			action("drive.D.pct", "Sürücüler", "D:\\ doluluk", 41.0, "%");
			action("drive.E.pct", "Sürücüler", "E:\\ doluluk", 78.0, "%");
			action("disk1.temp", "Disk 1", "Sıcaklık", func(44.0, 3.0, 2.0), "°C");
			action("disk2.temp", "Disk 2", "Sıcaklık", func(39.0, 2.0, 4.0), "°C");
			action("disk1.used.pct", "Disk 1", "Doluluk", 62.0, "%");
			action("gpu.vram.free", "Ekran kartı", "VRAM boş", 16.0 - func(7.4, 1.2, 3.0), "GB");
			DemoHardware(s, func);
			MusicSource.FillDemo(t);
			MusicSource.AddReadings(s);
			if (t == 0)
			{
				for (int m = -120; m < 0; m++)
				{
					Snapshot snap = Demo2(m);
					Finish(snap, new AppConfig());
				}
			}
			Finish(s, _cfg());
			return s;
		}

		private static void DemoHardware(Snapshot s, Func<double, double, double, double> wave)
		{
			int idx = 0;
			Action<string, string, string, string, string, double, string, string> action = delegate(string kind, string hwId, string hwName, string type, string name, double v, string unit, string shortKey)
			{
				string text = hwId + "/" + type.ToLowerInvariant() + "/" + idx++;
				s.Readings["lhm:" + text] = new Reading
				{
					Key = "lhm:" + text,
					Group = "Tüm sensörler / " + hwName,
					Label = name + " (" + type + ")",
					Value = v,
					Unit = unit,
					Source = text,
					Hw = hwName,
					HwKind = kind,
					HwId = hwId,
					SType = type,
					Name = name,
					SIndex = idx
				};
				if (shortKey != null && s.Readings.TryGetValue(shortKey, out var value))
				{
					value.Source = text;
				}
			};
			string arg = "AMD Ryzen 7 9800X3D";
			string arg2 = "/amdcpu/0";
			action("cpu", arg2, arg, "Temperature", "Core (Tctl/Tdie)", wave(47.0, 4.0, 1.0), "°C", "cpu.temp");
			action("cpu", arg2, arg, "Temperature", "CCD1 (Tdie)", wave(44.0, 4.0, 2.0), "°C", null);
			action("cpu", arg2, arg, "Load", "CPU Total", wave(12.0, 8.0, 0.0), "%", "cpu.load");
			for (int i = 1; i <= 8; i++)
			{
				action("cpu", arg2, arg, "Load", "CPU Core #" + i, Math.Max(0.0, wave(10.0, 10.0, i)), "%", null);
			}
			for (int j = 1; j <= 8; j++)
			{
				action("cpu", arg2, arg, "Clock", "Core #" + j, wave(4800.0, 300.0, j), "MHz", null);
			}
			action("cpu", arg2, arg, "Clock", "Bus Speed", 100.0, "MHz", null);
			action("cpu", arg2, arg, "Power", "Package", wave(34.0, 10.0, 0.0), "W", "cpu.power");
			action("cpu", arg2, arg, "Power", "Cores", wave(4.0, 2.0, 0.0), "W", null);
			action("cpu", arg2, arg, "Voltage", "Core (SVI3 TFN)", wave(0.98, 0.05, 2.0), "V", "cpu.voltage");
			for (int k = 1; k <= 8; k++)
			{
				action("cpu", arg2, arg, "Voltage", "Core #" + k + " VID", wave(1.0, 0.08, k), "V", null);
			}
			action("cpu", arg2, arg, "Current", "Core (SVI3 TFN)", wave(4.0, 2.0, 2.0), "A", null);
			string arg3 = "MSI MPG X870E CARBON WIFI (MS-7E49) (Nuvoton NCT6687D)";
			string arg4 = "/lpc/nct6687d/0";
			action("superio", arg4, arg3, "Temperature", "CPU", wave(47.0, 3.0, 1.0), "°C", null);
			action("superio", arg4, arg3, "Temperature", "System", wave(48.0, 1.0, 2.0), "°C", "mb.temp");
			action("superio", arg4, arg3, "Temperature", "MOS", wave(48.0, 2.0, 3.0), "°C", null);
			action("superio", arg4, arg3, "Voltage", "+12V", 12.12, "V", null);
			action("superio", arg4, arg3, "Voltage", "+5V", 5.01, "V", null);
			action("superio", arg4, arg3, "Voltage", "CPU NB/SoC", 1.206, "V", null);
			action("superio", arg4, arg3, "Voltage", "Vcore", wave(0.98, 0.05, 4.0), "V", null);
			action("superio", arg4, arg3, "Fan", "CPU Fan", wave(612.0, 10.0, 0.0), "RPM", "cpu.fan");
			action("superio", arg4, arg3, "Fan", "System Fan #1", wave(738.0, 20.0, 1.0), "RPM", null);
			action("superio", arg4, arg3, "Fan", "System Fan #2", wave(459.0, 20.0, 2.0), "RPM", null);
			action("superio", arg4, arg3, "Control", "CPU Fan", 35.0, "%", null);
			string arg5 = "Total Memory";
			string arg6 = "/ram";
			action("memory", arg6, arg5, "Load", "Memory", wave(19.0, 2.0, 0.0), "%", null);
			action("memory", arg6, arg5, "Data", "Memory Used", wave(11.2, 0.4, 0.0), "GB", null);
			action("memory", arg6, arg5, "Data", "Memory Available", wave(53.6, 0.4, 0.0), "GB", null);
			action("memory", "/memory/dimm/1", "DIMM #1 G.Skill F5-6000J3040G32G", "Temperature", "Temperature", wave(38.0, 1.0, 0.0), "°C", null);
			action("memory", "/memory/dimm/3", "DIMM #3 G.Skill F5-6000J3040G32G", "Temperature", "Temperature", wave(38.0, 1.0, 2.0), "°C", null);
			string arg7 = "NVIDIA GeForce RTX 5070 Ti";
			string arg8 = "/gpu-nvidia/0";
			action("gpu", arg8, arg7, "Temperature", "GPU Core", wave(41.0, 4.0, 8.0), "°C", "gpu.temp");
			action("gpu", arg8, arg7, "Temperature", "GPU Memory Junction", wave(50.0, 3.0, 8.0), "°C", "gpu.memtemp");
			action("gpu", arg8, arg7, "Load", "GPU Core", Math.Max(0.0, wave(10.0, 10.0, 7.0)), "%", "gpu.load");
			action("gpu", arg8, arg7, "Load", "GPU Memory Controller", 5.0, "%", null);
			action("gpu", arg8, arg7, "Load", "GPU Video Engine", 0.0, "%", null);
			action("gpu", arg8, arg7, "Clock", "GPU Core", wave(427.0, 200.0, 9.0), "MHz", "gpu.clock");
			action("gpu", arg8, arg7, "Clock", "GPU Memory", 875.0, "MHz", "gpu.memclock");
			action("gpu", arg8, arg7, "Power", "GPU Package", wave(44.0, 20.0, 7.0), "W", "gpu.power");
			action("gpu", arg8, arg7, "Voltage", "GPU Core", 0.81, "V", "gpu.voltage");
			action("gpu", arg8, arg7, "Fan", "GPU Fan 1", 0.0, "RPM", "gpu.fan");
			action("gpu", arg8, arg7, "Fan", "GPU Fan 2", 0.0, "RPM", null);
			action("gpu", arg8, arg7, "SmallData", "GPU Memory Used", 1879.0, "MB", null);
			action("gpu", arg8, arg7, "Throughput", "GPU PCIe Rx", 1200000.0, "B/s", null);
			string arg9 = "KINGSTON SNV2S1000G (C:)";
			string arg10 = "/nvme/0";
			action("storage", arg10, arg9, "Temperature", "Composite Temperature", wave(45.0, 1.0, 0.0), "°C", "disk.temp");
			action("storage", arg10, arg9, "Level", "Available Spare", 100.0, "%", null);
			action("storage", arg10, arg9, "Level", "Percentage Used", 2.0, "%", null);
			action("storage", arg10, arg9, "Load", "Used Space", 62.0, "%", null);
			action("storage", arg10, arg9, "Load", "Total Activity", Math.Max(0.0, wave(2.0, 3.0, 2.0)), "%", "disk.activity");
			action("storage", arg10, arg9, "Throughput", "Read Rate", Math.Max(0.0, wave(2000000.0, 3000000.0, 1.0)), "B/s", "disk.read");
			action("storage", arg10, arg9, "Throughput", "Write Rate", Math.Max(0.0, wave(1000000.0, 1000000.0, 5.0)), "B/s", "disk.write");
			action("storage", arg10, arg9, "Data", "Data Read", 19551.0, "GB", null);
			action("storage", arg10, arg9, "Data", "Data Written", 17549.0, "GB", null);
			string arg11 = "KINGSTON SNV2S1000G (D:)";
			string arg12 = "/nvme/1";
			action("storage", arg12, arg11, "Temperature", "Composite Temperature", wave(43.0, 1.0, 3.0), "°C", null);
			action("storage", arg12, arg11, "Load", "Used Space", 41.0, "%", null);
			action("storage", arg12, arg11, "Throughput", "Read Rate", 0.0, "B/s", null);
			string arg13 = "Realtek Gaming 2.5GbE Family Controller";
			string arg14 = "/nic/1";
			action("network", arg14, arg13, "Throughput", "Download Speed", Math.Max(0.0, wave(100000.0, 90000.0, 0.0)), "B/s", null);
			action("network", arg14, arg13, "Throughput", "Upload Speed", Math.Max(0.0, wave(20000.0, 15000.0, 0.0)), "B/s", null);
			action("network", arg14, arg13, "Data", "Data Downloaded", 5.78, "GB", null);
			action("network", arg14, arg13, "Load", "Network Utilization", 0.1, "%", null);
		}

		private Snapshot Demo2(int t)
		{
			Snapshot s = new Snapshot();
			Action<string, double, string> action = delegate(string k, double v, string u)
			{
				s.Readings[k] = new Reading
				{
					Key = k,
					Value = v,
					Unit = u
				};
			};
			action("cpu.load", 38.0 + 22.0 * Math.Sin((double)t / 6.0) + _rnd.NextDouble() * 6.0, "%");
			action("gpu.load", Math.Min(100.0, 55.0 + 38.0 * Math.Sin((double)(t + 7) / 6.0) + _rnd.NextDouble() * 6.0), "%");
			action("cpu.temp", 62.0 + 8.0 * Math.Sin((double)(t + 1) / 6.0), "°C");
			action("gpu.temp", 58.0 + 10.0 * Math.Sin((double)(t + 8) / 6.0), "°C");
			action("ram.load", 46.0 + 5.0 * Math.Sin((double)(t + 4) / 6.0), "%");
			action("net.down", Math.Max(0.0, 4500000.0 + 4000000.0 * Math.Sin((double)t / 6.0)), "B/s");
			action("net.up", Math.Max(0.0, 350000.0 + 300000.0 * Math.Sin((double)(t + 3) / 6.0)), "B/s");
			action("fps", 144.0 + 12.0 * Math.Sin((double)(t + 2) / 6.0), "FPS");
			return s;
		}

		public void Dispose()
		{
			_stop = true;
			if (_thread != null)
			{
				_thread.Join(2000);
			}
			if (_sys != null)
			{
				_sys.Dispose();
			}
			if (_lhm != null)
			{
				_lhm.Dispose();
			}
			if (_music != null)
			{
				_music.Dispose();
			}
			if (_share != null)
			{
				_share.Dispose();
			}
		}
	}
}
