using System.Text.RegularExpressions;
using Panelix.App;

namespace Panelix.Display
{
	public sealed class DeviceModel
	{
		public string Id = string.Empty;

		public double Inch;

		public int Width;

		public int Height;

		public int Rom;

		public string Hardware = string.Empty;

		public bool Supported;

		public string InchText => (!(Inch <= 0.0)) ? Inch.ToString((Inch % 1.0 != 0.0) ? "0.0" : "0", Lang.Culture) : "?";

		public string Resolution => (Width <= 0) ? "?" : (Width + " × " + Height);

		public string RomText => (Rom <= 0) ? "?" : ("1." + Rom.ToString("00"));

		public static DeviceModel FromId(string id, int rom)
		{
			DeviceModel deviceModel = new DeviceModel();
			deviceModel.Id = id ?? string.Empty;
			deviceModel.Rom = rom;
			DeviceModel deviceModel2 = deviceModel;
			string input = deviceModel2.Id.ToLowerInvariant();
			Match match = Regex.Match(input, "chs_(\\d+)inch");
			if (match.Success)
			{
				string value = match.Groups[1].Value;
				switch (value)
				{
				case "5":
					deviceModel2.Inch = 5.0;
					deviceModel2.Width = 800;
					deviceModel2.Height = 480;
					deviceModel2.Supported = true;
					break;
				case "88":
				case "8":
					deviceModel2.Inch = 8.8;
					deviceModel2.Width = 1920;
					deviceModel2.Height = 480;
					break;
				case "21":
				case "2":
					deviceModel2.Inch = 2.1;
					deviceModel2.Width = 480;
					deviceModel2.Height = 480;
					break;
				case "28":
					deviceModel2.Inch = 2.8;
					deviceModel2.Width = 480;
					deviceModel2.Height = 480;
					break;
				default:
				{
					if (double.TryParse(value, out var result))
					{
						deviceModel2.Inch = ((value.Length < 2 || !(result >= 10.0)) ? result : (result / 10.0));
					}
					break;
				}
				}
			}
			Match match2 = Regex.Match(input, "\\.(dev\\d+)");
			if (match2.Success)
			{
				deviceModel2.Hardware = match2.Groups[1].Value;
			}
			return deviceModel2;
		}
	}
}
