using System;
using System.Collections.Generic;

namespace Panelix.Theming
{
	public sealed class NObj
	{
		public string Class;

		public readonly Dictionary<string, object> Fields = new Dictionary<string, object>();

		public object Get(string name)
		{
			if (Fields.TryGetValue(name, out var value))
			{
				return value;
			}
			string text = "<" + name + ">k__BackingField";
			if (Fields.TryGetValue(text, out value))
			{
				return value;
			}
			foreach (KeyValuePair<string, object> field in Fields)
			{
				string key = field.Key;
				int num = key.LastIndexOf('+');
				string text2 = ((num < 0) ? key : key.Substring(num + 1));
				if (text2 == text || text2 == name || text2 == "_" + name)
				{
					return field.Value;
				}
			}
			return null;
		}

		public NObj Obj(string name)
		{
			return Get(name) as NObj;
		}

		public string Str(string name)
		{
			return Get(name) as string;
		}

		public int Int(string name, int def = 0)
		{
			object obj = Get(name);
			if (obj == null)
			{
				return def;
			}
			try
			{
				return Convert.ToInt32(obj);
			}
			catch
			{
				return def;
			}
		}

		public double Dbl(string name, double def = 0.0)
		{
			object obj = Get(name);
			if (obj == null)
			{
				return def;
			}
			try
			{
				return Convert.ToDouble(obj);
			}
			catch
			{
				return def;
			}
		}

		public bool Bool(string name)
		{
			object obj = Get(name);
			return obj is bool && (bool)obj;
		}
	}
}
