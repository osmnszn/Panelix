using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Panelix.Sensors
{
	internal sealed class NvmlPower
	{
		private bool _initTried;

		private bool _ok;

		private IntPtr _dev = IntPtr.Zero;

		private string _devName;

		private ulong _lastEnergy;

		private long _lastTicks;

		private bool _haveEnergy;

		private bool _loggedChoice;

		public bool TryRead(string gpuName, double? boardPct, out double watts, out double limitW, out string source)
		{
			watts = 0.0;
			limitW = 0.0;
			source = null;
			if (!Init(gpuName))
			{
				return false;
			}
			uint milliwatts;
			double num = ((nvmlDeviceGetPowerUsage(_dev, out milliwatts) != 0) ? double.NaN : ((double)milliwatts / 1000.0));
			if (nvmlDeviceGetPowerManagementDefaultLimit(_dev, out var milliwatts2) == 0)
			{
				limitW = (double)milliwatts2 / 1000.0;
			}
			else if (nvmlDeviceGetEnforcedPowerLimit(_dev, out milliwatts2) == 0)
			{
				limitW = (double)milliwatts2 / 1000.0;
			}
			double num2 = double.NaN;
			if (nvmlDeviceGetTotalEnergyConsumption(_dev, out var millijoules) == 0)
			{
				long timestamp = Stopwatch.GetTimestamp();
				if (_haveEnergy && millijoules >= _lastEnergy)
				{
					double num3 = (double)(timestamp - _lastTicks) / (double)Stopwatch.Frequency;
					if (num3 >= 0.3)
					{
						num2 = (double)(millijoules - _lastEnergy) / 1000.0 / num3;
					}
				}
				if (!_haveEnergy || (double)(timestamp - _lastTicks) / (double)Stopwatch.Frequency >= 0.3)
				{
					_lastEnergy = millijoules;
					_lastTicks = timestamp;
					_haveEnergy = true;
				}
			}
			double num4 = ((!boardPct.HasValue || !(limitW > 0.0)) ? double.NaN : (boardPct.Value / 100.0 * limitW));
			if (!double.IsNaN(num4))
			{
				if (Near(num2, num4))
				{
					watts = num2;
					source = "nvml-enerji";
				}
				else if (Near(num, num4))
				{
					watts = num;
					source = "nvml-anlik";
				}
				else
				{
					watts = num4;
					source = "kart-yuzdesi";
				}
			}
			else if (Valid(num2))
			{
				watts = num2;
				source = "nvml-enerji";
			}
			else
			{
				if (!Valid(num))
				{
					return false;
				}
				watts = num;
				source = "nvml-anlik";
			}
			if (!_loggedChoice)
			{
				_loggedChoice = true;
				Log.Write(string.Format(CultureInfo.InvariantCulture, "Ekran karti gucu (NVML, {0}): enerji {1:0.#} W, anlik {2:0.#} W, kart yuzdesi {3} x sinir {4:0} W = {5:0.#} W -> {6}", _devName, num2, num, (!boardPct.HasValue) ? "yok" : (boardPct.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%"), limitW, num4, source));
			}
			return true;
		}

		private static bool Valid(double w)
		{
			return !double.IsNaN(w) && !double.IsInfinity(w) && w >= 0.0 && w < 2000.0;
		}

		private static bool Near(double w, double reference)
		{
			if (!Valid(w))
			{
				return false;
			}
			if (reference < 20.0)
			{
				return Math.Abs(w - reference) < 10.0;
			}
			return Math.Abs(w - reference) <= reference * 0.25;
		}

		private bool Init(string gpuName)
		{
			if (_initTried)
			{
				return _ok;
			}
			_initTried = true;
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
			{
				return false;
			}
			try
			{
				if (nvmlInit_v2() != 0)
				{
					return false;
				}
				if (nvmlDeviceGetCount_v2(out var count) != 0 || count == 0)
				{
					return false;
				}
				for (uint num = 0u; num < count; num++)
				{
					if (nvmlDeviceGetHandleByIndex_v2(num, out var device) == 0)
					{
						StringBuilder stringBuilder = new StringBuilder(96);
						string text = ((nvmlDeviceGetName(device, stringBuilder, (uint)stringBuilder.Capacity) != 0) ? string.Empty : stringBuilder.ToString());
						if (_dev == IntPtr.Zero || (!string.IsNullOrEmpty(gpuName) && gpuName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 && text.Length > 0))
						{
							_dev = device;
							_devName = text;
						}
					}
				}
				_ok = _dev != IntPtr.Zero;
				if (_ok)
				{
					Log.Write("NVML acildi: " + _devName);
				}
			}
			catch (DllNotFoundException)
			{
				_ok = false;
			}
			catch (EntryPointNotFoundException)
			{
				_ok = false;
			}
			catch (Exception ex3)
			{
				Log.Write("NVML acilamadi: " + ex3.Message);
				_ok = false;
			}
			return _ok;
		}

		[DllImport("nvml.dll")]
		private static extern int nvmlInit_v2();

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetCount_v2(out uint count);

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

		[DllImport("nvml.dll", CharSet = CharSet.Ansi)]
		private static extern int nvmlDeviceGetName(IntPtr device, StringBuilder name, uint length);

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetPowerUsage(IntPtr device, out uint milliwatts);

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetTotalEnergyConsumption(IntPtr device, out ulong millijoules);

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetPowerManagementDefaultLimit(IntPtr device, out uint milliwatts);

		[DllImport("nvml.dll")]
		private static extern int nvmlDeviceGetEnforcedPowerLimit(IntPtr device, out uint milliwatts);
	}
}
