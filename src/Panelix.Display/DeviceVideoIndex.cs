using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Panelix.Display
{
	public static class DeviceVideoIndex
	{
		public sealed class Entry
		{
			public string Source;

			public long Uploaded;
		}

		private static readonly object Lock = new object();

		private static Dictionary<string, Entry> _map;

		private static string FilePath => AppPaths.DeviceIndex;

		private static Dictionary<string, Entry> Map
		{
			get
			{
				if (_map != null)
				{
					return _map;
				}
				try
				{
					if (File.Exists(FilePath))
					{
						_map = new JavaScriptSerializer().Deserialize<Dictionary<string, Entry>>(File.ReadAllText(FilePath));
					}
				}
				catch (Exception ex)
				{
					Log.Write("Ekran dizini okunamadi: " + ex.Message);
				}
				if (_map == null)
				{
					_map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
				}
				else
				{
					_map = new Dictionary<string, Entry>(_map, StringComparer.OrdinalIgnoreCase);
				}
				return _map;
			}
		}

		private static void Save()
		{
			try
			{
				Directory.CreateDirectory(AppPaths.Cache);
				File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(_map));
			}
			catch (Exception ex)
			{
				Log.Write("Ekran dizini yazilamadi: " + ex.Message);
			}
		}

		public static Entry Get(string fileName)
		{
			lock (Lock)
			{
				Entry value;
				return (!Map.TryGetValue(fileName, out value)) ? null : value;
			}
		}

		public static void Record(string fileName, string source, bool onlyIfMissing = false)
		{
			if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(source))
			{
				return;
			}
			lock (Lock)
			{
				if (!onlyIfMissing || !Map.TryGetValue(fileName, out var value) || !(value.Source == source))
				{
					Map[fileName] = new Entry
					{
						Source = source,
						Uploaded = DateTime.UtcNow.Ticks
					};
					Save();
				}
			}
		}

		public static void Remove(string fileName)
		{
			lock (Lock)
			{
				if (Map.Remove(fileName))
				{
					Save();
				}
			}
		}

		public static void Resolve(IEnumerable<string> fileNames, IEnumerable<string> candidates)
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string fileName in fileNames)
			{
				if (fileName.StartsWith("ep_") && Get(fileName) == null)
				{
					hashSet.Add(fileName);
				}
			}
			if (hashSet.Count == 0)
			{
				return;
			}
			foreach (string candidate in candidates)
			{
				if (string.IsNullOrEmpty(candidate) || !File.Exists(candidate))
				{
					continue;
				}
				foreach (string item in DeviceVideoCache.AllKeys(candidate))
				{
					string text = "ep_" + item + ".mp4";
					if (hashSet.Remove(text))
					{
						lock (Lock)
						{
							Map[text] = new Entry
							{
								Source = candidate,
								Uploaded = 0L
							};
							Save();
						}
					}
				}
				if (hashSet.Count != 0)
				{
					continue;
				}
				break;
			}
		}
	}
}
