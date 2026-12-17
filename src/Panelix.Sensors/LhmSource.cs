using System;
using System.Collections.Generic;
using System.Linq;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.PawnIo;

namespace Panelix.Sensors
{
	public sealed class LhmSource : IDisposable
	{
		private Computer _pc;

		private readonly NvmlPower _nvml = new NvmlPower();

		public bool PawnIoInstalled { get; private set; }

		public string Error { get; private set; }

		public LhmSource()
		{
			try
			{
				try
				{
					PawnIoInstalled = PawnIo.IsInstalled;
				}
				catch
				{
					PawnIoInstalled = false;
				}
				_pc = new Computer
				{
					IsCpuEnabled = true,
					IsGpuEnabled = true,
					IsMemoryEnabled = true,
					IsMotherboardEnabled = true,
					IsControllerEnabled = true,
					IsNetworkEnabled = true,
					IsStorageEnabled = true,
					IsPsuEnabled = true,
					IsBatteryEnabled = true,
					IsPowerMonitorEnabled = true
				};
				_pc.Open();
				Log.Write("LibreHardwareMonitor acildi. PawnIO kurulu: " + PawnIoInstalled);
			}
			catch (Exception ex)
			{
				Error = ex.Message;
				Log.Write("LibreHardwareMonitor acilamadi: " + ex);
				_pc = null;
			}
		}

		private static IEnumerable<IHardware> All(IEnumerable<IHardware> hw)
		{
			foreach (IHardware h in hw)
			{
				yield return h;
				foreach (IHardware item in All(h.SubHardware))
				{
					yield return item;
				}
			}
		}

		// Sensor basina bir kez hazirlanan kayit sablonu: her turda yalnizca deger degisir (R45; eskiden sensor basina 6 dize birlestirme)
		private readonly Dictionary<ISensor, Reading> _templates = new Dictionary<ISensor, Reading>();

		private DateTime _fullAt = DateTime.MinValue;

		/// <summary>Donanim bu turda guncellenmeli mi: ekrandaki tema / paylasim / acik pencere bu donanimin bir degerini kullaniyor mu (R44).</summary>
		private static bool Wanted(IHardware h, SensorDemand d, Dictionary<string, string> overrides)
		{
			if (d == null || d.All)
			{
				return true;
			}
			string hwId = h.Identifier.ToString();
			foreach (string k in d.Keys)
			{
				if (k.StartsWith("lhm:" + hwId + "/", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
				string id;
				if (overrides != null && overrides.TryGetValue(k, out id) && id != null && id.StartsWith(hwId + "/", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			switch (h.HardwareType)
			{
			case HardwareType.Cpu:
				foreach (string k in d.Keys)
				{
					if (k.StartsWith("cpu.", StringComparison.OrdinalIgnoreCase) && !k.StartsWith("cpu.fan", StringComparison.OrdinalIgnoreCase))
					{
						return true;
					}
				}
				return false;
			case HardwareType.GpuNvidia:
			case HardwareType.GpuAmd:
			case HardwareType.GpuIntel:
				return d.Has("gpu.");
			case HardwareType.Memory:
				return d.Has("ram.speed") || d.Has("memory");
			case HardwareType.Motherboard:
			case HardwareType.SuperIO:
			case HardwareType.Cooler:
			case HardwareType.EmbeddedController:
				return d.Has("mb.") || d.Has("fan") || d.Has("cpu.fan") || d.Has("pump") || d.Has("liquid.");
			case HardwareType.Storage:
				return d.Has("disk");
			case HardwareType.Psu:
				return d.Has("psu");
			case HardwareType.Battery:
				return d.Has("battery");
			default:
				return false;
			}
		}

		public void Collect(Snapshot snap, Dictionary<string, string> overrides, SensorDemand demand = null)
		{
			if (_pc == null)
			{
				return;
			}
			// Gerekmeyen donanim da 60 sn'de bir guncellenir: Sensorler sayfasi acilinca degerler cok eski olmasin
			bool full = (DateTime.UtcNow - _fullAt).TotalSeconds >= 60.0;
			if (full)
			{
				_fullAt = DateTime.UtcNow;
			}
			List<IHardware> list = new List<IHardware>();
			foreach (IHardware item in _pc.Hardware)
			{
				try
				{
					bool want = full || Wanted(item, demand, overrides);
					if (!want)
					{
						foreach (IHardware sub in item.SubHardware)
						{
							if (Wanted(sub, demand, overrides))
							{
								want = true;
								break;
							}
						}
					}
					if (!want)
					{
						continue;
					}
					item.Update();
					IHardware[] subHardware = item.SubHardware;
					foreach (IHardware hardware in subHardware)
					{
						hardware.Update();
					}
				}
				catch (Exception __e1)
				{
					Log.Debug("LhmSource:165", __e1);
				}
			}
			list.AddRange(All(_pc.Hardware));
			foreach (IHardware item2 in list)
			{
				ISensor[] sensors = item2.Sensors;
				foreach (ISensor sensor in sensors)
				{
					Reading tpl;
					if (!_templates.TryGetValue(sensor, out tpl))
					{
						string text = KindOf(item2.HardwareType);
						tpl = new Reading();
						tpl.Key = "lhm:" + sensor.Identifier;
						tpl.Group = "Tüm sensörler / " + item2.Name;
						tpl.Label = string.Concat(sensor.Name, " (", sensor.SensorType, ")");
						tpl.Unit = (sensor.SensorType == SensorType.Throughput) ? "B/s" : UnitOf(sensor.SensorType);
						tpl.Source = sensor.Identifier.ToString();
						tpl.Hw = (item2.Parent == null || !(text == "superio")) ? item2.Name : (item2.Parent.Name + " (" + item2.Name + ")");
						tpl.HwKind = text;
						tpl.HwId = item2.Identifier.ToString();
						tpl.SType = sensor.SensorType.ToString();
						tpl.Name = sensor.Name;
						tpl.SIndex = sensor.Index;
						_templates[sensor] = tpl;
					}
					Reading reading2 = tpl.Copy();
					reading2.Value = ((!sensor.Value.HasValue) ? null : new double?(sensor.Value.Value));
					if (!reading2.Value.HasValue && sensor.SensorType == SensorType.Throughput)
					{
						reading2.Unit = UnitOf(sensor.SensorType);
					}
					snap.Readings[reading2.Key] = reading2;
				}
			}
			IHardware hardware2 = list.FirstOrDefault((IHardware h) => h.HardwareType == HardwareType.Cpu);
			if (hardware2 != null)
			{
				Cpu(snap, hardware2);
			}
			IHardware hardware3 = PickGpu(list);
			if (hardware3 != null)
			{
				Gpu(snap, hardware3);
			}
			IHardware hardware4 = list.FirstOrDefault((IHardware h) => h.HardwareType == HardwareType.Motherboard);
			if (hardware4 != null)
			{
				Text(snap, "mb.model", "Sistem", "Anakart", hardware4.Name);
			}
			Fans(snap, list);
			int num = 0;
			foreach (IHardware item3 in list.Where((IHardware h) => h.HardwareType == HardwareType.Storage))
			{
				num++;
				Storage(snap, item3, "disk" + num);
				if (num == 1)
				{
					Storage(snap, item3, "disk");
				}
			}
			if (hardware2 != null)
			{
				Tag(snap, "İşlemci", hardware2);
			}
			if (hardware3 != null)
			{
				Tag(snap, "Ekran kartı", hardware3);
			}
			IHardware hardware5 = list.FirstOrDefault((IHardware h) => h.HardwareType == HardwareType.SuperIO) ?? hardware4;
			if (hardware5 != null)
			{
				Tag(snap, "Soğutma", hardware5);
				string[] array = new string[2] { "mb.model", "mb.temp" };
				foreach (string key in array)
				{
					Reading reading3 = snap.Get(key);
					if (reading3 != null)
					{
						reading3.Attach = hardware5.Identifier.ToString();
					}
				}
			}
			num = 0;
			foreach (IHardware item4 in list.Where((IHardware h) => h.HardwareType == HardwareType.Storage))
			{
				num++;
				Tag(snap, "Disk " + num, item4);
				if (num == 1)
				{
					Tag(snap, "Disk", item4);
				}
			}
			if (overrides == null)
			{
				return;
			}
			foreach (KeyValuePair<string, string> @override in overrides)
			{
				Reading reading4 = snap.Get("lhm:" + @override.Value);
				if (reading4 != null)
				{
					Reading reading5 = snap.Get(@override.Key);
					snap.Readings[@override.Key] = new Reading
					{
						Key = @override.Key,
						Group = ((reading5 == null) ? "Özel" : reading5.Group),
						Label = ((reading5 == null) ? @override.Key : reading5.Label),
						Value = reading4.Value,
						Unit = reading4.Unit,
						Source = @override.Value + " (elle secildi)",
						Attach = reading5?.Attach
					};
				}
			}
		}

		private static string KindOf(HardwareType t)
		{
			switch (t)
			{
			case HardwareType.Cpu:
				return "cpu";
			case HardwareType.Motherboard:
				return "mb";
			case HardwareType.SuperIO:
				return "superio";
			case HardwareType.Memory:
				return "memory";
			case HardwareType.GpuNvidia:
			case HardwareType.GpuAmd:
			case HardwareType.GpuIntel:
				return "gpu";
			case HardwareType.Storage:
				return "storage";
			case HardwareType.Network:
				return "network";
			case HardwareType.Battery:
				return "battery";
			case HardwareType.Psu:
				return "psu";
			case HardwareType.Cooler:
				return "cooler";
			case HardwareType.EmbeddedController:
				return "ec";
			default:
				return "other";
			}
		}

		private static IHardware PickGpu(List<IHardware> hw)
		{
			HardwareType[] array = new HardwareType[3]
			{
				HardwareType.GpuNvidia,
				HardwareType.GpuAmd,
				HardwareType.GpuIntel
			};
			HardwareType[] array2 = array;
			foreach (HardwareType t in array2)
			{
				IHardware hardware = hw.FirstOrDefault((IHardware h) => h.HardwareType == t);
				if (hardware != null)
				{
					return hardware;
				}
			}
			return null;
		}

		private void Cpu(Snapshot snap, IHardware cpu)
		{
			Text(snap, "cpu.model", "İşlemci", "Model", cpu.Name);
			Put(snap, "cpu.load", "İşlemci", "Kullanım", Find(cpu, SensorType.Load, "CPU Total"), "%");
			Put(snap, "cpu.temp", "İşlemci", "Sıcaklık", Find(cpu, SensorType.Temperature, "Core (Tctl/Tdie)", "CPU Package", "Core (Tctl)", "Tdie", "Package", "Core Average", "Core Max"), "°C");
			List<ISensor> list = cpu.Sensors.Where(delegate(ISensor s)
			{
				int result;
				if (s.SensorType == SensorType.Clock && s.Name.StartsWith("Core #") && !s.Name.Contains("Effective") && s.Value.HasValue)
				{
					float? value = s.Value;
					result = ((value.HasValue && value.GetValueOrDefault() > 0f) ? 1 : 0);
				}
				else
				{
					result = 0;
				}
				return (byte)result != 0;
			}).ToList();
			if (list.Count > 0)
			{
				Num(snap, "cpu.clock", "İşlemci", "Frekans (ortalama)", ((IEnumerable<ISensor>)list).Average((Func<ISensor, double>)((ISensor s) => s.Value.Value)), "MHz", "cekirdek ortalamasi");
				Num(snap, "cpu.clock.max", "İşlemci", "Frekans (en yüksek)", ((IEnumerable<ISensor>)list).Max((Func<ISensor, double>)((ISensor s) => s.Value.Value)), "MHz", "en hizli cekirdek");
			}
			Put(snap, "cpu.power", "İşlemci", "Güç", Find(cpu, SensorType.Power, "Package", "CPU Package", "Core (SVI2 TFN)", "CPU Cores"), "W");
			Put(snap, "cpu.voltage", "İşlemci", "Voltaj", Find(cpu, SensorType.Voltage, "Core (SVI2 TFN)", "Core (SVI3 TFN)", "CPU Core", "Core", "Core #1 VID", "Core #1"), "V");
			List<ISensor> list2 = cpu.Sensors.Where((ISensor s) => s.SensorType == SensorType.Load && s.Name.StartsWith("CPU Core #")).ToList();
			Num(snap, "cpu.threads", "İşlemci", "İş parçacığı", (list2.Count <= 0) ? Environment.ProcessorCount : list2.Count, string.Empty, string.Empty);
			ISensor sensor = (from s in list2
				where s.Value.HasValue
				orderby s.Value.Value descending
				select s).FirstOrDefault();
			if (sensor != null)
			{
				Num(snap, "cpu.load.max", "İşlemci", "En yoğun çekirdek", sensor.Value.Value, "%", sensor.Identifier.ToString());
			}
		}

		private void Gpu(Snapshot snap, IHardware gpu)
		{
			Text(snap, "gpu.model", "Ekran kartı", "Model", gpu.Name);
			Put(snap, "gpu.load", "Ekran kartı", "Kullanım", Find(gpu, SensorType.Load, "GPU Core", "D3D 3D", "GPU"), "%");
			Put(snap, "gpu.temp", "Ekran kartı", "Sıcaklık", Find(gpu, SensorType.Temperature, "GPU Core", "GPU", "GPU VR SoC"), "°C");
			Put(snap, "gpu.hotspot", "Ekran kartı", "Sıcak nokta", Find(gpu, SensorType.Temperature, "GPU Hot Spot", "GPU Hotspot", "GPU Junction"), "°C");
			Put(snap, "gpu.memtemp", "Ekran kartı", "Bellek sıcaklığı", Find(gpu, SensorType.Temperature, "GPU Memory Junction", "GPU Memory"), "°C");
			Put(snap, "gpu.clock", "Ekran kartı", "Çekirdek frekansı", Find(gpu, SensorType.Clock, "GPU Core", "GPU Shader"), "MHz");
			Put(snap, "gpu.memclock", "Ekran kartı", "Bellek frekansı", Find(gpu, SensorType.Clock, "GPU Memory"), "MHz");
			Put(snap, "gpu.power", "Ekran kartı", "Güç", Find(gpu, SensorType.Power, "GPU Package", "GPU Power", "GPU Core", "GPU Board Power"), "W");
			if (gpu.HardwareType == HardwareType.GpuNvidia)
			{
				ISensor sensor = Find(gpu, SensorType.Load, "GPU Board Power", "GPU Power");
				if (_nvml.TryRead(gpu.Name, (sensor == null) ? null : new double?(sensor.Value.Value), out var watts, out var limitW, out var source))
				{
					Num(snap, "gpu.power", "Ekran kartı", "Güç", watts, "W", "nvml:" + source);
					if (limitW > 0.0)
					{
						Num(snap, "gpu.power.limit", "Ekran kartı", "Güç sınırı", limitW, "W", "nvml");
					}
				}
			}
			Put(snap, "gpu.voltage", "Ekran kartı", "Voltaj", Find(gpu, SensorType.Voltage, "GPU Core"), "V");
			Put(snap, "gpu.fan", "Ekran kartı", "Fan hızı", gpu.Sensors.FirstOrDefault((ISensor s) => s.SensorType == SensorType.Fan), "RPM");
			Put(snap, "gpu.fan.pct", "Ekran kartı", "Fan yüzdesi", gpu.Sensors.FirstOrDefault((ISensor s) => s.SensorType == SensorType.Control), "%");
			ISensor sensor2 = Find(gpu, SensorType.SmallData, "GPU Memory Used", "D3D Dedicated Memory Used");
			ISensor sensor3 = Find(gpu, SensorType.SmallData, "GPU Memory Total");
			ISensor sensor4 = Find(gpu, SensorType.SmallData, "GPU Memory Free");
			if (sensor2 != null && sensor2.Value.HasValue)
			{
				Num(snap, "gpu.vram.used", "Ekran kartı", "VRAM kullanılan", (double)sensor2.Value.Value / 1024.0, "GB", sensor2.Identifier.ToString());
			}
			double? num = null;
			if (sensor3 != null && sensor3.Value.HasValue)
			{
				num = sensor3.Value.Value;
			}
			else if (sensor2 != null && sensor4 != null && sensor2.Value.HasValue && sensor4.Value.HasValue)
			{
				num = sensor2.Value.Value + sensor4.Value.Value;
			}
			if (num.HasValue)
			{
				Num(snap, "gpu.vram.total", "Ekran kartı", "VRAM toplam", num.Value / 1024.0, "GB", string.Empty);
			}
			if (num.HasValue && sensor2 != null && sensor2.Value.HasValue)
			{
				Num(snap, "gpu.vram.free", "Ekran kartı", "VRAM boş", Math.Max(0.0, num.Value - (double)sensor2.Value.Value) / 1024.0, "GB", string.Empty);
			}
			ISensor sensor5 = Find(gpu, SensorType.Load, "GPU Memory");
			if (sensor5 != null)
			{
				Put(snap, "gpu.vram.load", "Ekran kartı", "VRAM doluluk", sensor5, "%");
			}
			else if (sensor2 != null && num.HasValue && num.HasValue && num.GetValueOrDefault() > 0.0 && sensor2.Value.HasValue)
			{
				Num(snap, "gpu.vram.load", "Ekran kartı", "VRAM doluluk", (double)sensor2.Value.Value / num.Value * 100.0, "%", string.Empty);
			}
		}

		private void Fans(Snapshot snap, List<IHardware> hardware)
		{
			List<ISensor> list = hardware.Where((IHardware h) => h.HardwareType == HardwareType.SuperIO || h.HardwareType == HardwareType.Cooler || h.HardwareType == HardwareType.EmbeddedController).SelectMany((IHardware h) => h.Sensors.Where((ISensor s) => s.SensorType == SensorType.Fan)).ToList();
			ISensor s2 = list.FirstOrDefault((ISensor s) => s.Name.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0) ?? list.FirstOrDefault(delegate(ISensor s)
			{
				int result2;
				if (s.Value.HasValue)
				{
					float? value2 = s.Value;
					result2 = ((value2.HasValue && value2.GetValueOrDefault() > 0f) ? 1 : 0);
				}
				else
				{
					result2 = 0;
				}
				return (byte)result2 != 0;
			});
			Put(snap, "cpu.fan", "İşlemci", "Fan hızı", s2, "RPM");
			ISensor s3 = list.FirstOrDefault((ISensor s) => s.Name.IndexOf("Pump", StringComparison.OrdinalIgnoreCase) >= 0 || s.Name.IndexOf("AIO", StringComparison.OrdinalIgnoreCase) >= 0);
			Put(snap, "pump", "Soğutma", "Su pompası", s3, "RPM");
			int num = 0;
			foreach (ISensor item in list)
			{
				num++;
				Put(snap, "fan" + num, "Soğutma", item.Name, item, "RPM");
			}
			List<ISensor> source = hardware.Where((IHardware h) => h.HardwareType == HardwareType.SuperIO).SelectMany((IHardware h) => h.Sensors.Where((ISensor s) => s.SensorType == SensorType.Temperature)).ToList();
			ISensor s4 = source.FirstOrDefault((ISensor s) => s.Name.IndexOf("System", StringComparison.OrdinalIgnoreCase) >= 0 || s.Name.IndexOf("Motherboard", StringComparison.OrdinalIgnoreCase) >= 0) ?? source.FirstOrDefault(delegate(ISensor s)
			{
				int result;
				if (s.Value.HasValue)
				{
					float? value = s.Value;
					result = ((value.HasValue && value.GetValueOrDefault() > 0f) ? 1 : 0);
				}
				else
				{
					result = 0;
				}
				return (byte)result != 0;
			});
			Put(snap, "mb.temp", "Sistem", "Anakart sıcaklığı", s4, "°C");
			ISensor s5 = hardware.SelectMany((IHardware h) => h.Sensors).FirstOrDefault((ISensor s) => s.SensorType == SensorType.Temperature && (s.Name.IndexOf("Liquid", StringComparison.OrdinalIgnoreCase) >= 0 || s.Name.IndexOf("Coolant", StringComparison.OrdinalIgnoreCase) >= 0));
			Put(snap, "liquid.temp", "Soğutma", "Sıvı sıcaklığı", s5, "°C");
		}

		private void Storage(Snapshot snap, IHardware st, string prefix)
		{
			string group = ((!(prefix == "disk")) ? ("Disk " + prefix.Substring(4)) : "Disk");
			Text(snap, prefix + ".model", group, "Model", st.Name);
			Put(snap, prefix + ".temp", group, "Sıcaklık", st.Sensors.FirstOrDefault((ISensor s) => s.SensorType == SensorType.Temperature), "°C");
			Put(snap, prefix + ".activity", group, "Etkinlik", Find(st, SensorType.Load, "Total Activity"), "%");
			Put(snap, prefix + ".used.pct", group, "Doluluk", Find(st, SensorType.Load, "Used Space"), "%");
			ISensor sensor = Find(st, SensorType.Throughput, "Read Rate");
			ISensor sensor2 = Find(st, SensorType.Throughput, "Write Rate");
			if (sensor != null && sensor.Value.HasValue)
			{
				Num(snap, prefix + ".read", group, "Okuma hızı", sensor.Value.Value, "B/s", sensor.Identifier.ToString());
			}
			if (sensor2 != null && sensor2.Value.HasValue)
			{
				Num(snap, prefix + ".write", group, "Yazma hızı", sensor2.Value.Value, "B/s", sensor2.Identifier.ToString());
			}
		}

		private static void Tag(Snapshot snap, string group, IHardware h)
		{
			string attach = h.Identifier.ToString();
			foreach (Reading value in snap.Readings.Values)
			{
				if (value.Group == group && value.Attach == null && !value.Key.StartsWith("lhm:"))
				{
					value.Attach = attach;
				}
			}
		}

		private static ISensor Find(IHardware h, SensorType type, params string[] names)
		{
			foreach (string i in names)
			{
				ISensor sensor = h.Sensors.FirstOrDefault((ISensor x) => x.SensorType == type && string.Equals(x.Name, i, StringComparison.OrdinalIgnoreCase) && x.Value.HasValue);
				if (sensor != null)
				{
					return sensor;
				}
			}
			return null;
		}

		private static void Put(Snapshot snap, string key, string group, string label, ISensor s, string unit)
		{
			if (s != null && s.Value.HasValue)
			{
				Num(snap, key, group, label, s.Value.Value, unit, s.Identifier.ToString());
			}
		}

		private static void Num(Snapshot snap, string key, string group, string label, double v, string unit, string source)
		{
			snap.Readings[key] = new Reading
			{
				Key = key,
				Group = group,
				Label = label,
				Value = v,
				Unit = unit,
				Source = source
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
				Source = "LibreHardwareMonitor"
			};
		}

		private static string UnitOf(SensorType t)
		{
			switch (t)
			{
			case SensorType.Voltage:
				return "V";
			case SensorType.Current:
				return "A";
			case SensorType.Clock:
				return "MHz";
			case SensorType.Load:
				return "%";
			case SensorType.Temperature:
				return "°C";
			case SensorType.Fan:
				return "RPM";
			case SensorType.Flow:
				return "L/h";
			case SensorType.Control:
				return "%";
			case SensorType.Level:
				return "%";
			case SensorType.Power:
				return "W";
			case SensorType.Data:
				return "GB";
			case SensorType.SmallData:
				return "MB";
			case SensorType.Throughput:
				return "B/s";
			case SensorType.Frequency:
				return "Hz";
			case SensorType.Energy:
				return "mWh";
			case SensorType.Noise:
				return "dBA";
			case SensorType.Humidity:
				return "%";
			case SensorType.TimeSpan:
				return "s";
			default:
				return string.Empty;
			}
		}

		public void Dispose()
		{
			try
			{
				if (_pc != null)
				{
					_pc.Close();
				}
			}
			catch (Exception __e2)
			{
				Log.Debug("LhmSource:612", __e2);
			}
			_pc = null;
		}
	}
}
