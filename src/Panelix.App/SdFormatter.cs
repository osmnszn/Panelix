using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text;
using System.Threading.Tasks;

namespace Panelix.App
{
	public static class SdFormatter
	{
		public sealed class Disk
		{
			public int Index;

			public string Model;

			public string Letters;

			public string Interface;

			public long Size;

			public override string ToString()
			{
				return string.Format("Disk {0}: {1} — {2:0.0} GB{3}", Index, Model, (double)Size / 1000000000.0, (!string.IsNullOrEmpty(Letters)) ? (" (" + Letters + ")") : string.Empty);
			}
		}

		public static List<Disk> ListRemovable()
		{
			List<Disk> list = new List<Disk>();
			int num = SystemDiskIndex();
			using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Index, Model, Size, MediaType, InterfaceType, PNPDeviceID FROM Win32_DiskDrive"))
			{
				foreach (ManagementObject item in managementObjectSearcher.Get())
				{
					try
					{
						int num2 = Convert.ToInt32(item["Index"]);
						if (num2 == num)
						{
							continue;
						}
						string text = (item["MediaType"] as string) ?? string.Empty;
						string text2 = (item["InterfaceType"] as string) ?? string.Empty;
						string text3 = ((item["PNPDeviceID"] as string) ?? string.Empty).ToUpperInvariant();
						if (text.IndexOf("Removable", StringComparison.OrdinalIgnoreCase) >= 0 || text2.Equals("USB", StringComparison.OrdinalIgnoreCase) || text3.StartsWith("SD\\") || text3.Contains("SDCARD") || text3.Contains("SD_CARD") || text3.Contains("MMC"))
						{
							long num3 = ((item["Size"] != null) ? Convert.ToInt64(item["Size"]) : 0);
							// R43: SD/MMC arayuzlu kartlar her boyutta; USB/cikarilabilir diskler yalnizca 256 GB'a kadar
							// (kart okuyucular kartlari USB disk gibi gosterir; harici SSD/HDD bu sinirla listeye girmez)
							bool sd = text3.StartsWith("SD\\") || text3.Contains("SDCARD") || text3.Contains("SD_CARD") || text3.Contains("MMC");
							if (num3 > 0 && num3 <= 2199023255552L && (sd || num3 <= 274877906944L))
							{
								list.Add(new Disk
								{
									Index = num2,
									Model = ((item["Model"] as string) ?? "Disk").Trim(),
									Size = num3,
									Interface = text2,
									Letters = LettersOf(item)
								});
							}
						}
					}
					catch
					{
					}
				}
				return list;
			}
		}

		private static string LettersOf(ManagementObject disk)
		{
			List<string> list = new List<string>();
			try
			{
				foreach (ManagementObject item in disk.GetRelated("Win32_DiskPartition"))
				{
					foreach (ManagementObject item2 in item.GetRelated("Win32_LogicalDisk"))
					{
						// Onayda surucu harfiyle birlikte birim etiketi de gorunsun (R43)
						string text = (item2["DeviceID"] as string) ?? string.Empty;
						string text2 = (item2["VolumeName"] as string) ?? string.Empty;
						list.Add((text2.Trim().Length > 0) ? (text + " " + text2.Trim()) : text);
					}
				}
			}
			catch
			{
			}
			return string.Join(", ", list);
		}

		private static int SystemDiskIndex()
		{
			try
			{
				string text = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)).TrimEnd('\\');
				using (ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("ASSOCIATORS OF {Win32_LogicalDisk.DeviceID='" + text + "'} WHERE AssocClass=Win32_LogicalDiskToPartition"))
				{
					using (ManagementObjectCollection.ManagementObjectEnumerator managementObjectEnumerator = managementObjectSearcher.Get().GetEnumerator())
					{
						if (managementObjectEnumerator.MoveNext())
						{
							ManagementObject managementObject = (ManagementObject)managementObjectEnumerator.Current;
							return Convert.ToInt32(managementObject["DiskIndex"]);
						}
					}
				}
			}
			catch
			{
			}
			return -1;
		}

		public static bool Format(Disk disk, string label, out string output)
		{
			output = string.Empty;
			bool flag = false;
			foreach (Disk item in ListRemovable())
			{
				if (item.Index == disk.Index && item.Size == disk.Size)
				{
					flag = true;
				}
			}
			if (!flag || disk.Index == SystemDiskIndex())
			{
				output = "Disk artık listede değil ya da güvenli değil; işlem yapılmadı.";
				return false;
			}
			long num = disk.Size / 1048576;
			string text = ((num <= 32000) ? string.Empty : " size=32000");
			label = ((!string.IsNullOrWhiteSpace(label)) ? label.Trim().ToUpperInvariant() : "EKRAN");
			if (label.Length > 11)
			{
				label = label.Substring(0, 11);
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("select disk " + disk.Index);
			stringBuilder.AppendLine("clean");
			stringBuilder.AppendLine("convert mbr");
			stringBuilder.AppendLine("create partition primary" + text);
			stringBuilder.AppendLine("format fs=fat32 quick label=" + label);
			stringBuilder.AppendLine("assign");
			stringBuilder.AppendLine("exit");
			string text2 = Path.Combine(Path.GetTempPath(), "ekranpaneli_sd_" + Guid.NewGuid().ToString("N") + ".txt");
			File.WriteAllText(text2, stringBuilder.ToString(), Encoding.ASCII);
			try
			{
				Log.Write(string.Concat("SD kart biçimlendiriliyor: ", disk, "\n", stringBuilder));
				ProcessStartInfo processStartInfo = new ProcessStartInfo("diskpart.exe", "/s \"" + text2 + "\"");
				processStartInfo.UseShellExecute = false;
				processStartInfo.CreateNoWindow = true;
				processStartInfo.RedirectStandardOutput = true;
				processStartInfo.RedirectStandardError = true;
				processStartInfo.StandardOutputEncoding = Encoding.GetEncoding(850);
				ProcessStartInfo startInfo = processStartInfo;
				using (Process process = Process.Start(startInfo))
				{
					Task<string> task = process.StandardOutput.ReadToEndAsync();
					Task<string> task2 = process.StandardError.ReadToEndAsync();
					if (!process.WaitForExit(300000))
					{
						try
						{
							process.Kill();
						}
						catch
						{
						}
						output = "Zaman aşımı";
						return false;
					}
					output = (task.Result + task2.Result).Trim();
					Log.Write("diskpart çıkış kodu " + process.ExitCode + ":\n" + output);
					return process.ExitCode == 0;
				}
			}
			finally
			{
				try
				{
					File.Delete(text2);
				}
				catch
				{
				}
			}
		}
	}
}
