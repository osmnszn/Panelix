using System;
using System.Collections.Generic;
using System.IO;

namespace Panelix.App
{
	internal static class PendingFiles
	{
		public const string ShowCommand = "::goster::";

		private const string Prefix = "EkranPaneli_ac_";

		public static void Send(string[] lines)
		{
			try
			{
				string path = Path.Combine(Path.GetTempPath(), "EkranPaneli_ac_" + Guid.NewGuid().ToString("N") + ".txt");
				File.WriteAllLines(path, lines);
			}
			catch
			{
			}
		}

		public static string[] Take()
		{
			List<string> list = new List<string>();
			try
			{
				string[] files = Directory.GetFiles(Path.GetTempPath(), "EkranPaneli_ac_*.txt");
				foreach (string path in files)
				{
					try
					{
						if ((DateTime.Now - File.GetLastWriteTime(path)).TotalMinutes < 10.0)
						{
							list.AddRange(File.ReadAllLines(path));
						}
						File.Delete(path);
					}
					catch
					{
					}
				}
			}
			catch
			{
			}
			return list.ToArray();
		}

		public static void Clear()
		{
			Take();
		}
	}
}
