using System;
using System.Collections.Generic;

namespace Panelix.Sensors
{
	public class Snapshot
	{
		public Dictionary<string, Reading> Readings = new Dictionary<string, Reading>(StringComparer.OrdinalIgnoreCase);

		public Dictionary<string, double[]> History = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);

		public Reading Get(string key)
		{
			if (key == null)
			{
				return null;
			}
			if (FpsLive.IsLiveKey(key))
			{
				Reading live = FpsLive.Get(key);
				if (live != null && Readings.ContainsKey(key))
				{
					return live;
				}
			}
			Reading value;
			return (!Readings.TryGetValue(key, out value)) ? null : value;
		}

		public double? Value(string key)
		{
			return Get(key)?.Value;
		}
	}
}
