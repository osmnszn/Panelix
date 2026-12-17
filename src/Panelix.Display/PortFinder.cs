using System;
using System.Collections.Generic;
using System.Management;
using System.Text.RegularExpressions;

namespace Panelix.Display
{
	public static class PortFinder
	{
		public static List<ComPortInfo> List()
		{
			List<ComPortInfo> list = new List<ComPortInfo>();
			try
			{
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Name, DeviceID FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'"))
				{
					foreach (ManagementObject item in managementObjectSearcher.Get())
					{
						string text = (item["Name"] ?? string.Empty).ToString();
						string text2 = (item["DeviceID"] ?? string.Empty).ToString().ToUpperInvariant();
						Match match = Regex.Match(text, "\\((COM\\d+)\\)");
						if (match.Success)
						{
							ComPortInfo comPortInfo = new ComPortInfo();
							comPortInfo.Port = match.Groups[1].Value;
							comPortInfo.DeviceId = text2;
							comPortInfo.Name = text;
							ComPortInfo comPortInfo2 = comPortInfo;
							comPortInfo2.IsAwakeScreen = IsAwake(text2);
							comPortInfo2.IsSleepingScreen = !comPortInfo2.IsAwakeScreen && IsSleeping(text2);
							list.Add(comPortInfo2);
						}
					}
					return list;
				}
			}
			catch (Exception ex)
			{
				Log.Write("COM port listesi alinamadi: " + ex.Message);
				return list;
			}
		}

		private static bool IsAwake(string id)
		{
			return id.Contains("VID_1D6B&PID_0106") || id.Contains("VID_1D6B&PID_0121") || id.Contains("VID_0525&PID_A4A7") || id.Contains("20080411");
		}

		private static bool IsSleeping(string id)
		{
			return id.Contains("VID_1A86&PID_CA21") || id.Contains("USB7INCH") || id.Contains("CT21INCH") || id.Contains("CT88INCH");
		}

		public static ComPortInfo FindAwake()
		{
			foreach (ComPortInfo item in List())
			{
				if (item.IsAwakeScreen)
				{
					return item;
				}
			}
			return null;
		}

		public static ComPortInfo FindSleeping()
		{
			foreach (ComPortInfo item in List())
			{
				if (item.IsSleepingScreen)
				{
					return item;
				}
			}
			return null;
		}
	}
}
