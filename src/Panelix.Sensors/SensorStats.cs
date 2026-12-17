using System;
using System.Collections.Generic;

namespace Panelix.Sensors
{
	public sealed class SensorStats
	{
		public struct Stat
		{
			public double Min;

			public double Max;

			public double Sum;

			public long Count;

			public double Avg => (Count <= 0) ? 0.0 : (Sum / (double)Count);
		}

		private readonly Dictionary<string, Stat> _map = new Dictionary<string, Stat>(StringComparer.OrdinalIgnoreCase);

		public DateTime Since { get; private set; }

		public SensorStats()
		{
			Since = DateTime.Now;
		}

		public void Update(Snapshot snap)
		{
			lock (_map)
			{
				foreach (Reading value3 in snap.Readings.Values)
				{
					if (value3.Text != null || !value3.Value.HasValue)
					{
						continue;
					}
					double value = value3.Value.Value;
					if (double.IsNaN(value) || double.IsInfinity(value))
					{
						continue;
					}
					if (_map.TryGetValue(value3.Key, out var value2))
					{
						if (value < value2.Min)
						{
							value2.Min = value;
						}
						if (value > value2.Max)
						{
							value2.Max = value;
						}
						value2.Sum += value;
						value2.Count++;
					}
					else
					{
						Stat stat = default(Stat);
						stat.Min = value;
						stat.Max = value;
						stat.Sum = value;
						stat.Count = 1L;
						value2 = stat;
					}
					_map[value3.Key] = value2;
				}
			}
		}

		public bool TryGet(string key, out Stat s)
		{
			lock (_map)
			{
				return _map.TryGetValue(key, out s);
			}
		}

		public void Reset()
		{
			lock (_map)
			{
				_map.Clear();
			}
			Since = DateTime.Now;
		}
	}
}
