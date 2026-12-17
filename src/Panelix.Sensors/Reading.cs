using System;
using System.Globalization;

namespace Panelix.Sensors
{
	public class Reading
	{
		public string Key;

		public string Group;

		public string Label;

		public double? Value;

		public string Unit = string.Empty;

		public string Text;

		public string Source;

		public string Hw;

		public string HwKind;

		public string HwId;

		public string Attach;

		public string SType;

		public string Name;

		public int SIndex;

		private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

		public Reading Copy()
		{
			return (Reading)MemberwiseClone();
		}

		public string Display(string format)
		{
			if (Text != null)
			{
				return Text;
			}
			double? value = Value;
			if (!value.HasValue)
			{
				return "-";
			}
			if (!string.IsNullOrEmpty(format))
			{
				try
				{
					return string.Format(Tr, format, Value.Value, Unit);
				}
				catch (Exception __e1)
				{
					Log.Debug("Reading:59", __e1);
				}
			}
			return Auto(Value.Value, Unit);
		}

		public string Display()
		{
			return Display(null);
		}

		public static string Auto(double v, string unit)
		{
			switch (unit)
			{
			case "B/s":
				return Rate(v);
			case "%":
			case "°C":
			case "°F":
			case "RPM":
			case "MHz":
			case "ms":
			case "FPS":
				return v.ToString("0", Tr) + ((!(unit == "%")) ? (" " + unit) : "%");
			case "W":
				return v.ToString((!(v < 10.0)) ? "0" : "0.0", Tr) + " W";
			case "V":
				return v.ToString("0.000", Tr) + " V";
			case "GB":
				return v.ToString((!(v < 100.0)) ? "0" : "0.0", Tr) + " GB";
			case "MB/s":
				return v.ToString((!(v < 10.0)) ? "0" : "0.0", Tr) + " MB/s";
			default:
				return v.ToString("0.##", Tr) + ((!string.IsNullOrEmpty(unit)) ? (" " + unit) : string.Empty);
			}
		}

		public static string Rate(double bytesPerSec)
		{
			double num = bytesPerSec;
			string[] array = new string[4] { "B/s", "KB/s", "MB/s", "GB/s" };
			int num2 = 0;
			while (num >= 1000.0 && num2 < array.Length - 1)
			{
				num /= 1024.0;
				num2++;
			}
			return num.ToString((!(num < 10.0) || num2 <= 0) ? "0" : "0.0", Tr) + " " + array[num2];
		}
	}
}
